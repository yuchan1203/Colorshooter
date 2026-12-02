using System.Collections;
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
    [SerializeField] private ItemDropper _itemDropper;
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

    public GameState State { get; private set; } = GameState.Intro;

    private void Awake()
    {
        Time.timeScale = 1f;
        GameRules.Reset();
        ComboTracker.ResetStage();
        Juice.Warmup();
        _stageIndex = Mathf.Clamp(CampaignProgress.SelectedStageIndex, 0, CampaignProgress.TotalStages - 1);
        _stage = _campaign != null ? _campaign.GetStage(_stageIndex) : null;
        if (_player != null) _playerHealth = _player.GetComponent<HealthComponent>();
        _run = new RunStats(_stageIndex);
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

        _hud.SetScore(_score);
        StartCoroutine(RunStage());
    }

    private void Update()
    {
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

        if (keyboard.rKey.wasPressedThisFrame)
        {
            LoadScene(SceneManager.GetActiveScene().name);
        }
        else if (keyboard.escapeKey.wasPressedThisFrame)
        {
            LoadScene(CampaignProgress.StageSelectSceneName);
        }
        else if (keyboard.nKey.wasPressedThisFrame && State == GameState.StageClear && HasNextStage())
        {
            CampaignProgress.SelectedStageIndex = _stageIndex + 1;
            LoadScene(CampaignProgress.GameSceneName);
        }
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
        yield return new WaitForSeconds(_introTime);
        _hud.HideCenter();

        State = GameState.Playing;
        _playStartTime = Time.time;
        if (_itemDropper != null) _itemDropper.Configure(_stage.ItemDropChance, _stage.ItemPool);
        EnemyBullet.CancelEnabled = _stage.BulletCancel;
        SpawnGates();
        SpawnLasers();
        if (_stage.RuleFlipPhase > 0f) StartCoroutine(RunRuleFlip());

        WaveRunner waves = new WaveRunner(_stage, _spawner, _itemDropper, _hud.SetHint);
        yield return StartCoroutine(waves.Run());

        CompleteStage();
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
    private IEnumerator RunRuleFlip()
    {
        float phase = _stage.RuleFlipPhase;
        float warn = Mathf.Clamp(_stage.RuleFlipWarn, 0.5f, phase * 0.5f);

        while (State == GameState.Playing)
        {
            yield return new WaitForSeconds(phase - warn);
            if (State != GameState.Playing) yield break;

            bool toToggle = GameRules.Resolve(_stage.HitMode) == HitMode.Safe;
            _hud.SetHint(toToggle ? "곧 규칙이 반전돼요! 틀린 색에 페널티가 붙어요" : "곧 안전 규칙으로 돌아가요");
            yield return new WaitForSeconds(warn);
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
        string scoreLine = result.Summary + SettleRun();

        if (!HasNextStage() && _stageIndex >= CampaignProgress.TotalStages - 1)
        {
            State = GameState.CampaignClear;
            _hud.ShowCenter($"CAMPAIGN CLEAR!\n모든 색을 되찾았습니다\n{scoreLine}\n캠페인 총점 {CampaignProgress.GetTotalBestScore()}\n\nR 다시 도전\nEsc 스테이지 선택");
            return;
        }

        State = GameState.StageClear;
        string nextLine = HasNextStage() ? "N 다음 스테이지\n" : "(다음 스테이지는 준비 중)\n";
        _hud.ShowCenter($"STAGE CLEAR!\n{scoreLine}\n\n{nextLine}R 다시 도전\nEsc 스테이지 선택");
    }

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
        string goldLine = SettleRun();
        _hud.ShowCenter($"GAME OVER\n점수 {_score}{goldLine}\n\nR 같은 스테이지 다시 도전\nEsc 스테이지 선택");
        Time.timeScale = 0f;
    }

    // 한 판의 기록을 마무리하고 골드·통계를 반영한다. 결과 화면에 붙일 "\n골드 줄"을 돌려준다(받은 골드가 없으면 빈 문자열).
    private string SettleRun()
    {
        _run.Detach();
        _run.HitsTaken = _hitsTaken;
        _run.MaxCombo = ComboTracker.Max;
        _run.HpLeft = _playerHealth != null ? _playerHealth.CurrentHealth : 0;
        _run.Duration = Time.time - _playStartTime;

        StageSettlement.GoldBreakdown gold = StageSettlement.Settle(_run);
        Debug.Log($"[Settlement] {_run} gold={gold.Total}");
        string summary = gold.Summary;
        return string.IsNullOrEmpty(summary) ? string.Empty : "\n" + summary;
    }

    private void SetPaused(bool paused)
    {
        _isPaused = paused;
        Time.timeScale = paused ? 0f : 1f;

        if (paused) _hud.ShowCenter("일시정지\n\nEsc 계속\nQ 스테이지 선택");
        else _hud.HideCenter();
    }

    private void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
