using System;
using UnityEngine;
using Random = UnityEngine.Random;

// 10번 스테이지 보스. 흰색 껍질 여러 겹을 하나씩 파괴해야 쓰러진다.
// - 껍질 하나가 파괴되면(마스크가 0) 잠시 무적이 된 뒤 새 흰색 껍질이 생긴다.
// - 한동안 맞지 않으면 색이 하나씩 재생성된다. (짧게 끊어서 처치해야 한다)
// - 껍질이 줄어들수록 탄막이 촘촘해지고, 주기적으로 졸개를 소환한다. (앞 스테이지 요소 총동원)
public class BossEnemy : Enemy
{
    public static BossEnemy Current { get; private set; }

    // 껍질이 하나 파괴될 때 남은 껍질 수와 함께 발생 (HUD 알림용)
    public static event Action<int> ShellBroken;

    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private int _shellCount = 3;
    [SerializeField] private float _hoverY = 3.2f;
    [SerializeField] private float _enterSpeed = 1.5f;
    [SerializeField] private float _swayAmplitude = 1.4f;
    [SerializeField] private float _swaySpeed = 0.8f;
    [SerializeField] private float _fireInterval = 2.2f;
    [SerializeField] private float _bulletSpeed = 4f;
    [SerializeField] private float _fanAngle = 18f;
    [SerializeField] private float _regenDelay = 4f;
    [SerializeField] private float _regenInterval = 2f;
    [SerializeField] private float _shellInvulnerableTime = 1.2f;
    [SerializeField] private float _summonInterval = 7f;
    [SerializeField] private int _maxMinions = 8;

    private static readonly ColorType[] ShotColors =
    {
        ColorType.Red, ColorType.Green, ColorType.Blue,
        ColorType.Yellow, ColorType.Magenta, ColorType.Cyan
    };

    private Transform _target;
    private EnemySpawner _spawner;
    private int _shellsLeft;
    private bool _entered;
    private float _swayTime;
    private float _fireTimer;
    private float _regenTimer;
    private float _summonTimer;
    private float _invulnerableTimer;
    private float _sinceLastHit;

    public int ShellsLeft => _shellsLeft;
    public int ShellCount => _shellCount;

    // 껍질 전체가 점수에 반영된다. (껍질 수 × 흰색 300점)
    public override int ScoreMultiplier => _shellCount;

    // 보스는 화면 아래로 사라지지 않는다. 접촉 피해도 없다. (플레이어 이동 범위 밖에서 탄으로만 공격)
    protected override bool DespawnBelowScreen => false;

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        // 스폰 색과 무관하게 항상 흰색 껍질로 시작한다.
        base.Init(targetPlayer, ColorType.White, hitMode);
        _target = targetPlayer;
        _shellsLeft = _shellCount;
        _fireTimer = _fireInterval;
        _summonTimer = _summonInterval * 0.5f;
        _spawner = FindFirstObjectByType<EnemySpawner>();
        Current = this;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    protected override ColorType ResolveHit(ColorType bulletColor, HitMode mode)
    {
        // 껍질이 새로 생긴 직후에는 무적
        if (_invulnerableTimer > 0f) return CurrentColor;

        _sinceLastHit = 0f;
        return base.ResolveHit(bulletColor, mode);
    }

    // 필살탄도 껍질이 새로 생긴 직후의 무적은 뚫지 못한다. 껍질 1겹만 깨진다.
    protected override ColorType ResolveWild()
    {
        if (_invulnerableTimer > 0f) return CurrentColor;

        _sinceLastHit = 0f;
        return ColorType.None;
    }

    protected override bool OnDepleted()
    {
        _shellsLeft--;
        if (_shellsLeft <= 0) return false;

        ForceColor(ColorType.White);
        _invulnerableTimer = _shellInvulnerableTime;
        _fireTimer = Mathf.Min(_fireTimer, 1f);
        ShellBroken?.Invoke(_shellsLeft);
        return true;
    }

    protected override void OnPlayerContact(Collider2D player)
    {
        // 접촉으로는 아무 일도 없다.
    }

    protected override void Move()
    {
        float dt = Dt;
        Vector3 position = transform.position;

        if (!_entered)
        {
            position.y -= _enterSpeed * SpeedMultiplier * dt;
            if (position.y <= _hoverY)
            {
                position.y = _hoverY;
                _entered = true;
            }
            transform.position = position;
            return;
        }

        // 좌우로 천천히 흔들린다. (등장 위치에서 갑자기 튀지 않도록 이동 속도를 제한)
        _swayTime += dt;
        float targetX = Mathf.Sin(_swayTime * _swaySpeed) * _swayAmplitude;
        position.x = Mathf.MoveTowards(position.x, targetX, 4f * dt);
        transform.position = position;

        UpdateInvulnerable(dt);
        UpdateRegen(dt);
        UpdateFire(dt);
        UpdateSummon(dt);
    }

    private void UpdateInvulnerable(float dt)
    {
        if (_invulnerableTimer > 0f)
        {
            _invulnerableTimer -= dt;
            // 무적 중에는 깜빡인다.
            if (_spriteRenderer != null) _spriteRenderer.enabled = ((int)(Time.time * 20f) % 2) == 0;
        }
        else if (_spriteRenderer != null && !_spriteRenderer.enabled)
        {
            _spriteRenderer.enabled = true;
        }
    }

    private void UpdateRegen(float dt)
    {
        _sinceLastHit += dt;
        if (_sinceLastHit < _regenDelay || CurrentColor == ColorType.White) return;

        _regenTimer -= dt;
        if (_regenTimer > 0f) return;

        _regenTimer = _regenInterval;
        ColorType missing = ColorType.White & ~CurrentColor;
        ColorType[] primaries = { ColorType.Red, ColorType.Green, ColorType.Blue };
        foreach (ColorType primary in primaries)
        {
            if ((missing & primary) == ColorType.None) continue;
            ForceColor((CurrentColor | primary) & ColorType.White);
            break;
        }
    }

    // 껍질이 줄어들수록 발사 간격이 짧아지고 부채꼴 탄 수가 늘어난다. (1 → 3 → 5발)
    private void UpdateFire(float dt)
    {
        if (_bulletPrefab == null || _invulnerableTimer > 0f) return;

        _fireTimer -= dt;
        if (_fireTimer > 0f) return;

        int phase = Mathf.Clamp(_shellCount - _shellsLeft, 0, 2);
        _fireTimer = _fireInterval * (1f - 0.2f * phase);

        int bulletCount = 1 + phase * 2;
        float baseAngle = -90f;
        if (_target != null)
        {
            Vector2 toTarget = (Vector2)_target.position - (Vector2)transform.position;
            baseAngle = Mathf.Atan2(toTarget.y, toTarget.x) * Mathf.Rad2Deg;
        }

        for (int i = 0; i < bulletCount; i++)
        {
            float offset = (i - (bulletCount - 1) * 0.5f) * _fanAngle;
            float rad = (baseAngle + offset) * Mathf.Deg2Rad;
            Vector2 velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * _bulletSpeed;
            ColorType color = ShotColors[Random.Range(0, ShotColors.Length)];

            GameObject bulletObj = Instantiate(_bulletPrefab, transform.position, Quaternion.identity);
            if (bulletObj.TryGetComponent<EnemyBullet>(out var bullet)) bullet.Init(color, velocity, HitMode);
        }
    }

    // 주기적으로 일반 적 두 마리를 소환한다. 이미 화면에 적이 많으면 건너뛴다.
    private void UpdateSummon(float dt)
    {
        if (_spawner == null || _invulnerableTimer > 0f) return;

        _summonTimer -= dt;
        if (_summonTimer > 0f) return;

        _summonTimer = _summonInterval;
        if (ActiveCount >= _maxMinions) return;

        for (int i = 0; i < 2; i++)
        {
            ColorType color = ShotColors[Random.Range(0, ShotColors.Length)];
            _spawner.Spawn(EnemyKind.Normal, color, HitMode);
        }
    }
}
