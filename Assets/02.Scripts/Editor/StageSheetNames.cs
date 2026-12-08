using System.Collections.Generic;

// Docs/Stages.xlsx에서 쓰는 한국어 이름. 엑셀 '목록' 시트(드롭다운 출처)와 같게 유지한다.
public static class StageSheetNames
{
    public const string NewGimmick = "새 기믹";
    public const string Normal = "일반";
    public const string Boss = "보스";

    public static readonly Dictionary<string, StageKind> Kinds = new Dictionary<string, StageKind>
    {
        { NewGimmick, StageKind.NewGimmick }, { Normal, StageKind.Normal }, { Boss, StageKind.Boss }
    };

    public static readonly Dictionary<string, HitMode> Modes = new Dictionary<string, HitMode>
    {
        { "안전", HitMode.Safe }, { "토글", HitMode.Toggle }
    };

    public static readonly Dictionary<string, ColorType> Colors = new Dictionary<string, ColorType>
    {
        { "빨강", ColorType.Red }, { "초록", ColorType.Green }, { "파랑", ColorType.Blue },
        { "노랑", ColorType.Yellow }, { "자홍", ColorType.Magenta }, { "청록", ColorType.Cyan }, { "흰색", ColorType.White }
    };

    public static readonly Dictionary<string, ItemType> Items = new Dictionary<string, ItemType>
    {
        { "폭탄", ItemType.PrismBomb }, { "안전 구역", ItemType.SafeZone }, { "방어막", ItemType.Shield }, { "하트", ItemType.Heart },
        { "감속", ItemType.Slow }, { "분광", ItemType.Spread }, { "필살탄", ItemType.Wild }
    };

    // 적 이름 → 종류와 프리팹. 스폰 테이블에 없는 종류(흡수부터)는 프리팹을 웨이브의 PrefabOverride로 넣는다.
    public struct EnemyEntry
    {
        public EnemyKind Kind;
        public string Prefab;      // 03.Prefabs 안의 이름
        public bool Override;      // PrefabOverride로 넣는지
        public bool Slow;          // 오래 머물거나 여러 번 맞혀야 하는 적(규칙 3)
    }

    public static readonly Dictionary<string, EnemyEntry> Enemies = new Dictionary<string, EnemyEntry>
    {
        { "일반", new EnemyEntry { Kind = EnemyKind.Normal, Prefab = "Enemy" } },
        { "지그재그", new EnemyEntry { Kind = EnemyKind.ZigZag, Prefab = "Enemy_ZigZag" } },
        { "흰색 엘리트", new EnemyEntry { Kind = EnemyKind.Elite, Prefab = "Enemy_Elite", Slow = true } },
        { "사격", new EnemyEntry { Kind = EnemyKind.Shooter, Prefab = "Enemy_Shooter", Slow = true } },
        { "흡수", new EnemyEntry { Kind = EnemyKind.Absorber, Prefab = "Enemy_Absorber", Override = true } },
        { "분열", new EnemyEntry { Kind = EnemyKind.Splitter, Prefab = "Enemy_Splitter", Override = true } },
        { "카멜레온", new EnemyEntry { Kind = EnemyKind.Chameleon, Prefab = "Enemy_Chameleon", Override = true } },
        { "힐러", new EnemyEntry { Kind = EnemyKind.Medic, Prefab = "Enemy_Medic", Override = true, Slow = true } },
        { "돌진", new EnemyEntry { Kind = EnemyKind.Diver, Prefab = "Enemy_Diver", Override = true, Slow = true } },
        { "쌍둥이", new EnemyEntry { Kind = EnemyKind.Twin, Prefab = "Enemy_Twin", Override = true } },
        { "보스", new EnemyEntry { Kind = EnemyKind.Boss, Prefab = "Enemy_Boss", Override = true, Slow = true } },
        { "중간 보스", new EnemyEntry { Kind = EnemyKind.Boss, Prefab = "Enemy_MiniBoss", Override = true, Slow = true } },
    };

    // 소개 요소(GameDesign 5.4 규칙 6): 이름 → 이 요소를 소개해야 쓸 수 있는 것. 비어 있으면 아무것도 막지 않는다(연사, 혼합탄).
    public const string Primary = "원색";
    public const string Secondary = "2차색";
    public const string Toggle = "토글";
    public const string Laser = "레이저";
    public const string Shooter = "사격 적";

    public static readonly string[] Elements =
    {
        Primary, "연사", Secondary, "혼합탄", Toggle, "안전 구역", "흰색 엘리트", "지그재그", Shooter, "방어막·하트",
        "흡수형", "폭탄", "분열형", "감속·분광", "카멜레온", "필살탄", "돌진형", Laser, "쌍둥이", "힐러"
    };

    // 적 이름 → 그 적을 쓰려면 먼저 소개해야 하는 요소
    public static readonly Dictionary<string, string> EnemyElement = new Dictionary<string, string>
    {
        { "일반", Primary }, { "지그재그", "지그재그" }, { "흰색 엘리트", "흰색 엘리트" }, { "사격", Shooter },
        { "흡수", "흡수형" }, { "분열", "분열형" }, { "카멜레온", "카멜레온" }, { "힐러", "힐러" },
        { "돌진", "돌진형" }, { "쌍둥이", "쌍둥이" }
    };

    public static readonly Dictionary<ItemType, string> ItemElement = new Dictionary<ItemType, string>
    {
        { ItemType.SafeZone, "안전 구역" }, { ItemType.Shield, "방어막·하트" }, { ItemType.Heart, "방어막·하트" },
        { ItemType.PrismBomb, "폭탄" }, { ItemType.Slow, "감속·분광" }, { ItemType.Spread, "감속·분광" }, { ItemType.Wild, "필살탄" }
    };

    public static string ColorName(ColorType color)
    {
        foreach (var pair in Colors) if (pair.Value == color) return pair.Key;
        return color.ToString();
    }

    public static string ItemName(ItemType item)
    {
        foreach (var pair in Items) if (pair.Value == item) return pair.Key;
        return item.ToString();
    }

    public static string KindName(StageKind kind)
    {
        foreach (var pair in Kinds) if (pair.Value == kind) return pair.Key;
        return kind.ToString();
    }
}
