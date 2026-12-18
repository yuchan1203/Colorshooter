using System;
using UnityEngine;
using Random = UnityEngine.Random;

// 보스 10종(GameDesign 6.1.1). 스테이지 시트 보스 시트의 '보스 종류'. 데이터에 숫자로 저장되므로 새 값은 맨 뒤에만 더한다.
public enum BossType
{
    BigSlime = 0, Beach = 1, BigShooter = 2, Meadow = 3, BigOnion = 4,
    Hill = 5, BigTeleport = 6, Night = 7, BigCaterpillar = 8, Rainbow = 9
}

public static class BossTypeExtensions
{
    // 중간 보스(대왕 ○○ 슬라임)는 5·15·25·35·45번, 나머지 다섯은 막 보스다(GameDesign 5.4).
    public static bool IsMiddle(this BossType type)
    {
        return type == BossType.BigSlime || type == BossType.BigShooter || type == BossType.BigOnion
            || type == BossType.BigTeleport || type == BossType.BigCaterpillar;
    }
}

// 보스 탄 모양: 부채꼴(단계마다 1 → 3 → 5발), 조준탄(늘 한 발)
public enum BossShot { Fan = 0, Aimed = 1 }

// 껍질 여러 겹을 차례로 깨야 하는 보스. 껍질마다 색이 있다(시트, 겉 → 속).
// 껍질이 깨지면 다음 단계로 넘어가 잠시 무적 후 새 껍질이 생기고, 한동안 맞지 않으면 그 껍질의 처음 색까지 색이 되살아난다.
public class BossEnemy : Enemy
{
    public static BossEnemy Current { get; private set; }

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
    [SerializeField] private GameObject _dropPrefab;   // 대왕 애벌레가 껍질이 깨질 때 떨어뜨리는 애벌레

    private GameObject[] _minions;
    private ColorType[] _shellColors;
    private BossShot _shot = BossShot.Fan;
    private BossType _type;
    private BossPattern _pattern;

    // 흔들기의 가운데 x. 순간이동한 보스는 옮긴 자리를 가운데로 흔든다.
    private const float MaxSwayX = 1.7f;
    private float _swayCenter;

    private static readonly ColorType[] ShotColors =
    {
        ColorType.Red, ColorType.Green, ColorType.Blue,
        ColorType.Yellow, ColorType.Magenta, ColorType.Cyan
    };

    private Transform _target;
    private int _shellsLeft;
    private bool _entered;
    private float _swayTime;
    private float _fireTimer;
    private float _regenTimer;
    private bool _sheetRegen = true;
    private float _summonTimer;
    private float _invulnerableTimer;
    private float _sinceLastHit;

    // 껍질 고리(GameDesign 7.2): 남은 껍질 수만큼 몸을 감싸고 천천히 돈다. 안쪽부터 Ring1·2·3.
    private const int MaxRings = 3;
    private readonly SpriteRenderer[] _rings = new SpriteRenderer[MaxRings];
    // 무적 중 반짝이는 별빛 자리(1유닛 기준)와 크기
    private static readonly Vector3[] SparkSpots =
    {
        new Vector3(-0.36f, 0.38f, 1f), new Vector3(0.38f, 0.19f, 0.78f),
        new Vector3(-0.21f, -0.32f, 0.67f), new Vector3(0.32f, -0.32f, 0.89f)
    };
    private SpriteRenderer[] _sparks;

    public int ShellsLeft => _shellsLeft;
    public int ShellCount => _shellCount;
    public BossType Type => _type;
    // 지금 단계(첫 껍질이 0). 껍질이 깨질 때마다 하나씩 오른다.
    public int Phase => Mathf.Clamp(_shellCount - _shellsLeft, 0, _shellCount - 1);
    // 지금 껍질의 처음 색. 색 재생은 여기까지만 되살린다.
    public GameObject DropPrefab => _dropPrefab;

    public ColorType ShellColor => _shellColors != null && Phase < _shellColors.Length && _shellColors[Phase] != ColorType.None ? _shellColors[Phase] : ColorType.White;

    // 다음 껍질의 색. 마지막 껍질이면 None(대왕 양파가 배에 비춰 미리 보인다).
    public ColorType NextShellColor
    {
        get
        {
            int next = _shellCount - _shellsLeft + 1;
            if (next >= _shellCount) return ColorType.None;
            return _shellColors != null && next < _shellColors.Length && _shellColors[next] != ColorType.None ? _shellColors[next] : ColorType.White;
        }
    }

    public override int ScoreMultiplier => _shellCount;
    public override bool IsBoss => true;

    protected override bool DespawnBelowScreen => false;

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, ColorType.White, hitMode);
        _target = targetPlayer;
        _shellsLeft = _shellCount;
        _fireTimer = _fireInterval;
        _summonTimer = _summonInterval * 0.5f;
        Current = this;
        CreateRings();
        Juice.Sfx(SfxId.BossAppear);
    }

    // 보스 스테이지의 설정(GameDesign 6.1)을 덮어쓴다. Init 뒤 웨이브가 부른다.
    public void Configure(BossSettings settings)
    {
        if (settings == null) return;

        _shellCount = Mathf.Clamp(settings.Shells, 1, MaxRings);
        _shellsLeft = _shellCount;
        _sheetRegen = settings.Regen;
        _fireInterval = settings.FireInterval;
        _fireTimer = _fireInterval;
        _summonInterval = settings.SummonInterval;
        _summonTimer = _summonInterval * 0.5f;
        _maxMinions = settings.MaxMinions;
        _minions = settings.Minions;
        _type = settings.Type;
        _shellColors = settings.ShellColors;
        _shot = settings.Shot;
        _pattern = BossPattern.Create(_type, this);
        if (Look != null && EnemyArtSet.Instance != null) Look.Restyle(EnemyArtSet.Instance.FindBoss(_type));
        ForceColor(ShellColor);
        if (settings.Scale > 0f && !Mathf.Approximately(settings.Scale, 1f)) ScaleBase(settings.Scale);
        CreateRings();
    }

    private void CreateRings()
    {
        if (Look == null) return;

        if (_sparks != null)
        {
            foreach (SpriteRenderer spark in _sparks)
            {
                if (spark != null) Destroy(spark.gameObject);
            }
        }

        for (int i = 0; i < MaxRings; i++)
        {
            if (_rings[i] != null) Destroy(_rings[i].gameObject);
            _rings[i] = i < _shellsLeft ? Look.NewPart("Ring" + (i + 1)) : null;
        }

        _sparks = new SpriteRenderer[SparkSpots.Length];
        for (int i = 0; i < SparkSpots.Length; i++)
        {
            _sparks[i] = Look.NewPart("Spark");
            if (_sparks[i] == null) continue;
            _sparks[i].transform.localPosition = new Vector3(SparkSpots[i].x, SparkSpots[i].y, 0f);
            _sparks[i].enabled = false;
        }
    }

    // 껍질이 깨지면 바깥 고리가 떨어져 나간다.
    private void DropOuterRing()
    {
        int index = _shellsLeft;
        if (index < 0 || index >= MaxRings || _rings[index] == null) return;

        SpriteRenderer ring = _rings[index];
        _rings[index] = null;
        EnemyDebris debris = EnemyDebris.Create("FallingRing", ring.transform.position, transform.lossyScale, _spriteRenderer);
        SpriteRenderer copy = debris.AddLayer(ring.sprite, 0, ring.color);
        copy.transform.rotation = ring.transform.rotation;
        debris.Launch(new Vector2(0f, -0.6f), 0f, 0.7f, 1.3f, 5f);
        Destroy(ring.gameObject);
    }

    // 고리는 천천히 돈다(안쪽과 바깥이 반대로). 무적 중에는 흰 별빛이 반짝인다. 꾸밈이라 실제 시간.
    private void UpdateLook()
    {
        for (int i = 0; i < MaxRings; i++)
        {
            if (_rings[i] == null) continue;
            float speed = i % 2 == 0 ? -360f / 14f : 360f / 18f;
            _rings[i].transform.Rotate(0f, 0f, speed * Time.deltaTime);
        }

        if (_sparks == null) return;
        bool invulnerable = _invulnerableTimer > 0f;
        for (int i = 0; i < _sparks.Length; i++)
        {
            SpriteRenderer spark = _sparks[i];
            if (spark == null) continue;
            spark.enabled = invulnerable;
            if (!invulnerable) continue;

            float wave = 0.5f + 0.5f * Mathf.Sin((Time.time + i * 0.2f) * Mathf.PI / 0.7f);
            spark.transform.localScale = Vector3.one * (SparkSpots[i].z * Mathf.Lerp(0.3f, 1f, wave));
            spark.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.2f, 1f, wave));
        }
    }

    // 그림 부품(포신 등). 패턴이 움직인다.
    public SpriteRenderer Part(string name) => Look != null ? Look.Part(name) : null;

    public Transform Target => _target;

    public bool Entered => _entered;

    // 순간이동(대왕 순간이동 슬라임). 흔들기는 새 자리를 가운데로, 흔들기 위상은 처음부터 다시 한다.
    public void Teleport(Vector2 to)
    {
        transform.position = new Vector3(to.x, to.y, transform.position.z);
        _swayCenter = to.x;
        _swayTime = 0f;
    }

    // 그림 줄의 부품 스프라이트(씨앗 등 다른 적에게 입힐 그림).
    public Sprite PartSprite(string name) => Look != null && Look.Entry != null ? Look.Entry.FindPart(name)?.Sprite : null;

    // 눈을 질끈 감은 얼굴을 이어 보인다(패턴이 숨거나 구를 때 매 프레임 부른다).
    public void Squint()
    {
        if (Look != null) Look.Hit();
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    // 혼합탄은 튕겨 낸다. 흰색 탄 한 발에 껍질이 깨지지 않게 원색으로만 벗기게 한다.
    // 튕긴 탄은 맞은 것으로 치지 않아 색 재생성도 늦추지 못한다.
    protected override ColorType ResolveHit(ColorType bulletColor, HitMode mode)
    {
        if (_invulnerableTimer > 0f || bulletColor.BitCount() > 1) return CurrentColor;

        _sinceLastHit = 0f;
        return base.ResolveHit(bulletColor, mode);
    }

    // 물풍선·물 양동이는 원색만 지우므로 보스에게도 통하지만(두 색을 함께 지워도), 껍질 직후 무적은 뚫지 못한다(GameDesign 6.1).
    protected override ColorType ResolveBomb(ColorType color)
    {
        if (_invulnerableTimer > 0f) return CurrentColor;

        _sinceLastHit = 0f;
        return base.ResolveBomb(color);
    }

    // 지우개 효과도 새 껍질 직후의 무적은 뚫지 못하고, 껍질 1겹만 깬다.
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

        DropOuterRing();
        ForceColor(ShellColor);
        bool noGuard = _pattern != null && _pattern.OnShellBroken();
        _invulnerableTimer = noGuard ? 0f : _shellInvulnerableTime;
        _fireTimer = Mathf.Min(_fireTimer, 1f);
        ShellBroken?.Invoke(_shellsLeft);
        return true;
    }

    protected override void OnPlayerContact(Collider2D player)
    {
    }

    protected override void HandleDeath()
    {
        base.HandleDeath();
        PopAllExcept(this);
    }

    protected override void Move()
    {
        float dt = Dt;
        UpdateLook();

        if (!_entered)
        {
            _entered = DescendTo(_hoverY, _enterSpeed, dt);
            return;
        }

        if (_pattern != null && _pattern.Move(dt)) return;

        // 등장 위치에서 갑자기 튀지 않도록 이동 속도를 제한한다.
        Vector3 position = transform.position;
        _swayTime += dt;
        float targetX = Mathf.Clamp(_swayCenter + Mathf.Sin(_swayTime * _swaySpeed) * _swayAmplitude, -MaxSwayX, MaxSwayX);
        position.x = Mathf.MoveTowards(position.x, targetX, 4f * dt);
        transform.position = position;

        UpdateInvulnerable(dt);
        UpdateRegen(dt);
        UpdateFire(dt);
        UpdateSummon(dt);
    }

    private void UpdateInvulnerable(float dt)
    {
        if (_invulnerableTimer > 0f) _invulnerableTimer -= dt;
    }

    private void UpdateRegen(float dt)
    {
        _sinceLastHit += dt;
        bool regen = _pattern != null ? _pattern.Regen(_sheetRegen) : _sheetRegen;
        if (!regen) return;
        ColorType shell = ShellColor;
        if (_sinceLastHit < _regenDelay || (CurrentColor & shell) == shell) return;

        _regenTimer -= dt;
        if (_regenTimer > 0f) return;

        _regenTimer = _regenInterval;
        foreach (ColorType primary in ColorTypeExtensions.Primaries)
        {
            if (CurrentColor.Has(primary) || !shell.Has(primary)) continue;
            ForceColor(CurrentColor | primary);
            Juice.Sfx(SfxId.BossRegen);
            break;
        }
    }

    // 껍질이 줄수록 발사 간격이 짧아지고 부채꼴 탄이 1 → 3 → 5발로 늘어난다.
    private void UpdateFire(float dt)
    {
        if (_bulletPrefab == null || _fireInterval <= 0f || _invulnerableTimer > 0f) return;

        _fireTimer -= dt;
        if (_fireTimer > 0f) return;

        int phase = Mathf.Clamp(_shellCount - _shellsLeft, 0, 2);
        _fireTimer = _fireInterval * (1f - 0.2f * phase);

        int bulletCount = _shot == BossShot.Aimed ? 1 : 1 + phase * 2;
        Vector2 origin = _pattern != null ? _pattern.FireOrigin() : (Vector2)transform.position;
        Vector2 aim = _target != null && ((Vector2)_target.position - origin).sqrMagnitude > 0.01f
            ? ((Vector2)_target.position - origin).normalized : Vector2.down;
        float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;

        for (int i = 0; i < bulletCount; i++)
        {
            float offset = (i - (bulletCount - 1) * 0.5f) * _fanAngle;
            float rad = (baseAngle + offset) * Mathf.Deg2Rad;
            Vector2 velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * _bulletSpeed;
            FireBullet(_bulletPrefab, ShotColors[Random.Range(0, ShotColors.Length)], velocity, origin);
        }
        Juice.Sfx(SfxId.EnemyShot, 0.85f);
    }

    // 졸개는 2마리씩 부른다. 종류를 고를 수 있고, 쌍둥이는 둘이 짝이 되도록 같은 색으로 부른다.
    private void UpdateSummon(float dt)
    {
        if (Spawner == null || _summonInterval <= 0f || _invulnerableTimer > 0f) return;

        _summonTimer -= dt;
        if (_summonTimer > 0f) return;

        _summonTimer = _summonInterval;
        if (ActiveCount >= _maxMinions) return;

        GameObject prefab = _minions != null && _minions.Length > 0 ? _minions[Random.Range(0, _minions.Length)] : null;
        Enemy minion = prefab != null ? prefab.GetComponent<Enemy>() : null;
        EnemyKind kind = minion != null ? minion.Kind : EnemyKind.Normal;
        ColorType shared = ShotColors[Random.Range(0, ShotColors.Length)];
        for (int i = 0; i < 2; i++)
        {
            ColorType color = kind == EnemyKind.Elite ? ColorType.White
                : kind == EnemyKind.Twin ? shared
                : ShotColors[Random.Range(0, ShotColors.Length)];
            if (_pattern != null) color = _pattern.MinionColor(kind, color);
            Enemy spawned = Spawner.Spawn(kind, color, HitMode, 1f, prefab);
            if (spawned != null && _pattern != null) _pattern.OnMinionSpawned(spawned, i);
        }
    }
}
