using System;
using UnityEngine;

// 아이템으로 얻는 플레이어 효과(안전 구역, 방어막, 폭탄, 회복)를 관리한다.
public class PlayerEffects : MonoBehaviour
{
    [SerializeField] private PlayerColor _playerColor;
    [SerializeField] private float _safeZoneDuration = 10f;

    private HealthComponent _health;

    // 안전 구역이 켜져 있으면 모든 적에게 안전 모드 규칙이 적용된다. (Enemy.ApplyHit에서 확인)
    public static bool SafeZoneActive { get; private set; }

    public float SafeZoneRemaining { get; private set; }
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
    }

    private void Update()
    {
        if (SafeZoneRemaining <= 0f) return;

        SafeZoneRemaining -= Time.deltaTime;
        if (SafeZoneRemaining <= 0f)
        {
            SafeZoneRemaining = 0f;
            SafeZoneActive = false;
            Juice.Sfx(SfxId.ItemPickup, 0.7f, 0.7f);
            Message?.Invoke("안전 구역 종료");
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
