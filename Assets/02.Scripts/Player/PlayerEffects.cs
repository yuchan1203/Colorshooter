using System;
using UnityEngine;

// 아이템으로 얻는 플레이어 효과(안전 구역, 방어막, 폭탄, 회복, 관통, 감속, 필살탄, 분광)를 관리한다.
public class PlayerEffects : MonoBehaviour
{
    [SerializeField] private PlayerColor _playerColor;
    [SerializeField] private float _safeZoneDuration = 10f;
    [SerializeField] private float _pierceDuration = 8f;
    [SerializeField] private float _slowDuration = 5f;
    [SerializeField] private float _slowScale = 0.5f;
    [SerializeField] private float _spreadDuration = 8f;

    private HealthComponent _health;

    // 안전 구역이 켜져 있으면 모든 적에게 안전 모드 규칙이 적용된다. (Enemy.ApplyHit에서 확인)
    public static bool SafeZoneActive { get; private set; }

    // 관통탄: 켜져 있는 동안 플레이어 탄이 적을 맞히고도 사라지지 않는다. (Bullet에서 확인)
    public static bool PierceActive { get; private set; }

    // 분광: 켜져 있는 동안 3갈래로 발사한다. (PlayerAttack에서 확인)
    public static bool SpreadActive { get; private set; }

    // 필살탄: 남은 횟수. 쏘면 1 줄어든다.
    public static int WildCharges { get; private set; }

    public float SafeZoneRemaining { get; private set; }
    public float PierceRemaining { get; private set; }
    public float SlowRemaining { get; private set; }
    public float SpreadRemaining { get; private set; }
    public bool HasShield => _health != null && _health.HasShield;

    // 아이템 획득 시 화면에 보여줄 짧은 메시지
    public event Action<string> Message;

    private void Awake()
    {
        _health = GetComponent<HealthComponent>();
    }

    private void OnDisable()
    {
        SafeZoneActive = false;
        SafeZoneRemaining = 0f;
        PierceActive = false;
        PierceRemaining = 0f;
        SpreadActive = false;
        SpreadRemaining = 0f;
        SlowRemaining = 0f;
        WildCharges = 0;
        GameClock.EnemyScale = 1f;
    }

    // 필살탄을 한 발 쓴다. 남아 있으면 true.
    public static bool ConsumeWild()
    {
        if (WildCharges <= 0) return false;

        WildCharges--;
        return true;
    }

    private void Update()
    {
        float dt = Time.deltaTime;

        if (SafeZoneRemaining > 0f)
        {
            SafeZoneRemaining -= dt;
            if (SafeZoneRemaining <= 0f)
            {
                SafeZoneRemaining = 0f;
                SafeZoneActive = false;
                Juice.Sfx(SfxId.ItemPickup, 0.7f, 0.7f);
                Message?.Invoke("안전 구역 종료");
            }
        }

        if (PierceRemaining > 0f)
        {
            PierceRemaining -= dt;
            if (PierceRemaining <= 0f)
            {
                PierceRemaining = 0f;
                PierceActive = false;
                Message?.Invoke("관통탄 종료");
            }
        }

        if (SpreadRemaining > 0f)
        {
            SpreadRemaining -= dt;
            if (SpreadRemaining <= 0f)
            {
                SpreadRemaining = 0f;
                SpreadActive = false;
                Message?.Invoke("분광 종료");
            }
        }

        if (SlowRemaining > 0f)
        {
            SlowRemaining -= dt;
            if (SlowRemaining <= 0f)
            {
                SlowRemaining = 0f;
                GameClock.EnemyScale = 1f;
                Message?.Invoke("감속 종료");
            }
        }
    }

    public void Apply(ItemType type)
    {
        Juice.ItemPickup(type, transform.position);

        switch (type)
        {
            case ItemType.PrismBomb:
                UsePrismBomb();
                break;
            case ItemType.SafeZone:
                SafeZoneRemaining = _safeZoneDuration;
                SafeZoneActive = true;
                Message?.Invoke($"안전 구역! {_safeZoneDuration:0}초 동안 틀린 색을 쏴도 괜찮아요");
                break;
            case ItemType.Shield:
                if (_health != null) _health.HasShield = true;
                Message?.Invoke("방어막! 다음 피격 1회를 막아요");
                break;
            case ItemType.Heart:
                int healed = _health != null ? _health.Heal(1) : 0;
                Message?.Invoke(healed > 0 ? "체력 회복!" : "체력이 이미 가득 찼어요");
                break;
            case ItemType.Pierce:
                PierceRemaining = _pierceDuration;
                PierceActive = true;
                Message?.Invoke($"관통탄! {_pierceDuration:0}초 동안 탄이 적을 뚫고 지나가요");
                break;
            case ItemType.Slow:
                SlowRemaining = _slowDuration;
                GameClock.EnemyScale = _slowScale;
                Message?.Invoke($"감속! {_slowDuration:0}초 동안 적과 적 탄이 느려져요");
                break;
            case ItemType.Wild:
                WildCharges++;
                Message?.Invoke("필살탄! 다음 1발은 색과 상관없이 적을 처치해요");
                break;
            case ItemType.Spread:
                SpreadRemaining = _spreadDuration;
                SpreadActive = true;
                Message?.Invoke($"분광! {_spreadDuration:0}초 동안 3갈래로 발사해요");
                break;
        }
    }

    // 마지막으로 쏜 색을 화면의 모든 적에서 제거한다.
    private void UsePrismBomb()
    {
        ColorType color = _playerColor != null ? _playerColor.CurrentColor : ColorType.Red;

        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        foreach (Enemy enemy in enemies)
        {
            enemy.ApplyBomb(color);
        }

        Message?.Invoke($"프리즘 폭탄! 모든 적에서 {color.ToKoreanName()} 제거");
    }
}
