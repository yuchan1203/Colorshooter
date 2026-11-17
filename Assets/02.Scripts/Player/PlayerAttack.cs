using UnityEngine;
using UnityEngine.InputSystem;

// 수동 발사: J=빨강, K=초록, L=파랑
public class PlayerAttack : MonoBehaviour
{
    [SerializeField] private Transform _firePoint;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private PlayerColor _playerColor;
    [SerializeField] private float _fireCooldown = 0.15f;
    [SerializeField] private bool _allowHoldFire = false;

    private float _cooldownTimer;

    private void Update()
    {
        if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (WasTriggered(keyboard.jKey)) TryFire(ColorType.Red);
        else if (WasTriggered(keyboard.kKey)) TryFire(ColorType.Green);
        else if (WasTriggered(keyboard.lKey)) TryFire(ColorType.Blue);
    }

    private bool WasTriggered(UnityEngine.InputSystem.Controls.KeyControl key)
    {
        return _allowHoldFire ? key.isPressed : key.wasPressedThisFrame;
    }

    private void TryFire(ColorType color)
    {
        if (_cooldownTimer > 0f) return;

        Vector3 spawnPosition = _firePoint != null ? _firePoint.position : transform.position;
        GameObject bulletObj = Instantiate(_bulletPrefab, spawnPosition, Quaternion.identity);
        if (bulletObj.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Init(color);
        }

        if (_playerColor != null) _playerColor.SetColor(color);
        _cooldownTimer = _fireCooldown;
    }
}
