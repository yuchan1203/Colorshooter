using UnityEngine;

// 새 아이템은 반드시 맨 뒤에 추가한다. (스테이지 데이터의 ItemPool이 숫자로 저장되어 있다)
public enum ItemType
{
    PrismBomb,  // 마지막으로 쏜 색을 화면의 모든 적에서 제거
    SafeZone,   // 일정 시간 동안 타격 규칙이 안전 모드가 됨
    Shield,     // 피격 1회 무효
    Heart,      // HP 1 회복
    Pierce,     // 일정 시간 동안 탄이 적을 관통
    Slow,       // 일정 시간 동안 적과 적 탄이 느려짐
    Wild,       // 다음 1발은 색과 무관하게 적을 처치 (필살탄)
    Spread      // 일정 시간 동안 3갈래로 발사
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
            ItemType.Pierce => "관통",
            ItemType.Slow => "감속",
            ItemType.Wild => "필살",
            ItemType.Spread => "분광",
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
            ItemType.Pierce => new Color(0.62f, 0.45f, 1f),
            ItemType.Slow => new Color(0.45f, 0.72f, 1f),
            ItemType.Wild => new Color(1f, 0.85f, 0.2f),
            ItemType.Spread => new Color(0.72f, 1f, 0.4f),
            _ => Color.gray
        };
    }
}
