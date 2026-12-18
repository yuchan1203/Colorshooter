using System.Collections.Generic;

// 스테이지 표 파일(Docs/Data/Stages)에 쓰는 한국어 이름. 이름의 원본이고, 쓸 수 있는 이름 목록은 Docs/Stages.md에 자동으로 나온다.
// 스테이지 종류·모드는 시트에만 쓰여 여기 두고, 적·색·아이템·소개 요소는 GameNames를 가리킨다.
public static class StageSheetNames
{
    public const string NewGimmick = "새 기믹";
    public const string Normal = "일반";
    public const string Boss = "보스";

    public static readonly Dictionary<string, StageKind> Kinds = new Dictionary<string, StageKind>
    {
        { NewGimmick, StageKind.NewGimmick }, { Normal, StageKind.Normal }, { Boss, StageKind.Boss }
    };

    public static readonly Dictionary<string, BossShot> BossShots = new Dictionary<string, BossShot>
    {
        { "부채꼴", BossShot.Fan }, { "조준탄", BossShot.Aimed }
    };

    public static readonly Dictionary<string, HitMode> Modes = new Dictionary<string, HitMode>
    {
        { "안전", HitMode.Safe }, { "토글", HitMode.Toggle }
    };

    // 적·색·아이템·소개 요소 이름은 런타임과 함께 쓰는 GameNames 한 곳에 있다.
    public static Dictionary<string, ColorType> Colors => GameNames.Colors;
    public static Dictionary<string, ItemType> Items => GameNames.Items;
    public static string[] Elements => GameNames.Elements;

    // 적 종류 → 프리팹과 검증용 성질. 스폰 테이블에 없는 종류(흡수부터)는 프리팹을 웨이브의 PrefabOverride로 넣는다.
    public struct EnemyEntry
    {
        public EnemyKind Kind;
        public string Prefab;      // 02.Prefab 안의 이름
        public bool Override;      // PrefabOverride로 넣는지
        public bool Slow;          // 오래 머물거나 여러 번 맞혀야 하는 적(규칙 3). 엘리트는 표시하지 않아도 느린 적이다
    }

    public static readonly Dictionary<EnemyKind, EnemyEntry> Prefabs = new Dictionary<EnemyKind, EnemyEntry>
    {
        { EnemyKind.Normal, new EnemyEntry { Prefab = "Enemy" } },
        { EnemyKind.ZigZag, new EnemyEntry { Prefab = "Enemy_ZigZag" } },
        { EnemyKind.Elite, new EnemyEntry { Prefab = "Enemy_Elite", Slow = true } },
        { EnemyKind.Shooter, new EnemyEntry { Prefab = "Enemy_Shooter", Slow = true } },
        { EnemyKind.Absorber, new EnemyEntry { Prefab = "Enemy_Absorber", Override = true } },
        { EnemyKind.Glutton, new EnemyEntry { Prefab = "Enemy_Glutton", Override = true } },
        { EnemyKind.Splitter, new EnemyEntry { Prefab = "Enemy_Splitter", Override = true } },
        { EnemyKind.Chameleon, new EnemyEntry { Prefab = "Enemy_Chameleon", Override = true } },
        { EnemyKind.Medic, new EnemyEntry { Prefab = "Enemy_Medic", Override = true, Slow = true } },
        { EnemyKind.Diver, new EnemyEntry { Prefab = "Enemy_Diver", Override = true, Slow = true } },
        { EnemyKind.Twin, new EnemyEntry { Prefab = "Enemy_Twin", Override = true } },
        { EnemyKind.Wheel, new EnemyEntry { Prefab = "Enemy_Wheel", Override = true } },
        { EnemyKind.Heavy, new EnemyEntry { Prefab = "Enemy_Heavy", Override = true, Slow = true } },
        { EnemyKind.Balloon, new EnemyEntry { Prefab = "Enemy_Balloon", Override = true } },
        { EnemyKind.Firework, new EnemyEntry { Prefab = "Enemy_Firework", Override = true } },
        { EnemyKind.Teleport, new EnemyEntry { Prefab = "Enemy_Teleport", Override = true } },
        { EnemyKind.Onion, new EnemyEntry { Prefab = "Enemy_Onion", Override = true } },
        { EnemyKind.Fog, new EnemyEntry { Prefab = "Enemy_Fog", Override = true } },
        { EnemyKind.Mirror, new EnemyEntry { Prefab = "Enemy_Mirror", Override = true } },
        { EnemyKind.Caterpillar, new EnemyEntry { Prefab = "Enemy_Caterpillar", Override = true } },
        { EnemyKind.Mother, new EnemyEntry { Prefab = "Enemy_Mother", Override = true } },
        { EnemyKind.Dye, new EnemyEntry { Prefab = "Enemy_Dye", Override = true } },
        { EnemyKind.Boss, new EnemyEntry { Prefab = "Enemy_Boss", Override = true, Slow = true } },
    };

    // 시트의 적 이름 → 종류·프리팹
    public static readonly Dictionary<string, EnemyEntry> Enemies = BuildEnemies();

    // 소개 요소(GameDesign 5.4 규칙 6) 중 검증이 이름으로 가리키는 것
    public const string Primary = GameNames.Primary;
    public const string Secondary = GameNames.Secondary;
    public const string Toggle = GameNames.Toggle;
    public const string Laser = GameNames.Laser;
    public const string Shooter = GameNames.Shooter;

    // 시트의 적 이름 → 그 적을 쓰려면 먼저 소개해야 하는 요소
    public static readonly Dictionary<string, string> EnemyElement = BuildEnemyElement();

    public static Dictionary<ItemType, string> ItemElement => GameNames.ItemElement;

    public static string ColorName(ColorType color) => color.ToKoreanName();

    public static string ItemName(ItemType item) => item.ToLabel();

    public static string KindName(StageKind kind)
    {
        foreach (var pair in Kinds) if (pair.Value == kind) return pair.Key;
        return kind.ToString();
    }

    private static Dictionary<string, EnemyEntry> BuildEnemies()
    {
        Dictionary<string, EnemyEntry> enemies = new Dictionary<string, EnemyEntry>();
        foreach (var pair in GameNames.Enemies)
        {
            EnemyEntry entry = Prefabs[pair.Value];
            entry.Kind = pair.Value;
            enemies.Add(pair.Key, entry);
        }
        return enemies;
    }

    private static Dictionary<string, string> BuildEnemyElement()
    {
        Dictionary<string, string> elements = new Dictionary<string, string>();
        foreach (var pair in GameNames.Enemies)
        {
            if (GameNames.EnemyElement.TryGetValue(pair.Value, out string element)) elements.Add(pair.Key, element);
        }
        return elements;
    }
}
