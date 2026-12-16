using System.Collections.Generic;
using UnityEngine;

// 아이템 종류(GameDesign 6.2). 새 아이템은 반드시 맨 뒤에 추가한다. (스테이지 데이터의 ItemPool·SupplyItems가 숫자로 저장되어 있다)
// 2026-12-16 개편으로 효과 이름 대신 물체 이름을 쓴다. 앞의 값들은 개편 전 아이템을 이어 쓴다(괄호 안이 개편 전 이름).
public enum ItemType
{
    WaterBalloon,   // 물풍선: 한 가지 원색 제거 (프리즘 폭탄)
    Sponge,         // 스펀지: 5초 안전 효과 (안전 구역)
    PotLid,         // 냄비 뚜껑: 방어막 (방어막)
    Bandage,        // 반창고: HP 1 회복 (하트)
    Pierce,         // 없앰(관통탄). 뒤 값들의 숫자를 지키려고 남겨 둔다. 쓰지 않는다
    Hourglass,      // 모래시계: 5초 감속 효과 (감속)
    Eraser,         // 지우개: 다음 1발이 색을 모두 지움 (필살탄)
    Prism,          // 프리즘(영웅): 5초 안전 효과 + 세 갈래 (분광)
    WaterBucket,    // 물 양동이(영웅): 두 가지 원색 제거
    BigSponge,      // 대왕 스펀지(영웅): 10초 안전 효과
    FirstAidKit,    // 구급상자(영웅): 그 판의 최대 체력 +1
    CorrectionTape, // 수정 테이프(영웅): 다음 3발이 지우개와 같음
    PocketWatch     // 회중시계(영웅): 10초 감속 효과
}

// 아이템 등급(GameDesign 6.2). 영웅은 짝인 일반과 같은 쓰임의 더 센 아이템이다.
public enum ItemGrade
{
    Common,
    Heroic
}

public static class ItemTypeExtensions
{
    // 영웅 → 짝인 일반. 승급 굴림은 일반을 고른 뒤 이 짝 중 하나로 바꾼다(냄비 뚜껑은 짝이 없다).
    private static readonly Dictionary<ItemType, ItemType> HeroicPairs = new Dictionary<ItemType, ItemType>
    {
        { ItemType.WaterBucket, ItemType.WaterBalloon },
        { ItemType.BigSponge, ItemType.Sponge },
        { ItemType.Prism, ItemType.Sponge },
        { ItemType.FirstAidKit, ItemType.Bandage },
        { ItemType.CorrectionTape, ItemType.Eraser },
        { ItemType.PocketWatch, ItemType.Hourglass }
    };

    // 아이템 이름. 획득 알림, 안내 카드, 스테이지 시트, 도감에 쓴다(바닥의 아이템 그림에는 글자가 없다).
    public static string ToLabel(this ItemType type)
    {
        return type switch
        {
            ItemType.WaterBalloon => "물풍선",
            ItemType.Sponge => "스펀지",
            ItemType.PotLid => "냄비 뚜껑",
            ItemType.Bandage => "반창고",
            ItemType.Hourglass => "모래시계",
            ItemType.Eraser => "지우개",
            ItemType.Prism => "프리즘",
            ItemType.WaterBucket => "물 양동이",
            ItemType.BigSponge => "대왕 스펀지",
            ItemType.FirstAidKit => "구급상자",
            ItemType.CorrectionTape => "수정 테이프",
            ItemType.PocketWatch => "회중시계",
            _ => "?"
        };
    }

    // 아이템을 먹을 때 연출 색. 적(R/G/B 계열)과 헷갈리지 않도록 원색이 아닌 색을 쓴다. 영웅은 짝인 일반의 색이다.
    public static Color ToColor(this ItemType type)
    {
        return type.Common() switch
        {
            ItemType.WaterBalloon => new Color(1f, 0.55f, 0f),
            ItemType.Sponge => new Color(0.4f, 0.9f, 0.8f),
            ItemType.PotLid => new Color(0.75f, 0.75f, 0.85f),
            ItemType.Bandage => new Color(1f, 0.45f, 0.65f),
            ItemType.Hourglass => new Color(0.45f, 0.72f, 1f),
            ItemType.Eraser => new Color(1f, 0.85f, 0.2f),
            _ => Color.gray
        };
    }

    public static ItemGrade Grade(this ItemType type) => HeroicPairs.ContainsKey(type) ? ItemGrade.Heroic : ItemGrade.Common;

    // 영웅이면 짝인 일반, 일반이면 자기 자신
    public static ItemType Common(this ItemType type) => HeroicPairs.TryGetValue(type, out ItemType common) ? common : type;

    // 일반의 짝 영웅들(목록 순서). 짝이 없으면 빈 목록이다.
    public static List<ItemType> Heroics(this ItemType common)
    {
        List<ItemType> heroics = new List<ItemType>();
        foreach (var pair in HeroicPairs)
        {
            if (pair.Value == common) heroics.Add(pair.Key);
        }
        return heroics;
    }

    // 없앤 값(관통탄)은 이름 표·시트·도감에서 뺀다.
    public static bool IsRetired(this ItemType type) => type == ItemType.Pierce;
}
