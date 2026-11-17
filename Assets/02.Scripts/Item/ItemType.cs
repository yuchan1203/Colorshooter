using UnityEngine;

public enum ItemType
{
    PrismBomb,  // 마지막으로 쏜 색을 화면의 모든 적에서 제거
    SafeZone,   // 일정 시간 동안 타격 규칙이 안전 모드가 됨
    Shield,     // 피격 1회 무효
    Heart       // HP 1 회복
}

public static class ItemTypeExtensions
{
    public static string ToLabel(this ItemType type)
    {
        return type switch
        {
            ItemType.PrismBomb => "폭탄",
            ItemType.SafeZone => "안전",
            ItemType.Shield => "방어",
            ItemType.Heart => "회복",
            _ => "?"
        };
    }

    // 적(R/G/B 계열)과 헷갈리지 않도록 원색이 아닌 색을 쓴다.
    public static Color ToColor(this ItemType type)
    {
        return type switch
        {
            ItemType.PrismBomb => new Color(1f, 0.55f, 0f),
            ItemType.SafeZone => new Color(0.4f, 0.9f, 0.8f),
            ItemType.Shield => new Color(0.75f, 0.75f, 0.85f),
            ItemType.Heart => new Color(1f, 0.45f, 0.65f),
            _ => Color.gray
        };
    }
}
