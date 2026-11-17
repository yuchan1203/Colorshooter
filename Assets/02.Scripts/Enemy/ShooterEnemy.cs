using UnityEngine;

// 화면 위쪽에서 멈춰 서서 플레이어를 향해 색 탄을 쏘는 적.
// 일정 시간 머문 뒤에는 다시 아래로 내려간다. (계속 머무르면 스테이지가 끝나지 않으므로)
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

    private Transform _target;
    private float _hoverTimer;
    private float _fireTimer;
    private bool _leaving;

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _target = targetPlayer;
        _fireTimer = _firstShotDelay;
    }

    protected override void Move()
    {
        float multiplier = SpeedMultiplier;
        Vector3 position = transform.position;

        if (!_leaving && position.y > _hoverY)
        {
            position.y -= _enterSpeed * multiplier * Time.deltaTime;
        }
        else if (!_leaving)
        {
            _hoverTimer += Time.deltaTime;
            if (_hoverTimer >= _hoverTime) _leaving = true;
        }
        else
        {
            position.y -= _moveSpeed * multiplier * Time.deltaTime;
        }

        transform.position = position;
        TryFire();
    }

    private void TryFire()
    {
        // 화면에 들어온 뒤에만 쏜다.
        if (transform.position.y > _visibleTopY) return;

        _fireTimer -= Time.deltaTime;
        if (_fireTimer > 0f) return;

        _fireTimer = _fireInterval;
        Fire();
    }

    private void Fire()
    {
        if (_bulletPrefab == null) return;

        Vector2 direction = Vector2.down;
        if (_target != null)
        {
            Vector2 toTarget = (Vector2)_target.position - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > 0.01f) direction = toTarget.normalized;
        }

        GameObject bulletObj = Instantiate(_bulletPrefab, transform.position, Quaternion.identity);
        if (bulletObj.TryGetComponent<EnemyBullet>(out var bullet))
        {
            bullet.Init(CurrentColor, direction * _bulletSpeed, HitMode);
        }
    }
}
