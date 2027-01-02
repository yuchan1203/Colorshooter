using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum GameState
{
    Intro,
    Playing,
    StageClear,
    GameOver,
    CampaignClear
}

// 선택한 스테이지 하나를 진행한다. 인트로 → 플레이(모든 웨이브를 스폰한 뒤 적이 전멸하면 클리어) → 정산의 흐름과 판 상태를 맡는다.
// 점수는 StageScore, 끝 연출과 결과 팝업은 StageEnding, 일시정지와 키 입력은 StagePause, 개발자 모드 DEV 창은 StageDevTools가 맡는다.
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

    // 인트로(GameDesign 7): 플레이어가 달려 들어온다. 끝 전환(달려 나가기·쓰러지기)은 StageEnding에 있다.
    private const float RunInTime = 1.2f;
    private const float ShortRunInTime = 0.6f;

    // 같은 스테이지를 다시 하면 짧은 인트로(READY → GO!)만 보인다.
    private static int _lastStartedStage = -1;

    private HealthComponent _playerHealth;
    private PlayerLook _playerLook;
    private PlayerAttack _playerAttack;
    private StageConfig _stage;
    private int _stageIndex;
    private RunStats _run;
    private float _playStartTime;
    private StagePacing _pacing;
    private StageMechanics _mechanics;
    private StageScore _score;
    private StageEnding _ending;
    private StagePause _pause;
    private StageDevTools _dev;

    public GameState State { get; private set; } = GameState.Intro;
    // 마지막 스테이지를 깼고 엔딩(GameDesign 8.13)을 아직 안 봤다. 결과 팝업은 다음 버튼만 보이고 엔딩 장면으로 이어진다.
    public bool EndingPending { get; private set; }
    public bool IsPaused => _pause != null && _pause.IsPaused;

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
            StageUpgrades.ApplyStats(_player);
        }
        _pacing = new StagePacing(StagePacingConfig.Instance, _stageIndex, playerTransform, _playerHealth);
        _mechanics = new StageMechanics(_stage, playerTransform);
        _run = new RunStats(_stageIndex);
        if (_stage != null)
        {
            _run.IsToggleStage = _stage.HitMode == HitMode.Toggle;
            _run.IsBossStage = _stage.Kind == StageKind.Boss;
            _run.BossName = _stage.HasBoss ? _stage.BossName : string.Empty;
        }

        _score = new StageScore(_scorePerColorBit, _stage != null ? _stage.ComboGoal : 0);
        string stageTitle = _stage != null ? $"STAGE {_stageIndex + 1}  {_stage.StageName}" : string.Empty;
        _ending = new StageEnding(this, _hud, _resultPanel, _goalToasts, _playerLook, _score, stageTitle, _campaign);
        _pause = new StagePause(_hud, () => State, GoToNextStage);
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

    // 방어막으로 막은 피격은 OnDamaged가 오지 않으므로 별 평가에 세지 않는다.
    private void HandlePlayerDamaged(int damage) => _score.AddHit();

    private void Start()
    {
        if (_stage == null)
        {
            StageNavigation.ToStageSelect();
            return;
        }

        if (_resultPanel != null)
        {
            _resultPanel.NextRequested += GoToNextStage;
            _resultPanel.RetryRequested += StageNavigation.Retry;
            _resultPanel.HomeRequested += StageNavigation.ToStageSelect;
        }

        _dev = new StageDevTools(_hud, _pacing, DevClearStage);
        _hud.PauseRequested += _pause.Request;
        _hud.PausePanel.ResumeRequested += () => _pause.Set(false);
        _hud.PausePanel.RetryRequested += StageNavigation.Retry;
        _hud.PausePanel.HomeRequested += StageNavigation.ToStageSelect;

        _hud.SetScore(_score.Score);
        StartCoroutine(RunStage());
    }

    private void Update()
    {
        if (State == GameState.Playing)
        {
            _pacing.Tick(Time.deltaTime);
            _dev.Tick(Time.deltaTime);
        }
        StageClock.Advance(Time.deltaTime);
        // 막 공개 연출이 끝나기 전에는 R·N·Esc가 결과 버튼처럼 쓰이지 않고, Esc는 연출 건너뛰기만 한다.
        if (_ending.InputLocked)
        {
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) _ending.SkipReveal();
        }
        else if (EndingPending)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.nKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)) GoToNextStage();
        }
        else
        {
            _pause.HandleKeys();
        }
    }

    // 판이 끝나면(클리어·게임오버) 안내를 지우고, 진행 속도 보정과 스테이지 장치를 멈추고, DEV 창과 일시정지 버튼을 숨긴다.
    private void EndPlay()
    {
        _hud.SetHint(string.Empty);
        _dev.Hide();
        _hud.SetPauseButtonVisible(false);
        _pacing.Stop();
        _mechanics.Stop();
    }

    // 결과 팝업의 다음 스테이지 버튼과 N 키가 함께 쓴다.
    private void GoToNextStage()
    {
        if (EndingPending)
        {
            StageNavigation.ToEnding();
            return;
        }
        if (State != GameState.StageClear || !HasNextStage()) return;

        StageNavigation.ToStage(_stageIndex + 1);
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
        StageUpgrades.ApplyOnPlay(_playerHealth, _itemDropper, _stage.ItemPool, _spawner != null ? _spawner.MaxPositionX * 0.8f : 1.5f);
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
        if (_pause.IsPaused) _pause.Set(false);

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

        bool campaignClear = !HasNextStage() && _stageIndex >= CampaignProgress.TotalStages - 1;
        EndingPending = campaignClear && !CampaignProgress.EndingSeen;
        _ending.Finish(campaignClear);
        GameRules.Reset();
        StageSettlement.Result settlement = SettleRun(cleared: true);
        State = campaignClear ? GameState.CampaignClear : GameState.StageClear;

        SetAttackEnabled(false);
        _ending.ShowClear(settlement, campaignClear, !campaignClear && HasNextStage(), EndingPending);
    }

    private void SetAttackEnabled(bool enabled)
    {
        if (_playerAttack != null) _playerAttack.enabled = enabled;
    }

    private void HandleEnemyKilled(Enemy enemy)
    {
        if (State == GameState.GameOver) return;

        _score.AddKill(enemy);
        _hud.SetScore(_score.Score);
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
        _ending.ShowGameOver(settlement);
    }

    // 한 판의 기록을 마무리해 정산한다. 클리어면 캠페인 진행(클리어·최고 점수·별)도 StageSettlement가 함께 저장한다.
    private StageSettlement.Result SettleRun(bool cleared)
    {
        _run.Detach();
        _run.HitsTaken = _score.HitsTaken;
        _run.MaxCombo = ComboTracker.Max;
        _run.HpLeft = _playerHealth != null ? _playerHealth.CurrentHealth : 0;
        _run.Duration = Time.time - _playStartTime;

        StageSettlement.Result result = cleared
            ? StageSettlement.SettleClear(_run, _score.Score, _stage.ComboGoal)
            : StageSettlement.SettleGameOver(_run);
        Debug.Log($"[Pacing] Stage {_stageIndex + 1} {_pacing.Summary()}");
        return result;
    }

    // 앱이 백그라운드로 가면 자동으로 일시정지한다. 포커스는 모바일에서만 본다(에디터·PC는 창을 옮길 때마다 멈추지 않게).
    private void OnApplicationPause(bool paused)
    {
        if (paused) _pause.Request();
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && Application.isMobilePlatform) _pause.Request();
    }
}
