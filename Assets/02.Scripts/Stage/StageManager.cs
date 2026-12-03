using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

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
    [SerializeField] private Button _devClearButton;
    [SerializeField] private int _scorePerColorBit = 100;
    [SerializeField] private float _introTime = 2f;

    private HealthComponent _playerHealth;
    private StageConfig _stage;
    private int _stageIndex;
    private int _score;
    private int _hitsTaken;
    private bool _isPaused;
    private RunStats _run;
    private float _playStartTime;
    private StagePacing _pacing;
    private bool _showDevPace;
    private float _devPaceTimer;

    public GameState State { get; private set; } = GameState.Intro;

    private void Awake()
    {
        Time.timeScale = 1f;
        GameRules.Reset();
        StageClock.Reset();
        ComboTracker.ResetStage();
        Juice.Warmup();
        _stageIndex = Mathf.Clamp(CampaignProgress.SelectedStageIndex, 0, CampaignProgress.TotalStages - 1);
        _stage = _campaign != null ? _campaign.GetStage(_stageIndex) : null;
        if (_player != null) _playerHealth = _player.GetComponent<HealthComponent>();
        _pacing = new StagePacing(StagePacingConfig.Instance, _stageIndex, _player != null ? _player.transform : null, _playerHealth);
        _run = new RunStats(_stageIndex);
        if (_stage != null)
        {
            _run.IsToggleStage = _stage.HitMode == HitMode.Toggle || _stage.RuleFlipPhase > 0f;
            _run.IsBossStage = (_stageIndex + 1) % 10 == 0;
        }
    }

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
        EnemyBullet.CancelEnabled = false;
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

        if (_devClearButton != null)
        {
            // 환경설정의 개발자 묶음에서 버튼 표시를 따로 끌 수 있다.
            _devClearButton.gameObject.SetActive(GameSettings.DevMode && GameSettings.DevClearButton);
            UiAudio.AddClick(_devClearButton);
            _devClearButton.onClick.AddListener(DevClearStage);
        }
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
            else if (keyboard.qKey.wasPressedThisFrame) LoadScene(CampaignProgress.StageSelectSceneName);
            return;
        }

        bool isFinished = State == GameState.StageClear
                          || State == GameState.GameOver
                          || State == GameState.CampaignClear;

        if (!isFinished)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) SetPaused(true);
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

    // 판이 끝나면 보정을 멈추고 개발자 표시를 숨긴다.
    private void StopPacing()
    {
        _pacing.Stop();
        _hud.SetDevPace(null);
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
        string title = $"STAGE {_stageIndex + 1}  {_stage.StageName}";
        _hud.SetStage(title);
        _hud.SetHint(string.Empty);
        _hud.ShowCenter($"STAGE {_stageIndex + 1}\n{_stage.StageName}");
        UiAudio.Play(SfxId.UiStageIntro);
        yield return new WaitForSeconds(_introTime);
        _hud.HideCenter();

        State = GameState.Playing;
        _playStartTime = Time.time;
        _pacing.Begin();
        if (_itemDropper != null) _itemDropper.Configure(_stage.ItemDropChance, _stage.ItemPool);
        EnemyBullet.CancelEnabled = _stage.BulletCancel;
        SpawnGates();
        SpawnLasers();
        if (_stage.RuleFlipPhase > 0f) StartCoroutine(RunRuleFlip());

        WaveRunner waves = new WaveRunner(_stage, _spawner, _itemDropper, _hud.SetHint);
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
        _hud.HideCenter();
        if (State == GameState.Intro) _playStartTime = Time.time;
        State = GameState.Playing;

        DestroyAll<Enemy>();
        DestroyAll<EnemyBullet>();
        DestroyAll<ColorGate>();
        DestroyAll<LaserLane>();

        CompleteStage();
    }

    private static void DestroyAll<T>() where T : Component
    {
        foreach (T item in FindObjectsByType<T>(FindObjectsSortMode.None)) Destroy(item.gameObject);
    }

    private void SpawnGates()
    {
        if (_stage.GatePrefab == null || _stage.Gates == null) return;

        foreach (GateData data in _stage.Gates)
        {
            GameObject obj = Instantiate(_stage.GatePrefab, new Vector2(data.X, data.Y), Quaternion.identity);
            if (obj.TryGetComponent<ColorGate>(out var gate))
            {
                gate.Init(data.Color, data.Width, data.MoveRange, data.MoveSpeed);
            }
        }
    }

    private void SpawnLasers()
    {
        if (_stage.Lasers == null) return;

        Transform playerTransform = _player != null ? _player.transform : null;
        foreach (LaserData data in _stage.Lasers)
        {
            GameObject obj = new GameObject("LaserLane");
            obj.AddComponent<LaserLane>().Init(data, playerTransform);
        }
    }

    // 룰 반전: RuleFlipPhase초마다 타격 모드가 바뀌며, 직전에 경고를 띄운다.
    // 웨이브와 박자가 어긋나지 않도록 스테이지 시간으로 잰다.
    private IEnumerator RunRuleFlip()
    {
        float phase = _stage.RuleFlipPhase;
        float warn = Mathf.Clamp(_stage.RuleFlipWarn, 0.5f, phase * 0.5f);

        while (State == GameState.Playing)
        {
            yield return StageClock.Wait(phase - warn);
            if (State != GameState.Playing) yield break;

            bool toToggle = GameRules.Resolve(_stage.HitMode) == HitMode.Safe;
            _hud.SetHint(toToggle ? "곧 규칙이 반전돼요! 틀린 색에 페널티가 붙어요" : "곧 안전 규칙으로 돌아가요");
            yield return StageClock.Wait(warn);
            if (State != GameState.Playing) yield break;

            GameRules.Flipped = !GameRules.Flipped;
            bool nowToggle = GameRules.Resolve(_stage.HitMode) == HitMode.Toggle;
            Juice.RuleFlip(nowToggle);
            _hud.SetHint(nowToggle ? "위험 구간! 틀린 색을 쏘면 색이 더해져요" : "안전 구간! 틀린 색을 쏴도 괜찮아요");
        }
    }

    private void CompleteStage()
    {
        _hud.SetHint(string.Empty);
        if (_devClearButton != null) _devClearButton.gameObject.SetActive(false);
        StopPacing();

        Juice.StageClear();
        GameRules.Reset();
        bool firstClear = !CampaignProgress.IsCleared(_stageIndex);
        int previousStars = CampaignProgress.GetStars(_stageIndex);
        CampaignProgress.MarkCleared(_stageIndex);
        bool isNewBest = CampaignProgress.SubmitScore(_stageIndex, _score);

        StageResult result = new StageResult(_score, _hitsTaken, ComboTracker.Max, _stage.ComboGoal,
            isNewBest, CampaignProgress.GetBestScore(_stageIndex));
        CampaignProgress.SubmitStars(_stageIndex, result.Stars);

        _run.Cleared = true;
        _run.FirstClear = firstClear;
        _run.Stars = result.Stars;
        _run.NewStars = Mathf.Max(0, result.Stars - previousStars);
        StageSettlement.Result settlement = SettleRun();
        int gold = settlement.Gold.Total;

        bool campaignClear = !HasNextStage() && _stageIndex >= CampaignProgress.TotalStages - 1;
        State = campaignClear ? GameState.CampaignClear : GameState.StageClear;

        string title = campaignClear ? "CAMPAIGN CLEAR!" : "STAGE CLEAR!";
        string subtitle = campaignClear ? "모든 색을 되찾았습니다" : $"STAGE {_stageIndex + 1}  {_stage.StageName}";
        bool hasNext = !campaignClear && HasNextStage();

        if (_resultPanel != null)
        {
            _resultPanel.ShowClear(title, subtitle, result.Stars, _score, result.IsNewBest, result.BestScore, gold, hasNext);
        }
        else
        {
            _hud.ShowCenter($"{title}\n점수 {_score}\n\nR 다시 도전\nEsc 스테이지 선택");
        }

        if (_goalToasts != null) _goalToasts.Enqueue(settlement.NewGoals, ResultSequencePlaying);
    }

    // 목표 알림은 결과 팝업의 별·골드·최고 기록 연출이 끝난 뒤 띄워 소리가 겹치지 않게 한다.
    private bool ResultSequencePlaying() => _resultPanel != null && _resultPanel.IsPlayingSequence;

    private void HandleEnemyKilled(Enemy enemy)
    {
        if (State == GameState.GameOver) return;

        _score += enemy.InitialColor.BitCount() * enemy.ScoreMultiplier * _scorePerColorBit;
        _hud.SetScore(_score);
    }

    private void HandlePlayerDied()
    {
        if (State == GameState.GameOver) return;

        State = GameState.GameOver;
        StopAllCoroutines();

        if (_player != null && _player.TryGetComponent<PlayerAttack>(out var attack))
        {
            attack.enabled = false;
        }

        _hud.SetHint(string.Empty);
        if (_devClearButton != null) _devClearButton.gameObject.SetActive(false);
        StopPacing();
        StageSettlement.Result settlement = SettleRun();
        int gold = settlement.Gold.Total;
        if (_resultPanel != null) _resultPanel.ShowGameOver($"STAGE {_stageIndex + 1}  {_stage.StageName}", _score, gold);
        else _hud.ShowCenter($"GAME OVER\n점수 {_score}\n\nR 같은 스테이지 다시 도전\nEsc 스테이지 선택");
        if (_goalToasts != null) _goalToasts.Enqueue(settlement.NewGoals, ResultSequencePlaying);
        Time.timeScale = 0f;
    }

    // 한 판의 기록을 마무리하고 골드·통계·목표를 반영한다.
    private StageSettlement.Result SettleRun()
    {
        _run.Detach();
        _run.HitsTaken = _hitsTaken;
        _run.MaxCombo = ComboTracker.Max;
        _run.HpLeft = _playerHealth != null ? _playerHealth.CurrentHealth : 0;
        _run.Duration = Time.time - _playStartTime;

        StageSettlement.Result result = StageSettlement.Settle(_run);
        StageSettlement.GoldBreakdown gold = result.Gold;
        Debug.Log($"[Settlement] {_run} gold={gold.Total} (kill {gold.Kill}, clear {gold.Clear}, stars {gold.Stars})" +
                  $" newGoals={string.Join(",", result.NewGoals.ConvertAll(g => g.Id))}");
        Debug.Log($"[Pacing] Stage {_stageIndex + 1} {_pacing.Summary()}");
        return result;
    }

    private void SetPaused(bool paused)
    {
        _isPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        UiAudio.Play(paused ? SfxId.UiPause : SfxId.UiResume);

        if (paused) _hud.ShowCenter("일시정지\n\nEsc 계속\nQ 스테이지 선택");
        else _hud.HideCenter();
    }

    private void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
