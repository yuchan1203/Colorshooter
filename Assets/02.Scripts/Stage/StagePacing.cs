using System.Collections.Generic;
using UnityEngine;

// 진행 속도 보정(GameDesign 5.5). 적을 얼마나 빨리 처리하는지·화면 압박·피격으로 실력 지표(-1 ~ +1)를 만들고,
// 진행 속도(GameClock.PaceScale: 적 시계와 StageClock)를 목표 속도 쪽으로 아주 천천히 옮긴다.
// StageManager가 만들어 플레이 시작 때 Begin, 플레이 중 매 프레임 Tick, 판이 끝나면 Stop을 부른다.
public sealed class StagePacing
{
    private readonly StagePacingConfig _config;
    private readonly Transform _player;
    private readonly HealthComponent _health;
    private readonly float _maxSpeed;

    private bool _running;
    private float _elapsed;
    private float _sinceHit = float.PositiveInfinity;
    private float _pressureTimer;
    private float _handling;   // 최근 적 처리 평가(처치 신호, 놓친 적은 -1)의 평균. -1 ~ +1
    private float _pressure;   // 최근 압박 신호. -1 ~ 0
    private float _visibleTop;
    private float _visibleBottom;

    // 판 기록(정산 로그용)
    private float _playTime;
    private float _speedTimeSum;
    private float _lowest = 1f;
    private float _highest = 1f;
    private int _kills;
    private float _killSignalSum;
    private int _escapes;
    private int _hits;
    private int _pressureSamples;
    private float _pressureSum;

    public float Indicator { get; private set; }
    public float Speed { get; private set; } = 1f;

    private bool Warming => _elapsed < _config.WarmupTime;
    private bool Holding => _sinceHit < _config.HitHoldTime;

    public StagePacing(StagePacingConfig config, int stageIndex, Transform player, HealthComponent health)
    {
        _config = config;
        _player = player;
        _health = health;
        _maxSpeed = Mathf.Max(1f, config.SpeedCap(stageIndex));
    }

    public void Begin()
    {
        if (_running) return;
        _running = true;
        ReadScreenBounds();

        Enemy.Killed += OnKilled;
        Enemy.Escaped += OnEscaped;
        Enemy.WrongColorHit += OnWrongColorHit;
        if (_health != null)
        {
            _health.OnDamaged += OnDamaged;
            _health.OnShieldBroken += OnHit;
        }
    }

    public void Stop()
    {
        if (!_running) return;
        _running = false;
        GameClock.PaceScale = 1f;

        Enemy.Killed -= OnKilled;
        Enemy.Escaped -= OnEscaped;
        Enemy.WrongColorHit -= OnWrongColorHit;
        if (_health != null)
        {
            _health.OnDamaged -= OnDamaged;
            _health.OnShieldBroken -= OnHit;
        }
    }

    public void Tick(float deltaTime)
    {
        if (!_running || deltaTime <= 0f) return;

        _elapsed += deltaTime;
        _sinceHit += deltaTime;

        _pressureTimer -= deltaTime;
        if (_pressureTimer <= 0f)
        {
            _pressureTimer = _config.PressureInterval;
            SamplePressure();
        }

        // 지표는 신호(최근 처리 평가 + 압박)를 반응 시간에 걸쳐 따라간다. 사건은 지표에서 바로 빠진다.
        float signal = Mathf.Clamp(_handling + _pressure, -1f, 1f);
        float follow = 1f - Mathf.Exp(-deltaTime / Mathf.Max(0.1f, _config.ResponseTime));
        Indicator = Mathf.Clamp(Indicator + (signal - Indicator) * follow, -1f, 1f);

        UpdateSpeed(deltaTime);
        GameClock.PaceScale = Speed;

        _playTime += deltaTime;
        _speedTimeSum += Speed * deltaTime;
        _lowest = Mathf.Min(_lowest, Speed);
        _highest = Mathf.Max(_highest, Speed);
    }

    // 속도는 목표 쪽으로 초당 상한만큼만 움직인다. 시작 직후에는 지표만 모으고, 피격 직후에는 올리지 않는다.
    private void UpdateSpeed(float deltaTime)
    {
        if (!_config.Enabled || Warming) return;

        float target = TargetSpeed(Indicator);
        if (target > Speed)
        {
            if (!Holding) Speed = Mathf.MoveTowards(Speed, target, _config.RiseRate * deltaTime);
        }
        else
        {
            Speed = Mathf.MoveTowards(Speed, target, _config.FallRate * deltaTime);
        }
    }

    // 지표 0이면 1배, +1이면 상한, -1이면 하한. 튜토리얼 스테이지는 상한이 낮아 같은 지표에서 덜 빨라진다.
    private float TargetSpeed(float indicator)
    {
        float speed = indicator >= 0f
            ? 1f + (_maxSpeed - 1f) * indicator
            : 1f + (1f - _config.MinSpeed) * indicator;
        return Mathf.Clamp(speed, Mathf.Min(1f, _config.MinSpeed), _maxSpeed);
    }

    private void OnKilled(Enemy enemy)
    {
        // 보스는 껍질을 여러 겹 깨야 해서 걸린 시간으로 판단할 수 없고, 아이템 처치는 실력 신호로 보지 않는다.
        if (enemy.KilledByItem || enemy is BossEnemy) return;

        float signal = enemy.HoverAge >= 0f ? HoverSignal(enemy.HoverAge) : HeightSignal(enemy);
        AddHandling(signal);
        _kills++;
        _killSignalSum += signal;
    }

    private void OnEscaped(Enemy enemy)
    {
        AddHandling(-1f);
        AddPenalty(_config.EscapePenalty);
        _escapes++;
    }

    private void OnWrongColorHit(Enemy enemy) => AddPenalty(_config.WrongColorPenalty);

    private void OnDamaged(int damage) => OnHit();

    private void OnHit()
    {
        _sinceHit = 0f;
        AddPenalty(_config.HitPenalty);
        _hits++;
    }

    private void AddHandling(float signal)
    {
        _handling += (signal - _handling) * _config.HandlingWeight;
    }

    private void AddPenalty(float amount)
    {
        Indicator = Mathf.Max(-1f, Indicator - amount);
    }

    // 처치 높이를 등장 높이 1, 플레이어 높이 0으로 잰다. 화면 위에서 스폰된 적은 화면 맨 위를 등장 높이로 본다.
    private float HeightSignal(Enemy enemy)
    {
        float floor = _player != null ? _player.position.y : _visibleBottom;
        float top = Mathf.Min(enemy.SpawnY, _visibleTop);
        float ratio = (enemy.transform.position.y - floor) / Mathf.Max(1f, top - floor);
        return Ramp(ratio, _config.LateKillHeight, _config.EarlyKillHeight);
    }

    // 자리 잡는 적은 자리 잡은 뒤 빨리 잡을수록 +1에 가깝다.
    private float HoverSignal(float hoverAge)
    {
        return -Ramp(hoverAge, _config.FastHoverKill, _config.SlowHoverKill);
    }

    // value가 low 이하면 -1, high 이상이면 +1, 사이는 비례
    private static float Ramp(float value, float low, float high)
    {
        return Mathf.Lerp(-1f, 1f, Mathf.InverseLerp(low, high, value));
    }

    // 화면 안 적의 수와 가장 낮은 적의 높이로 압박을 잰다. 화면에 적이 없으면 압박 없음(0)으로 둔다.
    private void SamplePressure()
    {
        int count = 0;
        float lowest = float.MaxValue;
        IReadOnlyList<Enemy> enemies = Enemy.All;
        for (int i = 0; i < enemies.Count; i++)
        {
            float y = enemies[i].transform.position.y;
            if (y > _visibleTop || y < _visibleBottom) continue;
            count++;
            lowest = Mathf.Min(lowest, y);
        }

        if (count == 0)
        {
            _pressure = 0f;
            return;
        }

        float crowd = Mathf.InverseLerp(_config.CalmEnemyCount, _config.CrowdedEnemyCount, count);
        float dangerLine = Mathf.Lerp(_visibleBottom, _visibleTop, _config.DangerZone);
        float depth = Mathf.InverseLerp(dangerLine, _visibleBottom, lowest);
        _pressure = -Mathf.Max(crowd, depth);
        _pressureSamples++;
        _pressureSum += _pressure;
    }

    private void ReadScreenBounds()
    {
        Camera camera = Camera.main;
        float center = camera != null ? camera.transform.position.y : 0f;
        float half = camera != null && camera.orthographic ? camera.orthographicSize : 5f;
        _visibleTop = center + half;
        _visibleBottom = center - half;
    }

    // 개발자 모드의 게임 화면 표시
    public string DevLabel()
    {
        string state = !_config.Enabled ? " · 꺼짐" : Warming ? " · 관찰" : Holding ? " · 상승 멈춤" : "";
        return $"[DEV] 속도 ×{Speed:0.00} · 지표 {Indicator:+0.00;-0.00;0.00}{state}";
    }

    // 정산 로그: 판의 평균·최저·최고 속도와 신호 요약
    public string Summary()
    {
        float average = _playTime > 0f ? _speedTimeSum / _playTime : 1f;
        float killSignal = _kills > 0 ? _killSignalSum / _kills : 0f;
        float pressure = _pressureSamples > 0 ? _pressureSum / _pressureSamples : 0f;
        string cap = _config.Enabled ? $"cap ×{_maxSpeed:0.00}" : "off";
        return $"speed avg ×{average:0.00} min ×{_lowest:0.00} max ×{_highest:0.00} ({cap}) E={Indicator:+0.00;-0.00;0.00} " +
               $"kills={_kills} killSignal={killSignal:+0.00;-0.00;0.00} escapes={_escapes} hits={_hits} pressure={pressure:0.00}";
    }
}
