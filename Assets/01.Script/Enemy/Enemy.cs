using System;
using UnityEngine;

// 적의 체력은 색 마스크이며, None이 되면 처치된다.
// 여기서는 맞는 규칙과 처치·이탈, 적 종류가 함께 쓰는 움직임 도우미를 맡는다. 살아 있는 적 목록은 EnemyRegistry,
// 몸의 크기·번쩍임 반응은 EnemyBodyFx, 씨앗일 때의 겉모습은 EnemySeed, 그림 겹은 EnemyLook이 맡는다.
public abstract class Enemy : MonoBehaviour
{
    public static event Action<Enemy> Killed;
    // 토글 모드에서 틀린 색을 맞아 색이 더해졌을 때 (업적 판정용)
    public static event Action<Enemy> WrongColorHit;
    // 처치되지 않고 화면 아래로 빠져나갔을 때 (진행 속도 보정용)
    public static event Action<Enemy> Escaped;
    // 게임 영역 안으로 처음 들어왔을 때 한 번 (도감의 만남 기록용)
    public static event Action<Enemy> Appeared;

    // 종류별 처치 기록(업적 A11)용. 스포너가 넘기는 종류는 프리팹 지정과 다를 수 있어 프리팹에 직접 둔다.
    [SerializeField] private EnemyKind _kind = EnemyKind.Normal;
    [SerializeField] protected float _moveSpeed = 1f;
    [SerializeField] protected int _damage = 1;
    [SerializeField] private float _despawnY = -6f;
    [SerializeField] private float _punchDuration = 0.15f;
    [SerializeField] private float _punchScale = 1.3f;

    public ColorType CurrentColor { get; private set; } = ColorType.Red;
    public ColorType InitialColor { get; private set; } = ColorType.Red;
    public EnemyKind Kind => _kind;
    public HitMode HitMode { get; private set; } = HitMode.Toggle;
    public float SpeedMultiplier { get; set; } = 1f;
    public EnemySpawner Spawner { get; set; }

    // 아이템으로 처치되었는지 (드롭/연쇄 방지용)
    public bool KilledByItem { get; private set; }

    // 진행 속도 보정이 처치 시점을 잴 때 쓴다. 내려오는 적은 스폰 높이 대비 처치 높이로,
    // 자리 잡는 적(사격형·돌진형·보스)은 자리에 도착한 뒤 흐른 적 시계 시간(HoverAge, 도착 전에는 음수)으로 잰다.
    public float SpawnY { get; private set; }
    public float HoverAge { get; private set; } = -1f;

    // 엘리트는 점수 2배(GameDesign 6.1). 보스는 따로 정한다.
    public virtual int ScoreMultiplier => Kind.Grade() == EnemyGrade.Elite ? 2 : 1;

    // 이 적을 낸 프리팹(EnemySpawner가 넣는다). 애벌레가 뒤 마디를 같은 프리팹으로 낸다.
    public GameObject SourcePrefab { get; set; }

    // 처치 통계·도감에 한 마리로 셀지. 애벌레는 마지막 마디만 센다(점수·콤보는 마디마다).
    public virtual bool CountsAsKill => true;

    // 점수를 셀 색 비트 수. 양파는 두 겹을 더한다.
    public virtual int ScoreBits => InitialColor.BitCount();

    // 보스 판정은 이것 하나로 한다(점수 배율·껍질 수와 상관없이).
    public virtual bool IsBoss => false;

    protected SpriteRenderer _spriteRenderer;
    // 그림 겹(EnemyArtSet에 그림이 있는 종류만). 없으면 null.
    protected EnemyLook Look { get; private set; }
    private EnemyBodyFx _bodyFx;
    private EnemySeed _seed;   // 씨앗으로 심겼을 때만 있다
    private bool _isDead;
    private bool _appeared;

    // 보스처럼 스테이지마다 크기가 다른 적, 어미의 작은 새끼가 프리팹 크기에 배율을 곱한다.
    public void ScaleBase(float factor) => _bodyFx.ScaleBase(factor);

    protected virtual void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        Look = EnemyLook.Attach(this, _spriteRenderer);
        _bodyFx = new EnemyBodyFx(transform, _spriteRenderer, _punchDuration, _punchScale);
    }

    private void OnEnable() => EnemyRegistry.Add(this);

    private void OnDisable() => EnemyRegistry.Remove(this);

    public bool IsInPlay => !_isDead && (!DespawnBelowScreen || transform.position.y >= PlayfieldCamera.FieldBottom);

    public void PopByItem()
    {
        if (_isDead) return;
        KilledByItem = true;
        HandleDeath();
    }

    // 화면에 그려지는 영역. HUD가 적이 카드 뒤에 있는지 볼 때 쓴다.
    public Bounds VisualBounds => _spriteRenderer != null ? _spriteRenderer.bounds : new Bounds(transform.position, Vector3.one);

    public virtual void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        CurrentColor = colorType;
        InitialColor = colorType;
        HitMode = hitMode;
        SpawnY = transform.position.y;
        RefreshVisual();
    }

    // 감속 효과가 반영된 시간 간격. 적의 이동과 타이머는 Time.deltaTime 대신 이것을 쓴다.
    protected float Dt => Time.deltaTime * GameClock.EnemyScale;

    // wild(지우개 효과)는 색 규칙과 무관하게 마스크를 비운다.
    public void ApplyHit(ColorType bulletColor, bool wild = false)
    {
        if (_isDead) return;

        ColorType next = wild ? ResolveWild() : ResolveHit(bulletColor, GameRules.Effective(HitMode));

        if (next == CurrentColor)
        {
            _bodyFx.Deflect();
            if (Look != null) Look.Hit();
            Juice.Deflect(transform.position);
            return;
        }

        bool wrongColor = !wild && next.BitCount() > CurrentColor.BitCount();
        SetColor(next);
        _ownPenaltyFx = false;
        if (wrongColor) WrongColorHit?.Invoke(this);
        OnHitApplied(bulletColor, wild);
    }

    // 다음 색 변화의 페널티 연출(회색 플래시·물감)을 적이 직접 낸다(흡수형의 삼킴). 한 번 쓰면 꺼진다.
    private bool _ownPenaltyFx;
    protected void UseOwnPenaltyFx() => _ownPenaltyFx = true;

    // 흡수형처럼 규칙이 다른 적이 재정의한다.
    protected virtual ColorType ResolveHit(ColorType bulletColor, HitMode mode)
    {
        return CurrentColor.Apply(bulletColor, mode);
    }

    protected virtual ColorType ResolveWild()
    {
        return ColorType.None;
    }

    // 쌍둥이가 짝에게 같은 탄을 전달하는 용도
    protected virtual void OnHitApplied(ColorType bulletColor, bool wild)
    {
    }

    // 힐러용. 타격 규칙과 무관하게 항상 적용된다.
    public void Heal(ColorType extra)
    {
        if (_isDead) return;

        ColorType next = (CurrentColor | extra) & ColorType.White;
        if (next != CurrentColor) ForceColor(next);
    }

    // true를 돌려주면 처치되지 않는다. (보스 껍질용)
    protected virtual bool OnDepleted()
    {
        return false;
    }

    protected void ForceColor(ColorType color)
    {
        CurrentColor = color;
        RefreshVisual();
        _bodyFx.Punch();
    }

    public void ApplyBomb(ColorType color)
    {
        if (_isDead) return;

        ColorType next = ResolveBomb(color);
        if (next == CurrentColor) return;
        if (next == ColorType.None) KilledByItem = true;
        SetColor(next);
    }

    // 폭죽이 터져 원색을 지울 때(GameDesign 6.1). 물풍선과 같은 규칙이지만 이렇게 처치된 적은 점수·콤보를 주고 아이템만 떨어뜨리지 않는다.
    public bool NoDrop { get; private set; }

    public void ApplyBlast(ColorType color)
    {
        if (_isDead) return;

        ColorType next = ResolveBomb(color);
        if (next == CurrentColor) return;
        if (next == ColorType.None) NoDrop = true;
        SetColor(next);
    }

    protected virtual ColorType ResolveBomb(ColorType color)
    {
        return CurrentColor & ~color & ColorType.White;
    }

    protected void SetColor(ColorType next)
    {
        if (next == ColorType.None)
        {
            if (OnDepleted())
            {
                Juice.ShellBreak(transform.position);
                return;
            }
            HandleDeath();
            return;
        }

        if (next != CurrentColor)
        {
            // 색이 늘어나는 변화(토글 모드 페널티)는 경고 플래시로 알린다.
            bool penalty = next.BitCount() > CurrentColor.BitCount();
            CurrentColor = next;
            RefreshVisual();
            _bodyFx.Punch();
            if (Look != null) Look.Hit();
            if (penalty)
            {
                ComboTracker.Break();
                // 흡수형이 삼킨 경우는 자기 연출(Juice.Swallow)이 대신한다.
                if (!_ownPenaltyFx)
                {
                    _bodyFx.PenaltyFlash();
                    Juice.EnemyPenalty(transform.position);
                }
            }
            else
            {
                Juice.EnemyHit(transform.position, next);
            }
        }
    }

    protected virtual void HandleDeath()
    {
        _isDead = true;
        bool big = IsBoss;
        int combo = big || KilledByItem ? 0 : ComboTracker.RegisterKill();
        Juice.EnemyKilled(transform.position, InitialColor, big, combo);
        Killed?.Invoke(this);
        Destroy(gameObject);
    }

    private void RefreshVisual()
    {
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = CurrentColor.ToColor();
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_isDead) return;
        if (!other.CompareTag("Player")) return;

        OnPlayerContact(other);
    }

    protected virtual void OnPlayerContact(Collider2D player)
    {
        _isDead = true;
        Juice.EnemyCrash(transform.position, CurrentColor);
        HealthComponent healthComponent = player.GetComponentInParent<HealthComponent>();
        if (healthComponent != null) healthComponent.TakeDamage(_damage);

        Destroy(gameObject);
    }

    protected virtual bool DespawnBelowScreen => true;

    // hoverY까지 내려온다. 도착했으면 true.
    protected bool DescendTo(float hoverY, float speed, float dt)
    {
        Vector3 position = transform.position;
        if (position.y > hoverY)
        {
            position.y = Mathf.Max(hoverY, position.y - speed * SpeedMultiplier * dt);
            transform.position = position;
        }

        bool arrived = position.y <= hoverY;
        if (arrived && HoverAge < 0f) HoverAge = 0f;
        return arrived;
    }

    protected Vector2 DirectionTo(Transform target, Vector2 fallback)
    {
        if (target == null) return fallback;

        Vector2 toTarget = (Vector2)target.position - (Vector2)transform.position;
        return toTarget.sqrMagnitude > 0.01f ? toTarget.normalized : fallback;
    }

    protected void FireBullet(GameObject prefab, ColorType color, Vector2 velocity) => FireBullet(prefab, color, velocity, transform.position);

    protected void FireBullet(GameObject prefab, ColorType color, Vector2 velocity, Vector2 origin) => EnemyBullet.Fire(prefab, color, velocity, origin, HitMode);

    protected abstract void Move();

    private void Update()
    {
        if (!UpdateSeed()) Move();
        if (!_appeared && transform.position.y <= PlayfieldCamera.FieldTop)
        {
            _appeared = true;
            Appeared?.Invoke(this);
        }
        if (HoverAge >= 0f) HoverAge += Dt;
        _bodyFx.Tick(Look != null ? Vector2.Scale(ShapeScale, Look.IdleScale) : ShapeScale, CurrentColor);

        // 스테이지 클리어가 막히지 않도록 화면 아래로 빠진 적은 제거한다.
        // 게임 영역 아래로 화면이 남는 길쭉한 화면(PlayfieldCamera.VisibleBottom)에서는 보이는 곳 밖에서 지운다.
        if (!_isDead && DespawnBelowScreen && transform.position.y < Mathf.Min(_despawnY, PlayfieldCamera.VisibleBottom - 1f)) Escape();
    }

    // 씨앗(초원의 수문장, GameDesign 6.1.1): 정한 시간(적 시계) 동안 움직이지 않고 씨앗 그림으로만 보이다가 제 모습으로 자란다.
    // 씨앗도 보통 규칙대로 맞으므로 원색 씨앗은 같은 색 한 발에 터진다.
    public bool IsSeed => _seed != null && _seed.Growing;

    public void HoldAsSeed(float seconds, Sprite body, Sprite pattern)
    {
        if (seconds <= 0f || body == null) return;
        _seed ??= new EnemySeed(transform, _spriteRenderer);
        _seed.Begin(seconds, body, pattern);
    }

    // 씨앗이면 true(이번 프레임 움직이지 않는다).
    private bool UpdateSeed()
    {
        if (!IsSeed) return false;
        if (_seed.Tick(Dt, CurrentColor))
        {
            _bodyFx.PopIn();
            Juice.EnemyHit(transform.position, CurrentColor);
        }
        return true;
    }

    // 처치되지 않고 화면 밖으로 빠졌을 때 지운다. 아래가 아닌 쪽으로 빠지는 적(돌진형)도 이것을 부른다.
    protected void Escape()
    {
        if (_isDead) return;
        _isDead = true;
        Escaped?.Invoke(this);
        Destroy(gameObject);
    }

    // 흡수형이 틀린 색을 먹었을 때처럼 잠깐 크게 부풀었다 돌아온다(실제 시간).
    protected void Pulse(float amount, float duration) => _bodyFx.Pulse(amount, duration);

    // 종류별 모양 변형(돌진형의 웅크림·늘어남 등). 가로·세로 배율.
    protected virtual Vector2 ShapeScale => Vector2.one;
}
