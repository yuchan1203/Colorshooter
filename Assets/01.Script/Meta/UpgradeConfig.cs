using System.Collections.Generic;
using UnityEngine;

// 업그레이드 항목 목록(GameDesign 8.10). 03.Data/UpgradeConfig에서 조정하고 GameAssets에 연결한다. 목록 순서가 팝업 순서다.
[CreateAssetMenu(menuName = "ColorShooter/Upgrade Config", fileName = "UpgradeConfig")]
public class UpgradeConfig : ScriptableObject
{
    [SerializeField] private List<UpgradeDefinition> _items = new List<UpgradeDefinition>
    {
        new UpgradeDefinition(UpgradeType.DropChance, "아이템 확률", 10, 300, 100, 0.01f, 0.01f, 5, UpgradeFormat.Percent),
        new UpgradeDefinition(UpgradeType.MaxHealth, "체력", 4, 1500, 1500, 1f, 1f, 0, UpgradeFormat.Count),
        new UpgradeDefinition(UpgradeType.MoveSpeed, "이동 속도", 5, 350, 200, 0f, 0.1f, 0, UpgradeFormat.BonusPercent),
        new UpgradeDefinition(UpgradeType.BulletSpeed, "탄 속도", 5, 350, 200, 0f, 0.2f, 0, UpgradeFormat.BonusPercent),
        new UpgradeDefinition(UpgradeType.AttractRange, "끌림 범위", 5, 350, 200, 1.1f, 0.2f, 5, UpgradeFormat.Distance),
        new UpgradeDefinition(UpgradeType.ItemDuration, "지속 시간", 5, 350, 200, 0f, 0.1f, 5, UpgradeFormat.BonusPercent),
        new UpgradeDefinition(UpgradeType.StartShield, "시작 방어막", 1, 3750, 0, 0f, 1f, 0, UpgradeFormat.OnOff),
        new UpgradeDefinition(UpgradeType.StartSupply, "시작 보급", 1, 3750, 0, 0f, 1f, 5, UpgradeFormat.OnOff),
    };

    private static UpgradeConfig _instance;

    // 도메인 리로드가 꺼져 있어 플레이를 다시 시작할 때 캐시를 지운다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _instance = null;

    public static UpgradeConfig Instance
    {
        get
        {
            if (_instance == null) _instance = GameAssets.Upgrades;
            if (_instance == null) _instance = CreateInstance<UpgradeConfig>();
            return _instance;
        }
    }

    public IReadOnlyList<UpgradeDefinition> Items => _items;

    public UpgradeDefinition Get(UpgradeType type)
    {
        foreach (UpgradeDefinition item in _items)
        {
            if (item.Type == type) return item;
        }
        return null;
    }
}
