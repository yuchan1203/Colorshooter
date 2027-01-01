using UnityEngine;

// J=빨강, K=초록, L=파랑(화면의 R/G/B 버튼도 같다, FireInput). 한 번 누르면 한 발이고 꾹 눌러도 연사되지 않는다.
// 여러 키를 함께 누르면 나중에 누른 색 하나를 쏜다(GameDesign 4장). 혼합탄을 켜면(GameRules.MixedShots)
// 섞은 색을 쏜다(J+K=노랑, J+L=자홍, K+L=청록, J+K+L=흰색). 색연필·무지개 붓 효과 중에는 허용된 합성탄만 섞는다(FireInput.Shot).
public class PlayerAttack : MonoBehaviour
{
    [SerializeField] private Transform _firePoint;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private PlayerColor _playerColor;
    [Tooltip("아무리 빨리 눌러도 이보다 짧은 간격으로는 쏘지 않는다(초)")]
    [SerializeField] private float _fireCooldown = 0.15f;

    // 혼합탄일 때만: 손가락으로 "동시에" 눌러도 몇 ms씩 어긋나므로, 이 시간 동안 다른 키를 기다렸다가 발사한다.
    [SerializeField] private float _combineWindow = 0.04f;

    // 발사 1회(세 갈래의 추가 탄은 세지 않는다). 색으로 혼합탄 여부를 판별한다.
    public static event System.Action<ColorType> Fired;

    private const float SpreadAngle = 15f;

    private float _cooldownTimer;
    private float _pendingTimer;
    private ColorType _pendingMask;
    private readonly PressMemory _memory = new PressMemory();
    private float _bulletSpeedMultiplier = 1f;

    // 탄 속도 업그레이드(GameDesign 8.10). 1이면 기본 속도.
    public void SetBulletSpeedMultiplier(float multiplier) => _bulletSpeedMultiplier = Mathf.Max(0f, multiplier);

    // 꺼져 있는 동안(인트로·끝 전환) 누른 것은 버린다.
    private void OnEnable() => DiscardInput();

    private void Update()
    {
        // 일시정지 중에 누른 것도 버린다.
        if (Time.timeScale <= 0f)
        {
            DiscardInput();
            return;
        }

        if (_cooldownTimer > 0f) _cooldownTimer -= Time.deltaTime;
        _memory.Tick(Time.deltaTime);

        ColorType pressed = FireInput.TakePress();

        if (_pendingTimer > 0f)
        {
            _pendingMask |= pressed | FireInput.Shot;
            _pendingTimer -= Time.deltaTime;
            if (_pendingTimer <= 0f) Fire(FireInput.Resolve(_pendingMask));
            return;
        }

        _memory.Press(pressed);
        if (_cooldownTimer > 0f) return;

        ColorType shot = _memory.Take();
        if (shot == ColorType.None) return;
        if ((GameRules.MixedShots || PlayerEffects.MixActive) && _combineWindow > 0f)
        {
            _pendingMask = shot;
            _pendingTimer = _combineWindow;
        }
        else
        {
            Fire(shot);
        }
    }

    private void DiscardInput()
    {
        _memory.Clear();
        _pendingTimer = 0f;
        FireInput.DiscardPresses();
    }

    private void Fire(ColorType color)
    {
        if (color == ColorType.None) return;

        Vector3 spawnPosition = _firePoint != null ? _firePoint.position : transform.position;
        // 지우개 효과가 남아 있으면 이번 발(세 갈래면 가운데 탄)이 지우개 탄이 된다.
        bool wild = PlayerEffects.ConsumeWild();
        SpawnBullet(spawnPosition, color, 0f, wild);

        if (PlayerEffects.SpreadActive)
        {
            SpawnBullet(spawnPosition, color, SpreadAngle, false);
            SpawnBullet(spawnPosition, color, -SpreadAngle, false);
        }

        if (_playerColor != null) _playerColor.SetColor(color);
        _cooldownTimer = _fireCooldown;
        PlayerEffects.NotifyAttack(color);

        Juice.Fire(spawnPosition, color);
        Fired?.Invoke(color);
    }

    private void SpawnBullet(Vector3 position, ColorType color, float angle, bool wild)
    {
        GameObject bulletObj = Instantiate(_bulletPrefab, position, Quaternion.Euler(0f, 0f, angle));
        if (bulletObj.TryGetComponent<Bullet>(out var bullet))
        {
            bullet.Init(color, wild);
        }
        if (bulletObj.TryGetComponent<BulletMove>(out var move))
        {
            move.SetSpeedMultiplier(_bulletSpeedMultiplier * PlayerEffects.BulletSpeedMultiplier);
        }
    }
}
