using UnityEngine;

public class Bullet : MonoBehaviour
{
    // 지우개(필살탄)는 어느 색 탄과도 헷갈리지 않게 한 발에 무지개 색을 모두 담는다(GameDesign 7.2).
    private static readonly Color[] RainbowColors =
    {
        new Color(1f, 0.3f, 0.37f), new Color(1f, 0.62f, 0.11f), new Color(1f, 0.91f, 0.23f),
        new Color(0.24f, 0.86f, 0.42f), new Color(0.18f, 0.66f, 1f), new Color(0.71f, 0.36f, 1f)
    };

    private SpriteRenderer _spriteRenderer;
    private bool _consumed;

    public ColorType CurrentColor { get; private set; }
    public bool IsWild { get; private set; }

    [SerializeField] private float _destroyTime = 5f;
    [SerializeField] private Sprite _wildSprite;

    private TrailRenderer _trail;
    private static Material _trailMaterial;

    // 화면 위끝을 넘은 탄은 맞히지 않고(GameDesign 3.3), 꼬리(0.16초 × 최고 22.5유닛/초)가 화면을 벗어날 만큼 더 간 뒤 지운다.
    private const float RemoveAboveTop = 4f;
    private Collider2D _collider;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        _collider = GetComponent<Collider2D>();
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
        _trail.startWidth = 0.07f;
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

    private void SetRainbowTrail()
    {
        if (_trail == null) return;
        var colors = new GradientColorKey[RainbowColors.Length];
        for (int i = 0; i < colors.Length; i++)
            colors[i] = new GradientColorKey(RainbowColors[i], i / (colors.Length - 1f));
        var gradient = new Gradient();
        gradient.SetKeys(colors, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        _trail.colorGradient = gradient;
    }

    private void Start()
    {
        Destroy(gameObject, _destroyTime);
    }

    private void Update()
    {
        float y = transform.position.y;
        if (y <= PlayfieldCamera.FieldTop) return;
        if (!_consumed)
        {
            _consumed = true;
            if (_collider != null) _collider.enabled = false;
        }
        if (y > PlayfieldCamera.FieldTop + RemoveAboveTop) Destroy(gameObject);
    }

    private static bool AboveScreen(Vector3 position) => position.y > PlayfieldCamera.FieldTop;

    public void Init(ColorType colorType, bool wild = false)
    {
        CurrentColor = colorType;
        IsWild = wild;

        if (_trail != null) _trail.Clear();
        if (wild)
        {
            if (_wildSprite != null) _spriteRenderer.sprite = _wildSprite;
            _spriteRenderer.color = Color.white;
            transform.localScale *= 1.5f;
            SetRainbowTrail();
            return;
        }

        Color display = colorType.ToColor();
        _spriteRenderer.color = display;
        SetTrailColor(display);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_consumed) return;
        // 물리 단계가 Update보다 먼저 돌 수 있어 여기서도 화면 밖 충돌을 막는다.
        if (AboveScreen(transform.position)) return;

        // 탄 상쇄: 적 탄에도 같은 타격 규칙을 적용한다(언제나 켜져 있다).
        if (other.TryGetComponent<EnemyBullet>(out var enemyBullet))
        {
            _consumed = true;
            enemyBullet.ApplyPlayerBullet(CurrentColor, IsWild);
            Destroy(gameObject);
            return;
        }

        // 꿀방울 방패(언덕의 수문장)는 탄을 막는다.
        if (other.TryGetComponent<HoneyDrop>(out var drop))
        {
            _consumed = true;
            drop.Hit(CurrentColor, IsWild);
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
