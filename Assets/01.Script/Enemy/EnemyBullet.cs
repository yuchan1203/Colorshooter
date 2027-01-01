using System.Collections.Generic;
using UnityEngine;

// 플레이어에게는 색과 무관하게 피해를 준다. 색은 탄 상쇄 규칙에 쓰인다.
public class EnemyBullet : MonoBehaviour
{
    private static readonly List<EnemyBullet> _all = new List<EnemyBullet>();

    // 살아 있는 적 탄. HUD가 탄이 카드 뒤에 있는지 볼 때 쓴다.
    public static IReadOnlyList<EnemyBullet> All => _all;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _all.Clear();

    // 플레이어 탄에 상쇄되어 사라졌을 때
    public static event System.Action<EnemyBullet> Cancelled;

    // 클리어하면 남은 적 탄은 작은 반짝임으로 터지며 사라진다.
    public static void FizzleAll()
    {
        for (int i = _all.Count - 1; i >= 0; i--)
        {
            EnemyBullet bullet = _all[i];
            if (bullet == null || bullet._consumed) continue;
            bullet._consumed = true;
            Juice.BulletFizzle(bullet.transform.position, bullet.CurrentColor);
            Destroy(bullet.gameObject);
        }
    }

    public static void Fire(GameObject prefab, ColorType color, Vector2 velocity, Vector2 origin, HitMode hitMode)
    {
        if (prefab == null) return;

        GameObject bulletObj = Instantiate(prefab, origin, Quaternion.identity);
        if (bulletObj.TryGetComponent<EnemyBullet>(out var bullet)) bullet.Init(color, velocity, hitMode);
    }

    [SerializeField] private int _damage = 1;
    [SerializeField] private float _lifeTime = 10f;

    private SpriteRenderer _spriteRenderer;
    private Vector2 _velocity;
    private bool _consumed;

    public ColorType CurrentColor { get; private set; }
    public HitMode HitMode { get; private set; } = HitMode.Toggle;

    public Bounds VisualBounds => _spriteRenderer != null ? _spriteRenderer.bounds : new Bounds(transform.position, Vector3.one * 0.3f);

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void OnEnable() => _all.Add(this);

    private void OnDisable() => _all.Remove(this);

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

    // 플레이어 탄에 맞으면 적과 같은 타격 규칙을 적용한다. None이면 상쇄되어 사라진다.
    public void ApplyPlayerBullet(ColorType bulletColor, bool wild = false)
    {
        if (_consumed) return;

        ColorType next = wild ? ColorType.None : CurrentColor.Apply(bulletColor, GameRules.Effective(HitMode));
        if (next == ColorType.None)
        {
            _consumed = true;
            Juice.BulletCancel(transform.position, CurrentColor);
            Cancelled?.Invoke(this);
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
