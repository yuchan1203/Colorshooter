using UnityEngine;

// 적이 쏘는 색 탄. 플레이어에게 맞으면 색과 무관하게 데미지를 준다.
// (9번 스테이지의 탄 상쇄에서 플레이어 탄과 색 규칙으로 상호작용할 예정이라 색을 보관한다.)
public class EnemyBullet : MonoBehaviour
{
    // 탄 상쇄 기믹(9번 스테이지~)이 켜져 있는지. StageManager가 스테이지 시작 때 설정한다.
    public static bool CancelEnabled { get; set; }

    [SerializeField] private int _damage = 1;
    [SerializeField] private float _lifeTime = 10f;

    private SpriteRenderer _spriteRenderer;
    private Vector2 _velocity;
    private bool _consumed;

    public ColorType CurrentColor { get; private set; }
    public HitMode HitMode { get; private set; } = HitMode.Toggle;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Start()
    {
        Destroy(gameObject, _lifeTime);
    }

    public void Init(ColorType color, Vector2 velocity, HitMode hitMode = HitMode.Toggle)
    {
        CurrentColor = color;
        _velocity = velocity;
        HitMode = hitMode;
        if (_spriteRenderer != null) _spriteRenderer.color = color.ToColor();
    }

    // 플레이어 탄이 맞았을 때: 적과 같은 타격 규칙을 적용한다. (안전 구역 중에는 안전 규칙을 따른다)
    // 결과가 None이면 상쇄되어 사라지고, 아니면 색만 바뀐 채 계속 날아간다.
    public void ApplyPlayerBullet(ColorType bulletColor, bool wild = false)
    {
        if (_consumed) return;

        HitMode mode = PlayerEffects.SafeZoneActive ? HitMode.Safe : GameRules.Resolve(HitMode);
        ColorType next = wild ? ColorType.None : CurrentColor.Apply(bulletColor, mode);
        if (next == ColorType.None)
        {
            _consumed = true;
            Juice.BulletCancel(transform.position, CurrentColor);
            Destroy(gameObject);
            return;
        }

        CurrentColor = next;
        if (_spriteRenderer != null) _spriteRenderer.color = next.ToColor();
    }

    private void Update()
    {
        transform.Translate(_velocity * (Time.deltaTime * GameClock.EnemyScale), Space.World);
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
