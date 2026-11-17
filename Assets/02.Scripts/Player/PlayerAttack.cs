using UnityEngine;
using UnityEngine.InputSystem;

// 수동 발사: J=빨강, K=초록, L=파랑
// - 키를 꾹 누르고 있으면 쿨다운 간격으로 계속 발사한다.
// - 여러 키를 동시에 누르면 색이 섞인 혼합탄이 나간다. (J+K=노랑, J+L=자홍, K+L=청록, J+K+L=흰색)
public class PlayerAttack : MonoBehaviour
{
    [SerializeField] private Transform _firePoint;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private PlayerColor _playerColor;
    [SerializeField] private float _fireCooldown = 0.15f;
    [SerializeField] private bool _allowHoldFire = true;

    // 키를 새로 눌렀을 때 이 시간 동안 다른 키가 같이 눌리는지 기다렸다가 발사한다.
    // (사람 손가락은 "동시에" 눌러도 몇 ms씩 어긋나기 때문)
    [SerializeField] private float _combineWindow = 0.04f;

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

        // 조합 대기 중: 대기 시간 동안 눌린 키를 모두 합쳐서 발사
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

    // 현재 눌려 있는 키를 색 마스크로 합친다.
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

        // 분광: 좌우 15도로 두 발 더
        if (PlayerEffects.SpreadActive)
        {
            SpawnBullet(spawnPosition, color, SpreadAngle, false);
            SpawnBullet(spawnPosition, color, -SpreadAngle, false);
        }

        if (_playerColor != null) _playerColor.SetColor(color);
        _cooldownTimer = _fireCooldown;

        Juice.Fire(spawnPosition, color);
        _recoilTimer = RecoilDuration;
    }

    private void SpawnBullet(Vector3 position, ColorType color, float angle, bool wild)
    {
        GameObject bulletObj = Instantiate(_bulletPrefab, position, Quaternion.Euler(0f, 0f, angle));
        if (bulletObj.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Init(color, wild);
        }
    }

    // 발사 반동: 위로 길쭉해졌다가 돌아온다.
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
