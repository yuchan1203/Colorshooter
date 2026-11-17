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
    AllClear
}

// 스테이지 진행, 점수, 게임오버/재시작을 관리한다.
// 클리어 조건: 모든 웨이브를 스폰한 뒤 화면의 적이 전멸하면 클리어.
public class StageManager : MonoBehaviour
{
    [SerializeField] private StageConfig[] _stages;
    [SerializeField] private EnemySpawner _spawner;
    [SerializeField] private GameObject _player;
    [SerializeField] private GameHUD _hud;
    [SerializeField] private int _scorePerColorBit = 100;
    [SerializeField] private float _introTime = 2f;
    [SerializeField] private float _clearTime = 2.5f;

    private HealthComponent _playerHealth;
    private int _stageIndex;
    private int _score;

    public GameState State { get; private set; } = GameState.Intro;

    private void Awake()
    {
        Time.timeScale = 1f;
        if (_player != null) _playerHealth = _player.GetComponent<HealthComponent>();
    }

    private void OnEnable()
    {
        Enemy.Killed += HandleEnemyKilled;
        if (_playerHealth != null) _playerHealth.OnDeath += HandlePlayerDied;
    }

    private void OnDisable()
    {
        Enemy.Killed -= HandleEnemyKilled;
        if (_playerHealth != null) _playerHealth.OnDeath -= HandlePlayerDied;
    }

    private void Start()
    {
        _hud.SetScore(_score);
        StartCoroutine(RunGame());
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        bool isFinished = State == GameState.GameOver || State == GameState.AllClear;
        if (isFinished && keyboard.rKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    private IEnumerator RunGame()
    {
        for (_stageIndex = 0; _stageIndex < _stages.Length; _stageIndex++)
        {
            yield return RunStage(_stages[_stageIndex]);
            if (State == GameState.GameOver) yield break;
        }

        State = GameState.AllClear;
        _hud.ShowCenter($"ALL CLEAR!\n점수 {_score}\n\nR 키로 다시 시작");
    }

    private IEnumerator RunStage(StageConfig stage)
    {
        State = GameState.Intro;
        _hud.SetStage($"STAGE {_stageIndex + 1}  {stage.StageName}");
        _hud.SetHint(string.Empty);
        _hud.ShowCenter($"STAGE {_stageIndex + 1}\n{stage.StageName}");
        yield return new WaitForSeconds(_introTime);
        _hud.HideCenter();

        State = GameState.Playing;
        foreach (WaveData wave in stage.Waves)
        {
            if (!string.IsNullOrEmpty(wave.Hint)) _hud.SetHint(wave.Hint);

            for (int i = 0; i < wave.Count; i++)
            {
                ColorType color = wave.Colors[Random.Range(0, wave.Colors.Length)];
                _spawner.Spawn(color, stage.HitMode, wave.SpeedMultiplier);
                yield return new WaitForSeconds(wave.Interval);
            }

            yield return new WaitForSeconds(wave.DelayAfter);
        }

        // 남은 적이 전멸할 때까지 대기
        yield return new WaitUntil(() => Enemy.ActiveCount == 0);

        State = GameState.StageClear;
        _hud.SetHint(string.Empty);
        _hud.ShowCenter("STAGE CLEAR!");
        yield return new WaitForSeconds(_clearTime);
        _hud.HideCenter();
    }

    private void HandleEnemyKilled(Enemy enemy)
    {
        if (State == GameState.GameOver) return;

        _score += enemy.InitialColor.BitCount() * _scorePerColorBit;
        _hud.SetScore(_score);
    }

    private void HandlePlayerDied()
    {
        if (State == GameState.GameOver) return;

        State = GameState.GameOver;
        StopAllCoroutines();

        if (_player != null)
        {
            if (_player.TryGetComponent<PlayerAttack>(out var attack)) attack.enabled = false;
        }

        _hud.SetHint(string.Empty);
        _hud.ShowCenter($"GAME OVER\n점수 {_score}\n\nR 키로 다시 시작");
        Time.timeScale = 0f;
    }
}
