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

// 스테이지 선택 화면에서 고른 "한 개" 스테이지를 진행한다.
// 클리어 조건: 모든 웨이브를 스폰한 뒤 화면의 적이 전멸하면 클리어.
// 사망하면 해당 스테이지만 다시 도전하거나, 스테이지 선택 화면으로 나가 이전 스테이지를 연습할 수 있다.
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

    public GameState State { get; private set; } = GameState.Intro;

    private void Awake()
    {
        Time.timeScale = 1f;
        GameRules.Reset();
        Juice.Warmup();
        _stageIndex = Mathf.Clamp(CampaignProgress.SelectedStageIndex, 0, CampaignProgress.TotalStages - 1);
        _stage = _campaign != null ? _campaign.GetStage(_stageIndex) : null;
        if (_player != null) _playerHealth = _player.GetComponent<HealthComponent>();
    }

    private void OnEnable()
    {
        Enemy.Killed += HandleEnemyKilled;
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
        if (_playerHealth != null)
        {
            _playerHealth.OnDeath -= HandlePlayerDied;
            _playerHealth.OnDamaged -= HandlePlayerDamaged;
        }
    }

    // 별 평가용: 피격 횟수 (방어막으로 막은 피격은 세지 않는다)
    private void HandlePlayerDamaged(int damage)
    {
        _hitsTaken++;
    }

    private void Start()
    {
        if (_stage == null)
        {
            // 제작되지 않은 스테이지라면 선택 화면으로 돌려보낸다.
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
        if (_itemDropper != null) _itemDropper.Configure(_stage.ItemDropChance, _stage.ItemPool);
        EnemyBullet.CancelEnabled = _stage.BulletCancel;
        SpawnGates();
        SpawnLasers();
        if (_stage.RuleFlipPhase > 0f) StartCoroutine(RunRuleFlip());

        foreach (WaveData wave in _stage.Waves)
        {
            if (!string.IsNullOrEmpty(wave.Hint)) _hud.SetHint(wave.Hint);
            SpawnSupplyItems(wave);

            for (int i = 0; i < wave.Count; i++)
            {
                if (wave.Formations != null && wave.Formations.Length > 0)
                {
                    SpawnFormation(wave);
                }
                else
                {
                    ColorType color = wave.Colors[Random.Range(0, wave.Colors.Length)];
                    _spawner.Spawn(wave.Kind, color, _stage.HitMode, wave.SpeedMultiplier, wave.PrefabOverride);
                }
                yield return new WaitForSeconds(wave.Interval);
            }

            yield return new WaitForSeconds(wave.DelayAfter);
        }

        // 남은 적이 전멸할 때까지 대기
        yield return new WaitUntil(() => Enemy.ActiveCount == 0);

        CompleteStage();
    }

    // 스테이지 시작 때 필터 게이트를 배치한다.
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

    // 스테이지 시작 때 레이저 레인을 배치한다.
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

    // 룰 반전: RuleFlipPhase초마다 타격 모드가 안전 ↔ 토글로 바뀐다. 반전 직전에 경고를 띄운다.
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

    // 웨이브 시작 때 보급 아이템을 화면 위에서 떨어뜨린다.
    private void SpawnSupplyItems(WaveData wave)
    {
        if (_itemDropper == null || wave.SupplyItems == null) return;

        float limit = _spawner.MaxPositionX;
        float y = _spawner.transform.position.y;
        foreach (ItemType type in wave.SupplyItems)
        {
            _itemDropper.Spawn(type, new Vector2(Random.Range(-limit, limit), y));
        }
    }

    // 편대 하나를 화면 폭 안에 들어오도록 무작위 위치에 스폰한다.
    private void SpawnFormation(WaveData wave)
    {
        FormationData formation = wave.Formations[Random.Range(0, wave.Formations.Length)];
        if (formation == null || formation.Slots == null || formation.Slots.Length == 0) return;

        float mirror = (wave.MirrorRandomly && Random.value < 0.5f) ? -1f : 1f;

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        foreach (FormationSlot slot in formation.Slots)
        {
            float x = slot.X * mirror;
            minX = Mathf.Min(minX, x);
            maxX = Mathf.Max(maxX, x);
        }

        float limit = _spawner.MaxPositionX;
        float centerMin = -limit - minX;
        float centerMax = limit - maxX;
        float centerX = centerMin <= centerMax ? Random.Range(centerMin, centerMax) : 0f;

        foreach (FormationSlot slot in formation.Slots)
        {
            _spawner.SpawnAt(wave.Kind, slot.Color, _stage.HitMode, wave.SpeedMultiplier,
                centerX + slot.X * mirror, slot.Y, wave.PrefabOverride);
        }
    }

    private void CompleteStage()
    {
        _hud.SetHint(string.Empty);

        Juice.StageClear();
        GameRules.Reset();
        CampaignProgress.MarkCleared(_stageIndex);
        bool isNewBest = CampaignProgress.SubmitScore(_stageIndex, _score);

        // 별: 클리어 1, 피격 0회 +1, 피격 0회이면서 최대 콤보가 목표 이상 +1
        int combo = Juice.MaxCombo;
        int stars = 1;
        if (_hitsTaken == 0) stars++;
        if (_hitsTaken == 0 && combo >= _stage.ComboGoal) stars++;
        CampaignProgress.SubmitStars(_stageIndex, stars);

        string starLine = $"{new string('★', stars)}  (피격 {_hitsTaken}회, 최대 콤보 {combo}/{_stage.ComboGoal})";
        string scoreLine = isNewBest
            ? $"{starLine}\n점수 {_score}  (최고 기록!)"
            : $"{starLine}\n점수 {_score}  (최고 {CampaignProgress.GetBestScore(_stageIndex)})";

        if (!HasNextStage() && _stageIndex >= CampaignProgress.TotalStages - 1)
        {
            State = GameState.CampaignClear;
            _hud.ShowCenter($"CAMPAIGN CLEAR!\n모든 색을 되찾았습니다\n{scoreLine}\n캠페인 총점 {GetCampaignTotalScore()}\n\nR 다시 도전\nEsc 스테이지 선택");
            return;
        }

        State = GameState.StageClear;
        string nextLine = HasNextStage() ? "N 다음 스테이지\n" : "(다음 스테이지는 준비 중)\n";
        _hud.ShowCenter($"STAGE CLEAR!\n{scoreLine}\n\n{nextLine}R 다시 도전\nEsc 스테이지 선택");
    }

    // 모든 스테이지의 최고 점수 합 (엔딩 화면용)
    private static int GetCampaignTotalScore()
    {
        int total = 0;
        for (int i = 0; i < CampaignProgress.TotalStages; i++) total += CampaignProgress.GetBestScore(i);
        return total;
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
        _hud.ShowCenter($"GAME OVER\n점수 {_score}\n\nR 같은 스테이지 다시 도전\nEsc 스테이지 선택");
        Time.timeScale = 0f;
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
