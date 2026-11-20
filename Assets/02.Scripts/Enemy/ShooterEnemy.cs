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
    }

    private void TryFire()
    {
        if (transform.position.y > _visibleTopY) return;

        _fireTimer -= Dt;
        if (_fireTimer > 0f) return;

        _fireTimer = _fireInterval;
        FireBullet(_bulletPrefab, CurrentColor, DirectionTo(_target, Vector2.down) * _bulletSpeed);
    }
}
