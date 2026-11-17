using UnityEngine;

// 색을 가진 탄. 적에게 맞으면 관통하지 않고 항상 소멸한다.
public class Bullet : MonoBehaviour
{
    private SpriteRenderer _spriteRenderer;
    private bool _consumed;

    public ColorType CurrentColor { get; private set; }

    [SerializeField] private float _destroyTime = 5f;

    private TrailRenderer _trail;
    private static Material _trailMaterial;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        SetupTrail();
    }

    // 탄 뒤로 색 꼬리를 남긴다. (셰이더를 못 찾으면 꼬리 없이 동작)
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

    public void Init(ColorType colorType)
    {
        CurrentColor = colorType;
        _spriteRenderer.color = colorType.ToColor();
        if (_trail != null) _trail.Clear();
        SetTrailColor(colorType.ToColor());
    }

    // 필터 게이트를 통과할 때 호출. 탄 색에 게이트 색을 OR로 합친다.
    public void AddColor(ColorType gateColor)
    {
        CurrentColor |= gateColor;
        if (_spriteRenderer != null) _spriteRenderer.color = CurrentColor.ToColor();
        SetTrailColor(CurrentColor.ToColor());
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
