using UnityEngine;

// 적 스크립트
public abstract class Enemy : MonoBehaviour
{
    [SerializeField] protected float _moveSpeed = 1f;
    [SerializeField] protected int _damage = 1;
    public ColorType CurrentColor { get; protected set; } = ColorType.Red;
    
    protected SpriteRenderer _spriteRenderer;
    private HealthComponent _health;

    protected virtual void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _health = GetComponent<HealthComponent>();
    }

    private void OnEnable()
    {
        // HealthComponent의 사망 이벤트 구독 (이벤트 이름이 다르면 프로젝트에 맞게 수정)
        if (_health != null)
        {
            _health.OnDeath += HandleDeath;
        }
    }

    private void OnDisable()
    {
        // 이벤트 구독 해제
        if (_health != null)
        {
            _health.OnDeath -= HandleDeath;
        }
    }

    public virtual void Init(Transform targetPlayer, ColorType colorType)
    {
        CurrentColor = colorType;
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = PlayerColor.GetUnityEngineColor(colorType);
        }
    }

    // Bullet 등 외부에서 호출하여 HealthComponent로 데미지 전달
    public void TakeDamage(int damage)
    {
        if (_health != null)
        {
            _health.TakeDamage(damage);
        }
    }

    // 체력이 0이 되어 사망 이벤트가 발생했을 때 실행
    protected virtual void HandleDeath()
    {
        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        HealthComponent healthComponent = other.GetComponentInParent<HealthComponent>();
        if (healthComponent != null) healthComponent.TakeDamage(_damage);

        Destroy(gameObject);
    }

    protected abstract void Move();

    private void Update()
    {
        Move();
    }
}