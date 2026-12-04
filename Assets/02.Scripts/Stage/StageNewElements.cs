using System.Collections.Generic;
using UnityEngine;

// 스테이지 인트로의 새 요소(GameDesign 7): 앞 스테이지들에 한 번도 없던 적 종류·장치·아이템을 스테이지 데이터에서 골라낸다.
// 스테이지 데이터와 빌더를 고치지 않아도 되도록 데이터에서 알 수 있는 것만 본다(편대·연사처럼 데이터로 모르는 것은 넣지 않는다).
public static class StageNewElements
{
    public enum Category
    {
        Enemy,
        Mechanic,
        Item
    }

    public enum Mechanic
    {
        Toggle,
        Gate,
        Cancel,
        RuleFlip,
        Laser
    }

    public struct Element
    {
        public Category Category;
        public EnemyKind Enemy;
        public ColorType EnemyColor;
        public Mechanic Mechanic;
        public ItemType Item;
        public string Name;
    }

    private sealed class Contents
    {
        public readonly List<Element> Enemies = new List<Element>();
        public readonly List<Mechanic> Mechanics = new List<Mechanic>();
        public readonly List<ItemType> Items = new List<ItemType>();
    }

    // 보여 줄 순서는 적 → 장치 → 아이템이고, 많으면 앞에서 max개만 쓴다.
    public static List<Element> Find(CampaignConfig campaign, int stageIndex, int max = 2)
    {
        List<Element> result = new List<Element>();
        if (campaign == null) return result;

        StageConfig stage = campaign.GetStage(stageIndex);
        if (stage == null) return result;

        HashSet<string> seenEnemies = new HashSet<string>();
        HashSet<Mechanic> seenMechanics = new HashSet<Mechanic>();
        HashSet<ItemType> seenItems = new HashSet<ItemType>();
        for (int i = 0; i < stageIndex; i++)
        {
            Contents before = Read(campaign.GetStage(i));
            if (before == null) continue;
            foreach (Element enemy in before.Enemies) seenEnemies.Add(enemy.Name);
            seenMechanics.UnionWith(before.Mechanics);
            seenItems.UnionWith(before.Items);
        }

        Contents now = Read(stage);
        foreach (Element enemy in now.Enemies)
        {
            if (!seenEnemies.Contains(enemy.Name)) result.Add(enemy);
        }
        foreach (Mechanic mechanic in now.Mechanics)
        {
            if (!seenMechanics.Contains(mechanic)) result.Add(new Element { Category = Category.Mechanic, Mechanic = mechanic, Name = MechanicName(mechanic) });
        }
        foreach (ItemType item in now.Items)
        {
            if (!seenItems.Contains(item)) result.Add(new Element { Category = Category.Item, Item = item, Name = ItemName(item) });
        }

        if (result.Count > max) result.RemoveRange(max, result.Count - max);
        return result;
    }

    private static Contents Read(StageConfig stage)
    {
        if (stage == null) return null;

        Contents contents = new Contents();
        HashSet<string> enemyNames = new HashSet<string>();
        if (stage.Waves != null)
        {
            foreach (WaveData wave in stage.Waves)
            {
                if (wave == null) continue;

                // 적 종류는 웨이브 값이 아니라 실제로 나오는 프리팹의 값이 맞다(CLAUDE.md).
                EnemyKind kind = wave.Kind;
                bool miniBoss = false;
                if (wave.PrefabOverride != null && wave.PrefabOverride.TryGetComponent(out Enemy prefab))
                {
                    kind = prefab.Kind;
                    miniBoss = kind == EnemyKind.Boss && wave.PrefabOverride.name.Contains("Mini");
                }

                string name = EnemyName(kind, miniBoss);
                if (enemyNames.Add(name))
                {
                    ColorType color = kind == EnemyKind.Elite || kind == EnemyKind.Boss
                        ? ColorType.White
                        : FirstColor(wave);
                    contents.Enemies.Add(new Element { Category = Category.Enemy, Enemy = kind, EnemyColor = color, Name = name });
                }

                if (wave.SupplyItems != null) AddItems(contents.Items, wave.SupplyItems);
            }
        }

        if (stage.HitMode == HitMode.Toggle) contents.Mechanics.Add(Mechanic.Toggle);
        if (stage.Gates != null && stage.Gates.Length > 0) contents.Mechanics.Add(Mechanic.Gate);
        if (stage.BulletCancel) contents.Mechanics.Add(Mechanic.Cancel);
        if (stage.RuleFlipPhase > 0f) contents.Mechanics.Add(Mechanic.RuleFlip);
        if (stage.Lasers != null && stage.Lasers.Length > 0) contents.Mechanics.Add(Mechanic.Laser);
        if (stage.ItemDropChance > 0f && stage.ItemPool != null) AddItems(contents.Items, stage.ItemPool);
        return contents;
    }

    private static void AddItems(List<ItemType> list, ItemType[] items)
    {
        foreach (ItemType item in items)
        {
            if (!list.Contains(item)) list.Add(item);
        }
    }

    private static ColorType FirstColor(WaveData wave)
    {
        if (wave.Colors != null)
        {
            foreach (ColorType color in wave.Colors) if (color != ColorType.None) return color;
        }
        if (wave.Formations != null)
        {
            foreach (FormationData formation in wave.Formations)
            {
                if (formation?.Slots == null) continue;
                foreach (FormationSlot slot in formation.Slots) if (slot.Color != ColorType.None) return slot.Color;
            }
        }
        return ColorType.Red;
    }

    public static string EnemyName(EnemyKind kind, bool miniBoss = false)
    {
        return kind switch
        {
            EnemyKind.Normal => "일반",
            EnemyKind.ZigZag => "지그재그",
            EnemyKind.Elite => "흰색 엘리트",
            EnemyKind.Shooter => "사격",
            EnemyKind.Absorber => "흡수",
            EnemyKind.Boss => miniBoss ? "중간 보스" : "보스",
            EnemyKind.Splitter => "분열",
            EnemyKind.Chameleon => "카멜레온",
            EnemyKind.Medic => "힐러",
            EnemyKind.Diver => "돌진",
            EnemyKind.Twin => "쌍둥이",
            _ => kind.ToString()
        };
    }

    public static string MechanicName(Mechanic mechanic)
    {
        return mechanic switch
        {
            Mechanic.Toggle => "토글 모드",
            Mechanic.Gate => "필터 게이트",
            Mechanic.Cancel => "탄 상쇄",
            Mechanic.RuleFlip => "룰 반전",
            Mechanic.Laser => "레이저",
            _ => mechanic.ToString()
        };
    }

    public static string ItemName(ItemType item)
    {
        return item switch
        {
            ItemType.PrismBomb => "프리즘 폭탄",
            ItemType.SafeZone => "안전 구역",
            ItemType.Shield => "방어막",
            ItemType.Heart => "하트",
            ItemType.Pierce => "관통탄",
            ItemType.Slow => "감속",
            ItemType.Wild => "필살탄",
            ItemType.Spread => "분광",
            _ => item.ToString()
        };
    }
}
