using UnityEngine;

public class Bullet : MonoBehaviour
{
    private static readonly Color WildColor = new Color(1f, 0.85f, 0.2f);

    private SpriteRenderer _spriteRenderer;
    private bool _consumed;

    public ColorType CurrentColor { get; private set; }
    public bool IsWild { get; private set; }

    [SerializeField] private float _destroyTime = 5f;

    private TrailRenderer _trail;
    private static Material _trailMaterial;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        SetupTrail();
    }

    // 셰이더를 못 찾으면 꼬리 없이 동작한다.
    private void SetupTrail()
    {
        if (_trailMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) return;
            _trailMaterial = new Material(shader);
        }

        _trail = gameObject.AddComponent<TrailRenderer>();
        _trail.sharedMaterial = _trailMaterial;
        _trail.time = 0.16f;
        _trail.minVertexDistance = 0.05f;
        _trail.startWidth = 0.14f;
        _trail.endWidth = 0f;
        _trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _trail.receiveShadows = false;
        if (_spriteRenderer != null)
        {
            _trail.sortingLayerID = _spriteRenderer.sortingLayerID;
            _trail.sortingOrder = _spriteRenderer.sortingOrder - 1;
        }
    }

    private void SetTrailColor(Color color)
    {
        if (_trail == null) return;
        _trail.startColor = color;
        _trail.endColor = new Color(color.r, color.g, color.b, 0f);
    }

    private void Start()
    {
        Destroy(gameObject, _destroyTime);
    }

    public void Init(ColorType colorType, bool wild = false)
    {
        CurrentColor = colorType;
        IsWild = wild;

        Color display = wild ? WildColor : colorType.ToColor();
        _spriteRenderer.color = display;
        if (wild) transform.localScale *= 1.5f;

        if (_trail != null) _trail.Clear();
        SetTrailColor(display);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_consumed) return;

        // 탄 상쇄: 적 탄에도 같은 타격 규칙을 적용한다(언제나 켜져 있다).
        if (other.TryGetComponent<EnemyBullet>(out var enemyBullet))
        {
            _consumed = true;
            enemyBullet.ApplyPlayerBullet(CurrentColor, IsWild);
            Destroy(gameObject);
            return;
        }

        if (!other.CompareTag("Enemy")) return;
        if (!other.TryGetComponent<Enemy>(out var enemy)) return;

        enemy.ApplyHit(CurrentColor, IsWild);

        _consumed = true;
        Destroy(gameObject);
    }
}
