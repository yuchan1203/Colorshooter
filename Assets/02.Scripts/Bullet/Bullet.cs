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

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_consumed) return;
        if (!other.CompareTag("Enemy")) return;
        if (!other.TryGetComponent<Enemy>(out var enemy)) return;

        _consumed = true;
        enemy.ApplyHit(CurrentColor);
        Destroy(gameObject);
    }
}
