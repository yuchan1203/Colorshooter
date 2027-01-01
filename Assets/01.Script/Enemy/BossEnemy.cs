using System;
using UnityEngine;
using Random = UnityEngine.Random;

// 껍질 여러 겹을 차례로 깨야 하는 보스. 껍질마다 색이 있다(시트, 겉 → 속).
// 껍질이 깨지면 다음 단계로 넘어가 잠시 무적 후 새 껍질이 생기고, 한동안 맞지 않으면 그 껍질의 처음 색까지 색이 되살아난다.
// 여기서는 설정을 나눠 주고 움직임(등장·흔들기)과 맞는 규칙을 잇는다. 껍질 상태는 BossShells, 껍질 그림은 BossShellRings,
// 탄은 BossGun, 졸개는 BossSummoner, 보스 종류마다의 고유 패턴은 BossPattern이 맡는다.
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

    private const float MaxSwayX = 1.7f;

    // 탄과 졸개의 색(흰색은 빼고 고른다)
    private static readonly ColorType[] Colors =
    {
        ColorType.Red, ColorType.Green, ColorType.Blue,
        ColorType.Yellow, ColorType.Magenta, ColorType.Cyan
    };

    private BossShells _shells;
    private BossShellRings _rings;
    private BossGun _gun;
    private BossSummoner _summoner;
    private BossPattern _pattern;
    private BossType _type;
    private bool _sheetRegen = true;
    private Transform _target;
    private bool _entered;
    private float _swayTime;
    private float _swayCenter;   // 흔들기의 가운데 x. 순간이동한 보스는 옮긴 자리를 가운데로 흔든다.

    public int ShellsLeft => _shells.Left;
    public int ShellCount => _shells.Count;
    public int Phase => _shells.Phase;
    public ColorType ShellColor => _shells.Color;
    // 다음 껍질의 색(대왕 양파가 배에 비춰 미리 보인다).
    public ColorType NextShellColor => _shells.NextColor;
    public BossType Type => _type;
    public GameObject DropPrefab => _dropPrefab;
    public Transform Target => _target;
    public bool Entered => _entered;

    public override int ScoreMultiplier => _shells.Count;
    public override bool IsBoss => true;

    protected override bool DespawnBelowScreen => false;

    public static ColorType RandomColor() => Colors[Random.Range(0, Colors.Length)];

    protected override void Awake()
    {
        base.Awake();
        _shells = new BossShells(_shellCount, _regenDelay, _regenInterval);
        _rings = new BossShellRings(Look, _spriteRenderer);
        _gun = new BossGun(this, _bulletPrefab, _fireInterval, _bulletSpeed, _fanAngle);
        _summoner = new BossSummoner(this, _summonInterval, _maxMinions);
    }

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, ColorType.White, hitMode);
        _target = targetPlayer;
        _shells.Refill();
        _gun.Restart();
        _summoner.Restart();
        Current = this;
        _rings.Create(_shells.Left);
        Juice.Sfx(SfxId.BossAppear);
    }

    // 보스 스테이지의 설정(GameDesign 6.1)을 덮어쓴다. Init 뒤 웨이브가 부른다.
    public void Configure(BossSettings settings)
    {
        if (settings == null) return;

        _shells.Configure(Mathf.Clamp(settings.Shells, 1, BossShellRings.Max), settings.ShellColors);
        _gun.Configure(settings.FireInterval, settings.Shot);
        _summoner.Configure(settings.SummonInterval, settings.MaxMinions, settings.Minions);
        _sheetRegen = settings.Regen;
        _type = settings.Type;
        _pattern = BossPattern.Create(_type, this);
        if (Look != null && EnemyArtSet.Instance != null) Look.Restyle(EnemyArtSet.Instance.FindBoss(_type));
        ForceColor(ShellColor);
        if (settings.Scale > 0f && !Mathf.Approximately(settings.Scale, 1f)) ScaleBase(settings.Scale);
        _rings.Create(_shells.Left);
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    // ── 패턴이 쓰는 것 ─────────────────────────────────────────────

    // 그림 부품(포신 등). 패턴이 움직인다.
    public SpriteRenderer Part(string name) => Look != null ? Look.Part(name) : null;

    // 그림 줄의 부품 스프라이트(씨앗 등 다른 적에게 입힐 그림).
    public Sprite PartSprite(string name) => Look != null && Look.Entry != null ? Look.Entry.FindPart(name)?.Sprite : null;

    // 순간이동(대왕 순간이동 슬라임). 흔들기는 새 자리를 가운데로, 흔들기 위상은 처음부터 다시 한다.
    public void Teleport(Vector2 to)
    {
        transform.position = new Vector3(to.x, to.y, transform.position.z);
        _swayCenter = to.x;
        _swayTime = 0f;
    }

    // 눈을 질끈 감은 얼굴을 이어 보인다(패턴이 숨거나 구를 때 매 프레임 부른다).
    public void Squint()
    {
        if (Look != null) Look.Hit();
    }

    // ── 맞는 규칙 ─────────────────────────────────────────────

    // 혼합탄은 튕겨 낸다. 흰색 탄 한 발에 껍질이 깨지지 않게 원색으로만 벗기게 한다.
    // 튕긴 탄은 맞은 것으로 치지 않아 색 재생성도 늦추지 못한다.
    protected override ColorType ResolveHit(ColorType bulletColor, HitMode mode)
    {
        if (_shells.Invulnerable || bulletColor.BitCount() > 1) return CurrentColor;

        _shells.NoteHit();
        return base.ResolveHit(bulletColor, mode);
    }

    // 물풍선·물 양동이는 원색만 지우므로 보스에게도 통하지만(두 색을 함께 지워도), 껍질 직후 무적은 뚫지 못한다(GameDesign 6.1).
    protected override ColorType ResolveBomb(ColorType color)
    {
        if (_shells.Invulnerable) return CurrentColor;

        _shells.NoteHit();
        return base.ResolveBomb(color);
    }

    // 지우개 효과도 새 껍질 직후의 무적은 뚫지 못하고, 껍질 1겹만 깬다.
    protected override ColorType ResolveWild()
    {
        if (_shells.Invulnerable) return CurrentColor;

        _shells.NoteHit();
        return ColorType.None;
    }

    protected override bool OnDepleted()
    {
        if (!_shells.Break()) return false;

        _rings.DropOuter(_shells.Left);
        ForceColor(ShellColor);
        bool noGuard = _pattern != null && _pattern.OnShellBroken();
        _shells.Guard(noGuard ? 0f : _shellInvulnerableTime);
        _gun.Hurry();
        ShellBroken?.Invoke(_shells.Left);
        return true;
    }

    protected override void OnPlayerContact(Collider2D player)
    {
    }

    protected override void HandleDeath()
    {
        base.HandleDeath();
        EnemyRegistry.PopAllExcept(this);
    }

    // ── 매 프레임 ─────────────────────────────────────────────

    protected override void Move()
    {
        float dt = Dt;
        _rings.Tick(_shells.Invulnerable);

        if (!_entered)
        {
            _entered = DescendTo(_hoverY, _enterSpeed, dt);
            return;
        }

        if (_pattern != null && _pattern.Move(dt)) return;

        Sway(dt);
        _shells.TickGuard(dt);
        Regen(dt);
        if (_shells.Invulnerable) return;

        _gun.Tick(dt, _pattern);
        _summoner.Tick(dt, _pattern);
    }

    // 등장 위치에서 갑자기 튀지 않도록 이동 속도를 제한한다.
    private void Sway(float dt)
    {
        Vector3 position = transform.position;
        _swayTime += dt;
        float targetX = Mathf.Clamp(_swayCenter + Mathf.Sin(_swayTime * _swaySpeed) * _swayAmplitude, -MaxSwayX, MaxSwayX);
        position.x = Mathf.MoveTowards(position.x, targetX, 4f * dt);
        transform.position = position;
    }

    private void Regen(float dt)
    {
        bool regen = _pattern != null ? _pattern.Regen(_sheetRegen) : _sheetRegen;
        ColorType grown = _shells.TickRegen(dt, regen, CurrentColor);
        if (grown == ColorType.None) return;

        ForceColor(CurrentColor | grown);
        Juice.Sfx(SfxId.BossRegen);
    }
}
