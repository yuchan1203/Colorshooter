using System.Collections.Generic;

// 적·색·아이템·소개 요소의 한국어 이름 한 벌. 스테이지 표 파일에 쓰는 이름의 원본이다(쓸 수 있는 이름은 Docs/Stages.md에 자동으로 나온다).
// 스테이지 시트 임포터(StageSheetNames), 안내 카드 공식(IntroCardView), 첫 만남 표시(FirstEncounter)가 함께 쓴다.
// 색 이름은 ColorType.ToKoreanName, 아이템 이름·소개 요소는 ItemConfig(03.Data/ItemConfig)가 원본이다. 새 적은 Enemies와 EnemyElement에 한 줄씩 더한다.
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
        { "일반", EnemyKind.Normal }, { "지그재그", EnemyKind.ZigZag }, { "갑옷", EnemyKind.Elite }, { "사격", EnemyKind.Shooter },
        { "흡수", EnemyKind.Absorber }, { "분열", EnemyKind.Splitter }, { "카멜레온", EnemyKind.Chameleon }, { "힐러", EnemyKind.Medic },
        { "돌진", EnemyKind.Diver }, { "쌍둥이", EnemyKind.Twin }, { "보스", EnemyKind.Boss }, { "먹보", EnemyKind.Glutton },
        { "바퀴", EnemyKind.Wheel }, { "헤비", EnemyKind.Heavy }, { "풍선", EnemyKind.Balloon }, { "폭죽", EnemyKind.Firework }, { "순간이동", EnemyKind.Teleport }, { "양파", EnemyKind.Onion }, { "안개", EnemyKind.Fog }, { "거울", EnemyKind.Mirror }, { "애벌레", EnemyKind.Caterpillar }, { "어미", EnemyKind.Mother }, { "물들이기", EnemyKind.Dye }
    };

    // 보스 10종(GameDesign 6.1.1). 스테이지 시트 보스 시트의 '보스 종류' 칸.
    public static readonly Dictionary<string, BossType> Bosses = new Dictionary<string, BossType>
    {
        { "대왕 슬라임", BossType.BigSlime }, { "해변의 수문장", BossType.Beach }, { "대왕 사격 슬라임", BossType.BigShooter },
        { "초원의 수문장", BossType.Meadow }, { "대왕 양파 슬라임", BossType.BigOnion }, { "언덕의 수문장", BossType.Hill },
        { "대왕 순간이동 슬라임", BossType.BigTeleport }, { "밤하늘의 수문장", BossType.Night },
        { "대왕 애벌레 슬라임", BossType.BigCaterpillar }, { "무지개의 주인", BossType.Rainbow }
    };

    // 폐기해 더 나오지 않는 적 종류. enum 값은 지우지 않고(데이터에 숫자로 저장된다) 여기 더하며, 이름 표와 쓸 수 있는 이름 목록에서는 뺀다.
    // 종류별 처치 목표(A11)의 대상에서 빠진다.
    public static readonly HashSet<EnemyKind> RetiredEnemies = new HashSet<EnemyKind>();

    public static readonly string[] Elements =
    {
        Primary, "연사", Secondary, "혼합탄", Toggle, "스펀지", "갑옷", "지그재그", Shooter, "냄비 뚜껑·반창고",
        "흡수형", "물풍선", "분열형", "모래시계", "카멜레온", "지우개", "돌진형", Laser, "쌍둥이", "힐러", "먹보",
        "헤비", "바퀴", "풍선", "폭죽", "순간이동", "양파", "안개", "거울", "애벌레", "어미", "물들이기",
        "자석", "스프링", "운동화", "색연필"
    };

    // 적 종류 → 그 적을 쓰려면 먼저 소개해야 하는 요소. 보스는 소개 요소 없이 보스 스테이지에만 나온다.
    public static readonly Dictionary<EnemyKind, string> EnemyElement = new Dictionary<EnemyKind, string>
    {
        { EnemyKind.Normal, Primary }, { EnemyKind.ZigZag, "지그재그" }, { EnemyKind.Elite, "갑옷" }, { EnemyKind.Shooter, Shooter },
        { EnemyKind.Absorber, "흡수형" }, { EnemyKind.Splitter, "분열형" }, { EnemyKind.Chameleon, "카멜레온" }, { EnemyKind.Medic, "힐러" },
        { EnemyKind.Diver, "돌진형" }, { EnemyKind.Twin, "쌍둥이" }, { EnemyKind.Glutton, "먹보" },
        { EnemyKind.Wheel, "바퀴" }, { EnemyKind.Heavy, "헤비" }, { EnemyKind.Balloon, "풍선" }, { EnemyKind.Firework, "폭죽" }, { EnemyKind.Teleport, "순간이동" }, { EnemyKind.Onion, "양파" }, { EnemyKind.Fog, "안개" }, { EnemyKind.Mirror, "거울" }, { EnemyKind.Caterpillar, "애벌레" }, { EnemyKind.Mother, "어미" }, { EnemyKind.Dye, "물들이기" }
    };

    // 아이템 → 그 아이템을 쓰려면 먼저 소개해야 하는 요소. 기본 등급이 아닌 아이템은 짝의 요소를 따른다(GameDesign 6.2 등급).
    // 아이템 이름과 함께 ItemConfig에서 읽으므로, 플레이 중에 설정을 고쳐도 다음에 부를 때 반영된다.
    public static Dictionary<ItemType, string> ItemElement => BuildItemElements();

    // 색 이름 → 색(무색 제외)
    public static readonly Dictionary<string, ColorType> Colors = BuildColors();

    // 아이템 이름 → 종류(없앤 값 제외)
    public static Dictionary<string, ItemType> Items => BuildItems();

    // 등급 이름(GameDesign 6.1). 첫 만남 띠와 도감 분류 태그가 쓴다.
    public static string GradeName(EnemyGrade grade)
    {
        switch (grade)
        {
            case EnemyGrade.Elite: return "엘리트";
            case EnemyGrade.Boss: return "보스";
            default: return "일반";
        }
    }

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
        // 이름이 겹치는 줄은 ItemConfig.Errors가 알리므로 여기서는 먼저 나온 줄을 쓴다.
        Dictionary<string, ItemType> items = new Dictionary<string, ItemType>();
        foreach (ItemDefinition item in ItemConfig.Instance.Items)
        {
            if (item != null && !string.IsNullOrEmpty(item.Name) && !items.ContainsKey(item.Name)) items.Add(item.Name, item.Type);
        }
        return items;
    }

    private static Dictionary<ItemType, string> BuildItemElements()
    {
        ItemConfig config = ItemConfig.Instance;
        Dictionary<ItemType, string> elements = new Dictionary<ItemType, string>();
        foreach (ItemDefinition item in config.Items)
        {
            if (item == null || elements.ContainsKey(item.Type)) continue;
            string element = config.Find(item.Base)?.Element;
            if (!string.IsNullOrEmpty(element)) elements.Add(item.Type, element);
        }
        return elements;
    }
}
