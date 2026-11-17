using System;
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

    protected SpriteRenderer _spriteRenderer;
    private Vector3 _baseScale;
    private float _punchTimer;
    private bool _isDead;

    protected virtual void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _baseScale = transform.localScale;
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

    // 탄이 맞았을 때 호출. 색을 갱신하고, 마스크가 비면 처치한다.
    public void ApplyHit(ColorType bulletColor)
    {
        if (_isDead) return;

        ColorType next = CurrentColor.Apply(bulletColor, HitMode);

        if (next == ColorType.None)
        {
            HandleDeath();
            return;
        }

        if (next != CurrentColor)
        {
            CurrentColor = next;
            RefreshVisual();
            _punchTimer = _punchDuration;
        }
    }

    protected virtual void HandleDeath()
    {
        _isDead = true;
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

        _isDead = true;
        HealthComponent healthComponent = other.GetComponentInParent<HealthComponent>();
        if (healthComponent != null) healthComponent.TakeDamage(_damage);

        Destroy(gameObject);
    }

    protected abstract void Move();

    private void Update()
    {
        Move();
        UpdatePunch();

        // 화면 아래로 빠져나간 적은 제거 (스테이지 클리어가 막히지 않도록)
        if (transform.position.y < _despawnY)
        {
            _isDead = true;
            Destroy(gameObject);
        }
    }

    // 색이 바뀔 때 짧게 커졌다가 돌아오는 연출
    private void UpdatePunch()
    {
        if (_punchTimer <= 0f) return;

        _punchTimer -= Time.deltaTime;
        float t = Mathf.Clamp01(_punchTimer / _punchDuration);
        transform.localScale = _baseScale * Mathf.Lerp(1f, _punchScale, t);
    }
}
