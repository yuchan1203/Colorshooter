using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public enum GameState
{
    Intro,
    Playing,
    StageClear,
    GameOver,
    CampaignClear
}

// 선택한 스테이지 하나를 진행한다. 모든 웨이브를 스폰한 뒤 적이 전멸하면 클리어.
public class StageManager : MonoBehaviour
{
    [SerializeField] private CampaignConfig _campaign;
    [SerializeField] private EnemySpawner _spawner;
    [SerializeField] private GameObject _player;
    [SerializeField] private GameHUD _hud;
    [SerializeField] private StageResultPanel _resultPanel;
    [SerializeField] private GoalToastQueue _goalToasts;
    [SerializeField] private ItemDropper _itemDropper;
    [SerializeField] private int _scorePerColorBit = 100;

    // 인트로·끝 전환(GameDesign 7): 플레이어가 달려 들어오고, 클리어하면 달려 나간 뒤, 게임오버면 쓰러진 뒤 결과 팝업을 띄운다.
    private const float RunInTime = 1.2f;
    private const float ShortRunInTime = 0.6f;
    private const float RunOutTime = 0.9f;
    // 마지막 처치 → 피니시 히트스톱 → 달려 나가기 → 결과 팝업(실제 시간). 보스는 터지는 연출이 커서 팝업을 조금 늦춘다.
    private const float FinishHold = 0.12f;
    private const float ClearPopupDelay = 0.45f;
    private const float BossClearPopupDelay = 0.8f;
    private const float GameOverPopupDelay = 0.8f;

    // 같은 스테이지를 다시 하면 짧은 인트로(READY → GO!)만 보인다.
    private static int _lastStartedStage = -1;

    private HealthComponent _playerHealth;
    private PlayerLook _playerLook;
    private PlayerAttack _playerAttack;
    private StageConfig _stage;
    private int _stageIndex;
    private int _score;
    private int _hitsTaken;
    private bool _comboGoalReached;
    private bool _isPaused;
    private RunStats _run;
    private float _playStartTime;
    private StagePacing _pacing;
    private StageMechanics _mechanics;
    private bool _showDevPace;
    private float _devPaceTimer;
    // 피니시 연출 자리: 마지막으로 처치된 적. 보스가 쓰러질 때 함께 터진 졸개가 덮어쓰지 않게 보스 처치를 우선한다.
    private bool _hasLastKill;
    private Vector2 _lastKillPos;
    private bool _lastKillBig;
    private int _lastKillFrame = -1;

    public GameState State { get; private set; } = GameState.Intro;
    public bool IsPaused => _isPaused;

    private void Awake()
    {
        Time.timeScale = 1f;
        GameRules.Reset();
        StageClock.Reset();
        ComboTracker.ResetStage();
        Juice.Warmup();
        _stageIndex = Mathf.Clamp(CampaignProgress.SelectedStageIndex, 0, CampaignProgress.TotalStages - 1);
        _stage = _campaign != null ? _campaign.GetStage(_stageIndex) : null;
        Transform playerTransform = _player != null ? _player.transform : null;
        if (_player != null)
        {
            _playerHealth = _player.GetComponent<HealthComponent>();
            _playerLook = _player.GetComponent<PlayerLook>();
            _playerAttack = _player.GetComponent<PlayerAttack>();
        }
        _pacing = new StagePacing(StagePacingConfig.Instance, _stageIndex, playerTransform, _playerHealth);
        _mechanics = new StageMechanics(_stage, playerTransform);
        _run = new RunStats(_stageIndex);
        if (_stage != null)
        {
            _run.IsToggleStage = _stage.HitMode == HitMode.Toggle;
            _run.IsBossStage = _stage.Kind == StageKind.Boss;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _lastStartedStage = -1;

    private void OnEnable()
    {
        Enemy.Killed += HandleEnemyKilled;
        _run?.Attach();
        if (_playerHealth != null)
        {
            _playerHealth.OnDeath += HandlePlayerDied;
            _playerHealth.OnDamaged += HandlePlayerDamaged;
        }
    }

    private void OnDisable()
    {
        _mechanics?.Dispose();
        _pacing?.Stop();
        GameRules.Reset();
        Enemy.Killed -= HandleEnemyKilled;
        _run?.Detach();
        if (_playerHealth != null)
        {
            _playerHealth.OnDeath -= HandlePlayerDied;
            _playerHealth.OnDamaged -= HandlePlayerDamaged;
        }
    }

    // 별 평가용 피격 횟수 (방어막으로 막은 피격은 제외)
    private void HandlePlayerDamaged(int damage)
    {
        _hitsTaken++;
    }

    private void Start()
    {
        if (_stage == null)
        {
            LoadScene(CampaignProgress.StageSelectSceneName);
            return;
        }

        if (_resultPanel != null)
        {
            _resultPanel.NextRequested += GoToNextStage;
            _resultPanel.RetryRequested += Retry;
            _resultPanel.HomeRequested += GoToStageSelect;
        }

        // 환경설정의 개발자 묶음에서 버튼 표시를 따로 끌 수 있다.
        _hud.SetDevClearVisible(GameSettings.DevMode && GameSettings.DevClearButton);
        UiAudio.AddClick(_hud.DevClearButton);
        _hud.DevClearButton.onClick.AddListener(DevClearStage);
        _hud.PauseRequested += RequestPause;
        _hud.PausePanel.ResumeRequested += () => SetPaused(false);
        _hud.PausePanel.RetryRequested += Retry;
        _hud.PausePanel.HomeRequested += GoToStageSelect;
        _showDevPace = GameSettings.DevMode && GameSettings.DevPaceDisplay;

        _hud.SetScore(_score);
        StartCoroutine(RunStage());
    }

    private void Update()
    {
        if (State == GameState.Playing)
        {
            _pacing.Tick(Time.deltaTime);
            UpdateDevPace();
        }
        StageClock.Advance(Time.deltaTime);

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (_isPaused)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) SetPaused(false);
            else if (keyboard.rKey.wasPressedThisFrame) Retry();
            else if (keyboard.qKey.wasPressedThisFrame) GoToStageSelect();
            return;
        }

        bool isFinished = State == GameState.StageClear
                          || State == GameState.GameOver
                          || State == GameState.CampaignClear;

        if (!isFinished)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) RequestPause();
            return;
        }

        if (keyboard.rKey.wasPressedThisFrame) Retry();
        else if (keyboard.escapeKey.wasPressedThisFrame) GoToStageSelect();
        else if (keyboard.nKey.wasPressedThisFrame) GoToNextStage();
    }

    // 개발자 모드: 진행 속도와 실력 지표를 0.25초마다 갱신해 보여 준다.
    private void UpdateDevPace()
    {
        if (!_showDevPace) return;

        _devPaceTimer -= Time.deltaTime;
        if (_devPaceTimer > 0f) return;

        _devPaceTimer = 0.25f;
        _hud.SetDevPace(_pacing.DevLabel());
    }

    // 판이 끝나면(클리어·게임오버) 안내를 지우고, 진행 속도 보정과 스테이지 장치를 멈추고, 개발자 표시와 일시정지 버튼을 숨긴다.
    private void EndPlay()
    {
        _hud.SetHint(string.Empty);
        _hud.SetDevClearVisible(false);
        _hud.SetPauseButtonVisible(false);
        _pacing.Stop();
        _hud.SetDevPace(null);
        _mechanics.Stop();
    }

    // 결과 화면의 키 입력과 버튼이 함께 쓴다.
    private void Retry()
    {
        LoadScene(SceneManager.GetActiveScene().name);
    }

    private void GoToStageSelect()
    {
        LoadScene(CampaignProgress.StageSelectSceneName);
    }

    private void GoToNextStage()
    {
        if (State != GameState.StageClear || !HasNextStage()) return;

        CampaignProgress.SelectedStageIndex = _stageIndex + 1;
        LoadScene(CampaignProgress.GameSceneName);
    }

    private bool HasNextStage()
    {
        int next = _stageIndex + 1;
        return next < CampaignProgress.TotalStages && _campaign.GetStage(next) != null;
    }

    private IEnumerator RunStage()
    {
        State = GameState.Intro;
        _hud.SetStage(_stageIndex + 1, _stage.StageName);
        _hud.SetHint(string.Empty);

        bool shortIntro = _lastStartedStage == _stageIndex;
        _lastStartedStage = _stageIndex;
        List<string> cards = IntroCards.KeysFor(_stage);
        _hud.PausePanel.SetCards(cards);
        SetAttackEnabled(false);
        GameMusic.Attach(this, _stageIndex);
        if (_playerLook != null) _playerLook.RunIn(shortIntro ? ShortRunInTime : RunInTime);
        _hud.Intro.Begin(_stageIndex + 1, _stage.StageName, shortIntro ? null : cards, shortIntro);
        while (!_hud.Intro.GoReached) yield return null;
        SetAttackEnabled(true);
        _hud.FirstEncounter.Watch(cards, _stage);
        if (cards.Contains(IntroCards.Primary)) _hud.ControlGuide.Begin();

        State = GameState.Playing;
        _playStartTime = Time.time;
        _pacing.Begin();
        if (_itemDropper != null) _itemDropper.Configure(_stage.ItemDropChance, _stage.ItemPool);
        _mechanics.Begin();

        WaveRunner waves = new WaveRunner(_stage, _spawner, _itemDropper, _hud.SetHint, this);
        yield return StartCoroutine(waves.Run());

        CompleteStage();
    }

    // 개발자 모드: 남은 웨이브를 건너뛰고 지금 점수·피격 기록 그대로 클리어 처리한다(정산도 평소처럼 한다).
    private void DevClearStage()
    {
        if (!GameSettings.DevMode) return;
        if (State != GameState.Intro && State != GameState.Playing) return;
        if (_isPaused) SetPaused(false);

        StopAllCoroutines();
        _hud.Intro.Skip();
        if (_playerLook != null) _playerLook.FinishRunIn();
        if (State == GameState.Intro) _playStartTime = Time.time;
        State = GameState.Playing;

        DestroyAll<Enemy>();
        DestroyAll<EnemyBullet>();
        _mechanics.Clear();

        CompleteStage();
    }

    private static void DestroyAll<T>() where T : Component
    {
        foreach (T item in FindObjectsByType<T>(FindObjectsSortMode.None)) Destroy(item.gameObject);
    }

    private void CompleteStage()
    {
        EndPlay();

        bool finishBig = _hasLastKill && _lastKillBig;
        Juice.StageFinish(_lastKillPos, _hasLastKill, finishBig);
        EnemyBullet.FizzleAll();
        ItemPickup.VanishAll();
        Juice.StageClear(!HasNextStage() && _stageIndex >= CampaignProgress.TotalStages - 1);
        GameRules.Reset();
        StageSettlement.Result settlement = SettleRun(cleared: true);
        StageResult result = settlement.Stage;
        int gold = settlement.Gold.Total;

        bool campaignClear = !HasNextStage() && _stageIndex >= CampaignProgress.TotalStages - 1;
        State = campaignClear ? GameState.CampaignClear : GameState.StageClear;

        string title = campaignClear ? "CAMPAIGN CLEAR!" : "STAGE CLEAR!";
        string subtitle = campaignClear ? "모든 색을 되찾았습니다" : $"STAGE {_stageIndex + 1}  {_stage.StageName}";
        bool hasNext = !campaignClear && HasNextStage();

        SetAttackEnabled(false);
        StartCoroutine(ShowClearLater(title, subtitle, result, gold, hasNext, settlement.NewGoals, finishBig));
    }

    // 피니시 히트스톱 뒤 플레이어가 달려 나가기 시작하고, 달려 나가는 중에 결과 팝업을 띄운다(실제 시간으로 잰다).
    private IEnumerator ShowClearLater(string title, string subtitle, StageResult result, int gold, bool hasNext, IReadOnlyList<GoalDefinition> newGoals, bool boss)
    {
        yield return new WaitForSecondsRealtime(FinishHold);
        if (_playerLook != null) _playerLook.RunOut(RunOutTime);
        yield return new WaitForSecondsRealtime((boss ? BossClearPopupDelay : ClearPopupDelay) - FinishHold);
        if (_resultPanel != null)
        {
            _resultPanel.ShowClear(title, subtitle, result.Stars, _score, result.IsNewBest, result.BestScore, gold, hasNext);
        }
        else
        {
            _hud.ShowCenter($"{title}\n점수 {_score}\n\nR 다시 도전\nEsc 스테이지 선택");
        }

        if (_goalToasts != null) _goalToasts.Enqueue(newGoals, ResultSequencePlaying);
    }

    private void SetAttackEnabled(bool enabled)
    {
        if (_playerAttack != null) _playerAttack.enabled = enabled;
    }

    // 목표 알림은 결과 팝업의 별·골드·최고 기록 연출이 끝난 뒤 띄워 소리가 겹치지 않게 한다.
    private bool ResultSequencePlaying() => _resultPanel != null && _resultPanel.IsPlayingSequence;

    private void HandleEnemyKilled(Enemy enemy)
    {
        if (State == GameState.GameOver) return;

        _score += enemy.InitialColor.BitCount() * enemy.ScoreMultiplier * _scorePerColorBit;
        _hud.SetScore(_score);

        // 별 3개 콤보 조건(피격 0 + 최대 콤보)을 채운 순간을 한 번 알린다.
        if (!_comboGoalReached && _hitsTaken == 0 && _stage.ComboGoal > 0 && ComboTracker.Max >= _stage.ComboGoal)
        {
            _comboGoalReached = true;
            Juice.Sfx(SfxId.ComboGoal);
        }

        bool big = enemy.ScoreMultiplier > 1;
        if (_hasLastKill && _lastKillBig && !big && _lastKillFrame == Time.frameCount) return;
        _hasLastKill = true;
        _lastKillPos = enemy.transform.position;
        _lastKillBig = big;
        _lastKillFrame = Time.frameCount;
    }

    private void HandlePlayerDied()
    {
        // 클리어한 뒤 남은 적 탄·레이저에 맞아 죽어도 결과는 바꾸지 않는다(두 번 정산되지 않게).
        if (State != GameState.Playing) return;

        State = GameState.GameOver;
        StopAllCoroutines();

        SetAttackEnabled(false);

        EndPlay();
        StageSettlement.Result settlement = SettleRun(cleared: false);
        if (_playerLook != null) _playerLook.Fall();
        Time.timeScale = 0f;
        StartCoroutine(ShowGameOverLater(settlement.Gold.Total, settlement.NewGoals));
    }

    // 시간이 멈춘 화면에서 플레이어가 쓰러지는 것을 보인 뒤 결과 팝업을 띄운다(실제 시간으로 기다린다).
    private IEnumerator ShowGameOverLater(int gold, IReadOnlyList<GoalDefinition> newGoals)
    {
        yield return new WaitForSecondsRealtime(GameOverPopupDelay);
        if (_resultPanel != null) _resultPanel.ShowGameOver($"STAGE {_stageIndex + 1}  {_stage.StageName}", _score, gold);
        else _hud.ShowCenter($"GAME OVER\n점수 {_score}\n\nR 같은 스테이지 다시 도전\nEsc 스테이지 선택");
        if (_goalToasts != null) _goalToasts.Enqueue(newGoals, ResultSequencePlaying);
    }

    // 한 판의 기록을 마무리해 정산한다. 클리어면 캠페인 진행(클리어·최고 점수·별)도 StageSettlement가 함께 저장한다.
    private StageSettlement.Result SettleRun(bool cleared)
    {
        _run.Detach();
        _run.HitsTaken = _hitsTaken;
        _run.MaxCombo = ComboTracker.Max;
        _run.HpLeft = _playerHealth != null ? _playerHealth.CurrentHealth : 0;
        _run.Duration = Time.time - _playStartTime;

        StageSettlement.Result result = cleared
            ? StageSettlement.SettleClear(_run, _score, _stage.ComboGoal)
            : StageSettlement.SettleGameOver(_run);
        Debug.Log($"[Pacing] Stage {_stageIndex + 1} {_pacing.Summary()}");
        return result;
    }

    // 판이 끝난 뒤(결과 화면)에는 일시정지하지 않는다.
    private void RequestPause()
    {
        if (_isPaused) return;
        if (State != GameState.Intro && State != GameState.Playing) return;
        SetPaused(true);
    }

    // 앱이 백그라운드로 가면 자동으로 일시정지한다. 포커스는 모바일에서만 본다(에디터·PC는 창을 옮길 때마다 멈추지 않게).
    private void OnApplicationPause(bool paused)
    {
        if (paused) RequestPause();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && Application.isMobilePlatform) RequestPause();
    }

    private void SetPaused(bool paused)
    {
        if (_isPaused == paused) return;

        _isPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        UiAudio.Play(paused ? SfxId.UiPause : SfxId.UiResume);

        if (paused) _hud.PausePanel.Show();
        else _hud.PausePanel.Hide();
    }

    private void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
