using UnityEngine;
using UnityEngine.InputSystem;

// J=빨강, K=초록, L=파랑. 꾹 누르면 연사, 여러 키를 함께 누르면 혼합탄
// (J+K=노랑, J+L=자홍, K+L=청록, J+K+L=흰색)
public class PlayerAttack : MonoBehaviour
{
    [SerializeField] private Transform _firePoint;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private PlayerColor _playerColor;
    [SerializeField] private float _fireCooldown = 0.15f;
    [SerializeField] private bool _allowHoldFire = true;

    // 손가락으로 "동시에" 눌러도 몇 ms씩 어긋나므로, 이 시간 동안 다른 키를 기다렸다가 발사한다.
    [SerializeField] private float _combineWindow = 0.04f;

    // 발사 1회(분광의 추가 탄은 세지 않는다). 색으로 혼합탄 여부를 판별한다.
    public static event System.Action<ColorType> Fired;

    private const float RecoilDuration = 0.1f;
    private const float SpreadAngle = 15f;

    private float _cooldownTimer;
    private float _pendingTimer;
    private ColorType _pendingMask;
    private float _recoilTimer;
    private Vector3 _baseScale;

    private void Awake()
    {
        _baseScale = transform.localScale;
    }

    private void Update()
    {
        if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        ColorType held = ReadHeld(keyboard);

        if (_pendingTimer > 0f)
        {
            _pendingMask |= held;
            _pendingTimer -= Time.deltaTime;
            if (_pendingTimer <= 0f) Fire(_pendingMask);
            return;
        }

        if (held == ColorType.None) return;
        if (_cooldownTimer > 0f) return;

        bool newPress = WasAnyPressedThisFrame(keyboard);
        if (newPress && _combineWindow > 0f)
        {
            _pendingMask = held;
            _pendingTimer = _combineWindow;
        }
        else if (newPress || _allowHoldFire)
        {
            Fire(held);
        }
    }

    private static ColorType ReadHeld(Keyboard keyboard)
    {
        ColorType mask = ColorType.None;
        if (keyboard.jKey.isPressed) mask |= ColorType.Red;
        if (keyboard.kKey.isPressed) mask |= ColorType.Green;
        if (keyboard.lKey.isPressed) mask |= ColorType.Blue;
        return mask;
    }

    private static bool WasAnyPressedThisFrame(Keyboard keyboard)
    {
        return keyboard.jKey.wasPressedThisFrame
               || keyboard.kKey.wasPressedThisFrame
               || keyboard.lKey.wasPressedThisFrame;
    }

    private void Fire(ColorType color)
    {
        if (color == ColorType.None) return;

        Vector3 spawnPosition = _firePoint != null ? _firePoint.position : transform.position;
        // 필살탄이 남아 있으면 이번 발(분광이면 가운데 탄)이 필살탄이 된다.
        bool wild = PlayerEffects.ConsumeWild();
        SpawnBullet(spawnPosition, color, 0f, wild);

        if (PlayerEffects.SpreadActive)
        {
            SpawnBullet(spawnPosition, color, SpreadAngle, false);
            SpawnBullet(spawnPosition, color, -SpreadAngle, false);
        }

        if (_playerColor != null) _playerColor.SetColor(color);
        _cooldownTimer = _fireCooldown;

        Juice.Fire(spawnPosition, color);
        _recoilTimer = RecoilDuration;
        Fired?.Invoke(color);
    }

    private void SpawnBullet(Vector3 position, ColorType color, float angle, bool wild)
    {
        GameObject bulletObj = Instantiate(_bulletPrefab, position, Quaternion.Euler(0f, 0f, angle));
        if (bulletObj.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Init(color, wild);
        }
    }

    private void LateUpdate()
    {
        if (_recoilTimer <= 0f) return;

        _recoilTimer -= Time.deltaTime;
        float t = Mathf.Clamp01(_recoilTimer / RecoilDuration);
        transform.localScale = new Vector3(_baseScale.x * (1f - 0.1f * t), _baseScale.y * (1f + 0.14f * t), _baseScale.z);
    }

    private void OnDisable()
    {
        transform.localScale = _baseScale;
        _recoilTimer = 0f;
    }
}
