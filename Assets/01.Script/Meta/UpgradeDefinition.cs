using System;
using System.Globalization;
using UnityEngine;

// 업그레이드 항목 하나의 정의. 값 = LV.0 값 + 레벨당 값 × 레벨, 다음 레벨 비용 = 첫 비용 + 비용 증가 × 레벨. 저장과 떨어진 계산만 둔다(테스트용).
[Serializable]
public class UpgradeDefinition
{
    public UpgradeType Type;
    public string Name;
    [Min(1)] public int MaxLevel = 1;
    [Tooltip("LV.0에서 LV.1로 올리는 비용")]
    [Min(0)] public int Cost;
    [Tooltip("레벨이 하나 오를 때마다 다음 비용에 더하는 골드")]
    [Min(0)] public int CostStep;
    public float BaseValue;
    public float PerLevel;
    [Tooltip("목록에 보이는 데 필요한 캠페인 클리어 수")]
    [Min(0)] public int RequiredClears;
    public UpgradeFormat Format;

    public UpgradeDefinition(UpgradeType type, string name, int maxLevel, int cost, int costStep, float baseValue, float perLevel, int requiredClears, UpgradeFormat format)
    {
        Type = type;
        Name = name;
        MaxLevel = maxLevel;
        Cost = cost;
        CostStep = costStep;
        BaseValue = baseValue;
        PerLevel = perLevel;
        RequiredClears = requiredClears;
        Format = format;
    }

    public float ValueAt(int level) => BaseValue + PerLevel * Mathf.Clamp(level, 0, MaxLevel);

    // level에서 다음 레벨로 올리는 비용
    public int CostAt(int level) => Cost + CostStep * Mathf.Clamp(level, 0, MaxLevel - 1);

    // LV.0에서 level까지 올리는 데 드는 비용의 합(환불 금액)
    public int TotalCost(int level)
    {
        int n = Mathf.Clamp(level, 0, MaxLevel);
        return Cost * n + CostStep * (n * (n - 1) / 2);
    }

    public bool IsVisible(int clearedCount) => clearedCount >= RequiredClears;

    public bool IsMaxed(int level) => level >= MaxLevel;

    public bool CanBuy(int level, int gold, int clearedCount) => IsVisible(clearedCount) && !IsMaxed(level) && gold >= CostAt(level);

    public string FormatValue(int level)
    {
        float value = ValueAt(level);
        switch (Format)
        {
            case UpgradeFormat.Percent: return Mathf.RoundToInt(value * 100f) + "%";
            case UpgradeFormat.BonusPercent: return "+" + Mathf.RoundToInt(value * 100f) + "%";
            case UpgradeFormat.Count: return Mathf.RoundToInt(value).ToString(CultureInfo.InvariantCulture);
            case UpgradeFormat.Distance: return value.ToString("0.0", CultureInfo.InvariantCulture);
            case UpgradeFormat.OnOff: return value >= 0.5f ? "있음" : "없음";
            default: return value.ToString(CultureInfo.InvariantCulture);
        }
    }
}
