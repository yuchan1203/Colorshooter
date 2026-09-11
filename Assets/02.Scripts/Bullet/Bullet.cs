using UnityEngine;

public class Bullet : MonoBehaviour
{
    private SpriteRenderer _spriteRenderer;
    public ColorType CurrentColor { get; private set; }

    [SerializeField] private int _matchDamage = 10;     // 같은 색상 데미지
    [SerializeField] private int _mismatchDamage = 1;   // 다른 색상 데미지
    [SerializeField] private float _destroyTime = 5f;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        Destroy(gameObject, _destroyTime);
    }

    public void Init(ColorType colorType)
    {
        CurrentColor = colorType;
        _spriteRenderer.color = PlayerColor.GetUnityEngineColor(colorType);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject.CompareTag("Enemy"))
        {
            if (other.gameObject.TryGetComponent<HealthComponent>(out var healthComponent))
            {
                other.gameObject.TryGetComponent<Enemy>(out var enemy);
                ColorType enemyColor = (enemy != null) ? enemy.CurrentColor : ColorType.Red;
                int damage = (enemyColor == CurrentColor) ? _matchDamage : _mismatchDamage;
                Debug.Log($"총알 데미지: {damage}");
                healthComponent.TakeDamage(damage);
            }

            Destroy(gameObject);
        }
    }
}