using UnityEngine;

// 적이 쏘는 색 탄. 플레이어에게 맞으면 색과 무관하게 데미지를 준다.
// (9번 스테이지의 탄 상쇄에서 플레이어 탄과 색 규칙으로 상호작용할 예정이라 색을 보관한다.)
public class EnemyBullet : MonoBehaviour
{
    [SerializeField] private int _damage = 1;
    [SerializeField] private float _lifeTime = 10f;

    private SpriteRenderer _spriteRenderer;
    private Vector2 _velocity;
    private bool _consumed;

    public ColorType CurrentColor { get; private set; }

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        Destroy(gameObject, _lifeTime);
    }

    public void Init(ColorType color, Vector2 velocity)
    {
        CurrentColor = color;
        _velocity = velocity;
        if (_spriteRenderer != null) _spriteRenderer.color = color.ToColor();
    }

    private void Update()
    {
        transform.Translate(_velocity * Time.deltaTime, Space.World);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_consumed) return;
        if (!other.CompareTag("Player")) return;

        _consumed = true;
        HealthComponent health = other.GetComponentInParent<HealthComponent>();
        if (health != null) health.TakeDamage(_damage);

        Destroy(gameObject);
    }
}
