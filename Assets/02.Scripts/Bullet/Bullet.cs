using UnityEngine;

// 색을 가진 탄. 적에게 맞으면 관통하지 않고 항상 소멸한다.
public class Bullet : MonoBehaviour
{
    private SpriteRenderer _spriteRenderer;
    private bool _consumed;

    public ColorType CurrentColor { get; private set; }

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
        _spriteRenderer.color = colorType.ToColor();
    }

    // 필터 게이트를 통과할 때 호출. 탄 색에 게이트 색을 OR로 합친다.
    public void AddColor(ColorType gateColor)
    {
        CurrentColor |= gateColor;
        if (_spriteRenderer != null) _spriteRenderer.color = CurrentColor.ToColor();
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_consumed) return;

        // 탄 상쇄 (9번 스테이지~): 적 탄에도 같은 타격 규칙을 적용한다. 관통은 없다.
        if (other.TryGetComponent<EnemyBullet>(out var enemyBullet))
        {
            if (!EnemyBullet.CancelEnabled) return;

            _consumed = true;
            enemyBullet.ApplyPlayerBullet(CurrentColor);
            Destroy(gameObject);
            return;
        }

        if (!other.CompareTag("Enemy")) return;
        if (!other.TryGetComponent<Enemy>(out var enemy)) return;

        _consumed = true;
        enemy.ApplyHit(CurrentColor);
        Destroy(gameObject);
    }
}
