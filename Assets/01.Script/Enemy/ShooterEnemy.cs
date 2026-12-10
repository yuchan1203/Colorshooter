using UnityEngine;

// 멈춰서 플레이어를 향해 쏘는 적. 스테이지가 끝나도록 일정 시간 뒤 다시 내려간다.
public class ShooterEnemy : Enemy
{
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private float _hoverY = 3f;
    [SerializeField] private float _enterSpeed = 2f;
    [SerializeField] private float _hoverTime = 7f;
    [SerializeField] private float _fireInterval = 2.5f;
    [SerializeField] private float _bulletSpeed = 4f;
    [SerializeField] private float _firstShotDelay = 1f;
    [SerializeField] private float _visibleTopY = 4.8f;

    // 포신은 아래(0도)에서 좌우로 이만큼까지 돈다. 포구 빛은 쏘기 이만큼 전부터 모인다.
    private const float MaxBarrelAngle = 60f;
    private const float ChargeTime = 0.6f;
    // 포구 자리(포신 회전 중심 기준, 1유닛 기준)와 빛 지름
    private static readonly Vector3 MuzzleOffset = new Vector3(0f, -0.49f, 0f);
    private const float ChargeSize = 0.24f;

    private Transform _target;
    private SpriteRenderer _barrel;
    private SpriteRenderer _charge;
    private float _barrelAngle;
    private float _hoverTimer;
    private float _fireTimer;
    private bool _leaving;

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _target = targetPlayer;
        _fireTimer = _firstShotDelay;

        _barrel = Look != null ? Look.Part("Barrel") : null;
        if (_barrel != null)
        {
            GameObject obj = new GameObject("Charge");
            obj.transform.SetParent(_barrel.transform, false);
            obj.transform.localPosition = MuzzleOffset;
            _charge = obj.AddComponent<SpriteRenderer>();
            _charge.sprite = ProcSprites.Disc;
            _charge.sortingLayerID = _barrel.sortingLayerID;
            _charge.sortingOrder = _barrel.sortingOrder + 1;
            _charge.enabled = false;
        }
    }

    protected override void Move()
    {
        float dt = Dt;

        if (_leaving)
        {
            transform.position += Vector3.down * (_moveSpeed * SpeedMultiplier * dt);
        }
        else if (DescendTo(_hoverY, _enterSpeed, dt))
        {
            _hoverTimer += dt;
            if (_hoverTimer >= _hoverTime) _leaving = true;
        }

        TryFire();
        UpdateBarrel(dt);
    }

    // 포신이 플레이어 쪽으로 돌고(적 시계), 쏘기 직전 포구에 자기 색 빛이 모인다.
    private void UpdateBarrel(float dt)
    {
        if (_barrel == null) return;

        Vector2 aim = DirectionTo(_target, Vector2.down);
        float target = Mathf.Clamp(Vector2.SignedAngle(Vector2.down, aim), -MaxBarrelAngle, MaxBarrelAngle);
        _barrelAngle = Mathf.MoveTowardsAngle(_barrelAngle, target, 180f * dt);
        _barrel.transform.localRotation = Quaternion.Euler(0f, 0f, _barrelAngle);

        bool charging = !_leaving && transform.position.y <= _visibleTopY && _fireTimer < ChargeTime;
        _charge.enabled = charging;
        if (!charging) return;

        float t = 1f - Mathf.Clamp01(_fireTimer / ChargeTime);
        _charge.transform.localScale = Vector3.one * (ChargeSize * Mathf.Lerp(0.2f, 1.15f, t * t));
        Color color = CurrentColor.ToColor();
        color.a = Mathf.Lerp(0.3f, 1f, t);
        _charge.color = color;
    }

    private void TryFire()
    {
        if (transform.position.y > _visibleTopY) return;

        _fireTimer -= Dt;
        if (_fireTimer > 0f) return;

        _fireTimer = _fireInterval;
        FireBullet(_bulletPrefab, CurrentColor, DirectionTo(_target, Vector2.down) * _bulletSpeed);
        Juice.Sfx(SfxId.EnemyShot);
    }
}
