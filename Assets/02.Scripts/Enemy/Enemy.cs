using System;
using TMPro;
using UnityEngine;

// 적 스크립트. 체력은 곧 색 마스크이며, 마스크가 None이 되면 처치된다.
public abstract class Enemy : MonoBehaviour
{
    // 현재 살아있는 적 수 (스테이지 클리어 판정용)
    public static int ActiveCount { get; private set; }

    // 플레이어의 탄으로 처치되었을 때 발생 (점수 계산용)
    public static event Action<Enemy> Killed;

    [SerializeField] protected float _moveSpeed = 1f;
    [SerializeField] protected int _damage = 1;
    [SerializeField] private float _despawnY = -6f;
    [SerializeField] private float _punchDuration = 0.15f;
    [SerializeField] private float _punchScale = 1.3f;

    public ColorType CurrentColor { get; private set; } = ColorType.Red;
    public ColorType InitialColor { get; private set; } = ColorType.Red;
    public HitMode HitMode { get; private set; } = HitMode.Toggle;
    public float SpeedMultiplier { get; set; } = 1f;

    // 폭탄 같은 아이템으로 처치되었는지 (아이템 드롭/연쇄 방지용)
    public bool KilledByItem { get; private set; }

    // 점수 계산용 배율 (보스처럼 여러 겹인 적은 1보다 크다)
    public virtual int ScoreMultiplier => 1;

    protected SpriteRenderer _spriteRenderer;
    private Vector3 _baseScale;
    private float _punchTimer;
    private float _flashTimer;
    private float _deflectTimer;
    private bool _isDead;
    private ShapeMarker _marker;
    private float _spawnTimer;
    private float _bobPhase;

    private const float SpawnPopDuration = 0.22f;
    private const float FlashDuration = 0.18f;
    private const float DeflectDuration = 0.12f;
    private static readonly Color PenaltyFlashColor = new Color(0.12f, 0.12f, 0.12f);

    protected virtual void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _baseScale = transform.localScale;
        _spawnTimer = SpawnPopDuration;
        _bobPhase = UnityEngine.Random.value * Mathf.PI * 2f;
        // 색약 대응: 색과 별개로 모양 표식(원색 ●, 2차색 ◆, 흰색 ★)을 병기한다.
        if (_spriteRenderer != null) _marker = ShapeMarker.Attach(_spriteRenderer);
    }

    private void OnEnable()
    {
        ActiveCount++;
    }

    private void OnDisable()
    {
        ActiveCount--;
    }

    public virtual void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        CurrentColor = colorType;
        InitialColor = colorType;
        HitMode = hitMode;
        RefreshVisual();
    }

    // 아이템 감속 배율이 반영된 이동용 시간 간격. 적의 이동과 타이머는 Time.deltaTime 대신 이것을 쓴다.
    protected float Dt => Time.deltaTime * GameClock.EnemyScale;

    // 탄이 맞았을 때 호출. 색을 갱신하고, 마스크가 비면 처치한다.
    // wild(필살탄)면 색 규칙과 무관하게 마스크를 비운다. (보스는 껍질 1겹만 깨진다)
    public void ApplyHit(ColorType bulletColor, bool wild = false)
    {
        if (_isDead) return;

        // 안전 구역 아이템이 켜져 있으면 스테이지 규칙과 무관하게 안전 모드로 처리한다. 룰 반전 중에는 반대 모드가 된다.
        HitMode mode = PlayerEffects.SafeZoneActive ? HitMode.Safe : GameRules.Resolve(HitMode);
        ColorType next = wild ? ResolveWild() : ResolveHit(bulletColor, mode);

        // 안전 모드의 헛탄: 색이 그대로면 튕겨 나가는 연출만 보여준다.
        if (next == CurrentColor)
        {
            _deflectTimer = DeflectDuration;
            Juice.Deflect(transform.position);
            return;
        }

        SetColor(next);
        OnHitApplied(bulletColor, wild);
    }

    // 탄 색이 맞았을 때의 결과 색. 흡수형처럼 규칙이 다른 적은 이것을 재정의한다.
    protected virtual ColorType ResolveHit(ColorType bulletColor, HitMode mode)
    {
        return CurrentColor.Apply(bulletColor, mode);
    }

    // 필살탄이 맞았을 때의 결과 색. 기본은 처치(None), 보스는 무적 중이면 무효.
    protected virtual ColorType ResolveWild()
    {
        return ColorType.None;
    }

    // 탄 적용이 끝난 뒤 호출. (쌍둥이가 짝에게 같은 탄을 전달하는 용도)
    protected virtual void OnHitApplied(ColorType bulletColor, bool wild)
    {
    }

    // 힐러가 호출: 색에 비트를 더한다. 규칙과 무관하게 항상 적용된다.
    public void Heal(ColorType extra)
    {
        if (_isDead) return;

        ColorType next = (CurrentColor | extra) & ColorType.White;
        if (next != CurrentColor) ForceColor(next);
    }

    // 적 종류를 알아보도록 우상단에 작은 글자 표식을 붙인다. (색과 별개로 읽히는 정보)
    protected void AttachBadge(string text, Color color)
    {
        GameObject obj = new GameObject("Badge");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = new Vector3(0.4f, 0.4f, 0f);

        TextMeshPro tmp = obj.AddComponent<TextMeshPro>();
        tmp.text = text;
        tmp.fontSize = 4f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = color;
        tmp.rectTransform.sizeDelta = new Vector2(2f, 1f);
        tmp.sortingOrder = (_spriteRenderer != null ? _spriteRenderer.sortingOrder : 0) + 3;
    }

    // 마스크가 비었을 때 호출. true를 돌려주면 처치되지 않는다. (보스의 껍질 파괴용)
    protected virtual bool OnDepleted()
    {
        return false;
    }

    // 규칙과 무관하게 색을 바로 바꾼다. (재생성, 다음 껍질 등)
    protected void ForceColor(ColorType color)
    {
        CurrentColor = color;
        RefreshVisual();
        _punchTimer = _punchDuration;
    }

    // 프리즘 폭탄: 해당 색의 비트를 제거한다. (규칙과 무관하게 항상 제거)
    public void ApplyBomb(ColorType color)
    {
        if (_isDead) return;

        ColorType next = CurrentColor & ~color & ColorType.White;
        if (next == ColorType.None) KilledByItem = true;
        SetColor(next);
    }

    // 새 색으로 갱신. None이면 처치, 바뀌었으면 연출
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
            // 색이 늘어나는 변화(토글 모드의 페널티)는 경고 플래시로 실수임을 알린다.
            bool penalty = next.BitCount() > CurrentColor.BitCount();
            CurrentColor = next;
            RefreshVisual();
            _punchTimer = _punchDuration;
            if (penalty)
            {
                _flashTimer = FlashDuration;
                Juice.EnemyPenalty(transform.position);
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
        // 점수 배율이 1보다 큰 적(보스)은 크게 터뜨린다.
        Juice.EnemyKilled(transform.position, InitialColor, ScoreMultiplier > 1, KilledByItem);
        Killed?.Invoke(this);
        Destroy(gameObject);
    }

    private void RefreshVisual()
    {
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = CurrentColor.ToColor();
        }
        if (_marker != null) _marker.Refresh(CurrentColor.BitCount());
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_isDead) return;
        if (!other.CompareTag("Player")) return;

        OnPlayerContact(other);
    }

    // 플레이어와 닿았을 때: 기본은 피해를 주고 사라진다.
    protected virtual void OnPlayerContact(Collider2D player)
    {
        _isDead = true;
        Juice.EnemyCrash(transform.position, CurrentColor);
        HealthComponent healthComponent = player.GetComponentInParent<HealthComponent>();
        if (healthComponent != null) healthComponent.TakeDamage(_damage);

        Destroy(gameObject);
    }

    // 화면 아래로 빠졌을 때 제거할지 (보스는 제거하지 않는다)
    protected virtual bool DespawnBelowScreen => true;

    protected abstract void Move();

    private void Update()
    {
        Move();
        UpdateScale();
        UpdateFlash();

        // 화면 아래로 빠져나간 적은 제거 (스테이지 클리어가 막히지 않도록)
        if (DespawnBelowScreen && transform.position.y < _despawnY)
        {
            _isDead = true;
            Destroy(gameObject);
        }
    }

    // 스케일 연출 합성: 등장 팝인 × 색 변경 펀치 × 헛탄 찌그러짐 × 숨쉬기
    private void UpdateScale()
    {
        float scale = 1f;

        // 등장: 작게 시작해 살짝 넘치게 커졌다가 자리 잡는다.
        if (_spawnTimer > 0f)
        {
            _spawnTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(_spawnTimer / SpawnPopDuration);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            scale *= Mathf.Lerp(0.2f, 1f, eased) * (1f + 0.15f * Mathf.Sin(t * Mathf.PI));
        }

        // 가만히 있어도 살아있는 느낌이 나도록 아주 살짝 숨쉬게 한다.
        scale *= 1f + 0.035f * Mathf.Sin(Time.time * 5f + _bobPhase);

        if (_punchTimer > 0f)
        {
            _punchTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(_punchTimer / _punchDuration);
            scale *= Mathf.Lerp(1f, _punchScale, t);
        }

        // 헛탄 튕김: 옆으로 살짝 찌그러졌다 돌아온다.
        float squashX = 1f;
        if (_deflectTimer > 0f)
        {
            _deflectTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(_deflectTimer / DeflectDuration);
            squashX = Mathf.Lerp(1f, 0.78f, t);
        }

        transform.localScale = new Vector3(_baseScale.x * scale * squashX, _baseScale.y * scale, _baseScale.z);
    }

    // 페널티 경고 플래시: 어두운 색에서 원래 색으로 돌아온다.
    private void UpdateFlash()
    {
        if (_flashTimer <= 0f || _spriteRenderer == null) return;

        _flashTimer -= Time.deltaTime;
        float t = Mathf.Clamp01(_flashTimer / FlashDuration);
        _spriteRenderer.color = Color.Lerp(CurrentColor.ToColor(), PenaltyFlashColor, t);
    }
}
