using System.Collections.Generic;

// 적·색·아이템·소개 요소의 한국어 이름 한 벌. Docs/Stages.xlsx '목록' 시트(드롭다운 출처)와 같게 유지한다(GameNamesTests가 비교한다).
// 스테이지 시트 임포터(StageSheetNames), 안내 카드 공식(IntroCardView), 첫 만남 표시(FirstEncounter)가 함께 쓴다.
// 색 이름은 ColorType.ToKoreanName, 아이템 이름은 ItemType.ToLabel이 원본이다. 새 적은 Enemies와 EnemyElement에 한 줄씩 더한다.
public static class GameNames
{
    // 소개 요소(GameDesign 5.4 규칙 6) 중 코드가 이름으로 가리키는 것
    public const string Primary = "원색";
    public const string Secondary = "2차색";
    public const string Toggle = "토글";
    public const string Laser = "레이저";
    public const string Shooter = "사격 적";

    public static readonly Dictionary<string, EnemyKind> Enemies = new Dictionary<string, EnemyKind>
    {
        { "일반", EnemyKind.Normal }, { "지그재그", EnemyKind.ZigZag }, { "흰색 엘리트", EnemyKind.Elite }, { "사격", EnemyKind.Shooter },
        { "흡수", EnemyKind.Absorber }, { "분열", EnemyKind.Splitter }, { "카멜레온", EnemyKind.Chameleon }, { "힐러", EnemyKind.Medic },
        { "돌진", EnemyKind.Diver }, { "쌍둥이", EnemyKind.Twin }, { "보스", EnemyKind.Boss }
    };

    // 폐기해 더 나오지 않는 적 종류. enum 값은 지우지 않고(데이터에 숫자로 저장된다) 여기 더하며, 이름 표와 목록 시트에서는 뺀다.
    // 종류별 처치 목표(A11)의 대상에서 빠진다.
    public static readonly HashSet<EnemyKind> RetiredEnemies = new HashSet<EnemyKind>();

    public static readonly string[] Elements =
    {
        Primary, "연사", Secondary, "혼합탄", Toggle, "스펀지", "흰색 엘리트", "지그재그", Shooter, "냄비 뚜껑·반창고",
        "흡수형", "물풍선", "분열형", "모래시계", "카멜레온", "지우개", "돌진형", Laser, "쌍둥이", "힐러"
    };

    // 적 종류 → 그 적을 쓰려면 먼저 소개해야 하는 요소. 보스는 소개 요소 없이 보스 스테이지에만 나온다.
    public static readonly Dictionary<EnemyKind, string> EnemyElement = new Dictionary<EnemyKind, string>
    {
        { EnemyKind.Normal, Primary }, { EnemyKind.ZigZag, "지그재그" }, { EnemyKind.Elite, "흰색 엘리트" }, { EnemyKind.Shooter, Shooter },
        { EnemyKind.Absorber, "흡수형" }, { EnemyKind.Splitter, "분열형" }, { EnemyKind.Chameleon, "카멜레온" }, { EnemyKind.Medic, "힐러" },
        { EnemyKind.Diver, "돌진형" }, { EnemyKind.Twin, "쌍둥이" }
    };

    // 아이템 → 그 아이템을 쓰려면 먼저 소개해야 하는 요소. 영웅은 짝인 일반의 요소를 따른다(GameDesign 6.2 등급).
    public static readonly Dictionary<ItemType, string> ItemElement = BuildItemElements();

    // 색 이름 → 색(무색 제외)
    public static readonly Dictionary<string, ColorType> Colors = BuildColors();

    // 아이템 이름 → 종류(없앤 값 제외)
    public static readonly Dictionary<string, ItemType> Items = BuildItems();

    public static string EnemyName(EnemyKind kind)
    {
        foreach (var pair in Enemies) if (pair.Value == kind) return pair.Key;
        return kind.ToString();
    }

    // 소개 요소가 적 하나를 소개하면 그 종류. 원색은 일반 적이지만 적을 소개하는 요소가 아니라 false다.
    public static bool TryElementEnemy(string element, out EnemyKind kind)
    {
        foreach (var pair in EnemyElement)
        {
            if (pair.Value != element || pair.Value == Primary) continue;
            kind = pair.Key;
            return true;
        }
        kind = default;
        return false;
    }

    private static Dictionary<string, ColorType> BuildColors()
    {
        Dictionary<string, ColorType> colors = new Dictionary<string, ColorType>();
        ColorType[] all = { ColorType.Red, ColorType.Green, ColorType.Blue, ColorType.Yellow, ColorType.Magenta, ColorType.Cyan, ColorType.White };
        foreach (ColorType color in all) colors.Add(color.ToKoreanName(), color);
        return colors;
    }

    private static Dictionary<string, ItemType> BuildItems()
    {
        Dictionary<string, ItemType> items = new Dictionary<string, ItemType>();
        foreach (ItemType type in System.Enum.GetValues(typeof(ItemType)))
        {
            if (type.IsRetired()) continue;
            items.Add(type.ToLabel(), type);
        }
        return items;
    }

    private static Dictionary<ItemType, string> BuildItemElements()
    {
        Dictionary<ItemType, string> commons = new Dictionary<ItemType, string>
        {
            { ItemType.Sponge, "스펀지" }, { ItemType.PotLid, "냄비 뚜껑·반창고" }, { ItemType.Bandage, "냄비 뚜껑·반창고" },
            { ItemType.WaterBalloon, "물풍선" }, { ItemType.Hourglass, "모래시계" }, { ItemType.Eraser, "지우개" }
        };

        Dictionary<ItemType, string> elements = new Dictionary<ItemType, string>();
        foreach (ItemType type in System.Enum.GetValues(typeof(ItemType)))
        {
            if (commons.TryGetValue(type.Common(), out string element)) elements.Add(type, element);
        }
        return elements;
    }
}
