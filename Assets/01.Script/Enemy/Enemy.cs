using System;
using System.Collections.Generic;
using UnityEngine;

// 적의 체력은 색 마스크이며, None이 되면 처치된다.
public abstract class Enemy : MonoBehaviour
{
    private static readonly List<Enemy> _all = new List<Enemy>();

    // 현재 살아 있는 적. 순회 중 스폰될 수 있으므로 뒤에서부터 돈다.
    public static IReadOnlyList<Enemy> All => _all;
    public static int ActiveCount => _all.Count;

    // 아직 처리해야 하는 적이 남았는지. 게임 영역 아래 끝을 지난 적은 빠진 것으로 본다(클리어 판정용).
    public static bool AnyInPlay()
    {
        for (int i = _all.Count - 1; i >= 0; i--)
        {
            if (_all[i] != null && _all[i].IsInPlay) return true;
        }
        return false;
    }

    // 보스가 쓰러질 때 남은 졸개를 함께 터뜨린다. 아이템 처치와 같아 점수만 주고 드롭·콤보는 없다.
    public static void PopAllExcept(Enemy keep)
    {
        for (int i = _all.Count - 1; i >= 0; i--)
        {
            if (i >= _all.Count) continue;
            Enemy enemy = _all[i];
            if (enemy != null && enemy != keep) enemy.PopByItem();
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _all.Clear();

    public static event Action<Enemy> Killed;
    // 토글 모드에서 틀린 색을 맞아 색이 더해졌을 때 (업적 판정용)
    public static event Action<Enemy> WrongColorHit;
    // 처치되지 않고 화면 아래로 빠져나갔을 때 (진행 속도 보정용)
    public static event Action<Enemy> Escaped;
    // 게임 영역 안으로 처음 들어왔을 때 한 번 (도감의 만남 기록용)
    public static event Action<Enemy> Appeared;
    private bool _appeared;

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
    private Vector3 _baseScale;

    // 보스처럼 스테이지마다 크기가 다른 적, 어미의 작은 새끼가 프리팹 크기에 배율을 곱한다.
    public void ScaleBase(float factor) => _baseScale *= factor;
    private float _pulseTimer;
    private float _pulseDuration;
    private float _pulseAmount;
    private float _punchTimer;
    private float _flashTimer;
    private float _deflectTimer;
    private bool _isDead;
    private float _spawnTimer;
    private float _bobPhase;

    private const float SpawnPopDuration = 0.22f;
    private const float FlashDuration = 0.18f;
    private const float DeflectDuration = 0.12f;
    private static readonly Color PenaltyFlashColor = new Color(0.12f, 0.12f, 0.12f);

    protected virtual void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        Look = EnemyLook.Attach(this, _spriteRenderer);
        _baseScale = transform.localScale;
        _spawnTimer = SpawnPopDuration;
        _bobPhase = UnityEngine.Random.value * Mathf.PI * 2f;
    }

    private void OnEnable()
    {
        _all.Add(this);
    }

    private void OnDisable()
    {
        _all.Remove(this);
    }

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
            _deflectTimer = DeflectDuration;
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
        _punchTimer = _punchDuration;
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
            _punchTimer = _punchDuration;
            if (Look != null) Look.Hit();
            if (penalty)
            {
                ComboTracker.Break();
                // 흡수형이 삼킨 경우는 자기 연출(Juice.Swallow)이 대신한다.
                if (!_ownPenaltyFx)
                {
                    _flashTimer = FlashDuration;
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

    protected void FireBullet(GameObject prefab, ColorType color, Vector2 velocity, Vector2 origin)
    {
        if (prefab == null) return;

        GameObject bulletObj = Instantiate(prefab, origin, Quaternion.identity);
        if (bulletObj.TryGetComponent<EnemyBullet>(out var bullet)) bullet.Init(color, velocity, HitMode);
    }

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
        UpdateScale();
        UpdateFlash();

        // 스테이지 클리어가 막히지 않도록 화면 아래로 빠진 적은 제거한다.
        // 게임 영역 아래로 화면이 남는 길쭉한 화면(PlayfieldCamera.VisibleBottom)에서는 보이는 곳 밖에서 지운다.
        if (!_isDead && DespawnBelowScreen && transform.position.y < Mathf.Min(_despawnY, PlayfieldCamera.VisibleBottom - 1f)) Escape();
    }

    // 씨앗(초원의 수문장, GameDesign 6.1.1): 정한 시간(적 시계) 동안 움직이지 않고 씨앗 그림으로만 보이다가 제 모습으로 자란다.
    // 씨앗도 보통 규칙대로 맞으므로 원색 씨앗은 같은 색 한 발에 터진다.
    private float _seedTimer;
    private SpriteRenderer _seedBody;
    private SpriteRenderer _seedPattern;
    private readonly List<SpriteRenderer> _hiddenForSeed = new List<SpriteRenderer>();

    public bool IsSeed => _seedTimer > 0f;

    public void HoldAsSeed(float seconds, Sprite body, Sprite pattern)
    {
        if (seconds <= 0f || body == null) return;
        _seedTimer = seconds;
        _hiddenForSeed.Clear();
        foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>())
        {
            if (!r.enabled) continue;
            r.enabled = false;
            _hiddenForSeed.Add(r);
        }
        _seedBody = NewSeedLayer("SeedBody", body, 0);
        _seedPattern = NewSeedLayer("SeedPattern", pattern, 2);
    }

    private SpriteRenderer NewSeedLayer(string name, Sprite sprite, int order)
    {
        if (sprite == null) return null;
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        SpriteRenderer r = obj.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerID = _spriteRenderer.sortingLayerID;
        r.sortingOrder = order;
        r.sharedMaterial = _spriteRenderer.sharedMaterial;
        return r;
    }

    // 씨앗이면 true(이번 프레임 움직이지 않는다).
    private bool UpdateSeed()
    {
        if (_seedTimer <= 0f) return false;
        _seedTimer -= Dt;
        if (_seedBody != null) _seedBody.color = CurrentColor.ToColor();
        if (_seedTimer > 0f) return true;

        if (_seedBody != null) Destroy(_seedBody.gameObject);
        if (_seedPattern != null) Destroy(_seedPattern.gameObject);
        foreach (SpriteRenderer r in _hiddenForSeed)
        {
            if (r != null) r.enabled = true;
        }
        _hiddenForSeed.Clear();
        _spawnTimer = SpawnPopDuration;
        Juice.EnemyHit(transform.position, CurrentColor);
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
    protected void Pulse(float amount, float duration)
    {
        _pulseAmount = amount;
        _pulseDuration = duration;
        _pulseTimer = duration;
    }

    // 종류별 모양 변형(돌진형의 웅크림·늘어남 등). 가로·세로 배율.
    protected virtual Vector2 ShapeScale => Vector2.one;

    // 스케일 = 등장 팝인 × 색 변경 펀치 × 헛탄 찌그러짐 × 숨쉬기 × 부풂 × 모양 변형
    private void UpdateScale()
    {
        float scale = 1f;

        if (_spawnTimer > 0f)
        {
            _spawnTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(_spawnTimer / SpawnPopDuration);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            scale *= Mathf.Lerp(0.2f, 1f, eased) * (1f + 0.15f * Mathf.Sin(t * Mathf.PI));
        }

        scale *= 1f + 0.035f * Mathf.Sin(Time.time * 5f + _bobPhase);

        if (_punchTimer > 0f)
        {
            _punchTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(_punchTimer / _punchDuration);
            scale *= Mathf.Lerp(1f, _punchScale, t);
        }

        float squashX = 1f;
        if (_deflectTimer > 0f)
        {
            _deflectTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(_deflectTimer / DeflectDuration);
            squashX = Mathf.Lerp(1f, 0.78f, t);
        }

        if (_pulseTimer > 0f)
        {
            _pulseTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(_pulseTimer / _pulseDuration);
            // 빠르게 부풀고(앞 30%) 살짝 줄었다가 돌아온다.
            scale *= 1f + _pulseAmount * (t < 0.3f ? t / 0.3f : Mathf.Cos((t - 0.3f) / 0.7f * Mathf.PI * 1.5f) * (1f - t));
        }

        Vector2 shape = ShapeScale;
        if (Look != null) shape = Vector2.Scale(shape, Look.IdleScale);

        transform.localScale = new Vector3(_baseScale.x * scale * squashX * shape.x, _baseScale.y * scale * shape.y, _baseScale.z);
    }

    private void UpdateFlash()
    {
        if (_flashTimer <= 0f || _spriteRenderer == null) return;

        _flashTimer -= Time.deltaTime;
        float t = Mathf.Clamp01(_flashTimer / FlashDuration);
        _spriteRenderer.color = Color.Lerp(CurrentColor.ToColor(), PenaltyFlashColor, t);
    }
}
