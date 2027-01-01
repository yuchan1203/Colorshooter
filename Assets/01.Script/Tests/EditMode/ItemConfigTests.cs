using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 아이템·등급 정의(GameDesign 6.2, 도감 순서 8.11.1). 아이템이나 등급을 더하고 뺄 때 고칠 곳이 ItemConfig 한 곳이 되도록,
// 정의 규칙(ItemConfig.Errors)과 승급 굴림을 시험한다. 저장(PlayerPrefs)은 쓰지 않는다.
public class ItemConfigTests
{
    private const string AssetPath = "Assets/03.Data/ItemConfig.asset";

    private static ItemConfig LoadAsset()
    {
        ItemConfig config = AssetDatabase.LoadAssetAtPath<ItemConfig>(AssetPath);
        Assert.IsNotNull(config, $"{AssetPath}가 없습니다.");
        return config;
    }

    // 에셋을 메모리에서만 복사해 고쳐 본다(에셋 파일은 그대로).
    private static ItemConfig EditedCopy(Action<SerializedObject> edit)
    {
        ItemConfig copy = UnityEngine.Object.Instantiate(LoadAsset());
        SerializedObject so = new SerializedObject(copy);
        edit(so);
        so.ApplyModifiedPropertiesWithoutUndo();
        return copy;
    }

    private static SerializedProperty ItemRow(SerializedObject so, ItemType type)
    {
        SerializedProperty items = so.FindProperty("_items");
        for (int i = 0; i < items.arraySize; i++)
        {
            SerializedProperty row = items.GetArrayElementAtIndex(i);
            if (row.FindPropertyRelative("_type").intValue == (int)type) return row;
        }
        Assert.Fail($"{type} 줄이 없습니다.");
        return null;
    }

    private static string Report(List<string> errors) => "받은 오류:\n- " + string.Join("\n- ", errors);

    // 굴림 값을 차례로 돌려준다.
    private static Func<float> Sequence(params float[] values)
    {
        int index = 0;
        return () => values[Mathf.Min(index++, values.Length - 1)];
    }

    [Test]
    public void 에셋이_GameAssets에_연결되어_있고_규칙_오류가_없다()
    {
        ItemConfig asset = LoadAsset();
        Assert.AreSame(asset, GameAssets.Items);
        List<string> errors = asset.Errors();
        Assert.IsEmpty(errors, Report(errors));
    }

    [Test]
    public void 에셋은_기획서_6_2_표와_같다()
    {
        ItemConfig config = LoadAsset();
        string[] order = { "스펀지", "냄비 뚜껑", "반창고", "물풍선", "모래시계", "지우개",
                           "대왕 스펀지", "프리즘", "구급상자", "물 양동이", "회중시계", "수정 테이프",
                           "자석", "스프링", "운동화", "색연필", "나침반", "태엽", "로켓 신발", "무지개 붓" };
        CollectionAssert.AreEqual(order, config.Items.Select(i => i.Name).ToArray(), "아이템 도감 순서(8.11.1)");

        CollectionAssert.AreEqual(new[] { "일반", "영웅" }, config.Grades.Select(g => g.Name).ToArray());
        Assert.AreEqual(0.15f, config.Grades[1].UpgradeChance, 1e-5f);
        CollectionAssert.AreEqual(new[] { 100, 200 }, config.Grades.Select(g => g.CodexReward).ToArray());

        Assert.AreEqual(ItemType.WaterBalloon, ItemType.WaterBucket.BaseItem());
        Assert.AreEqual(ItemType.Sponge, ItemType.BigSponge.BaseItem());
        Assert.AreEqual(ItemType.Sponge, ItemType.Prism.BaseItem());
        Assert.AreEqual(ItemType.Bandage, ItemType.FirstAidKit.BaseItem());
        Assert.AreEqual(ItemType.Eraser, ItemType.CorrectionTape.BaseItem());
        Assert.AreEqual(ItemType.Hourglass, ItemType.PocketWatch.BaseItem());
        Assert.IsTrue(ItemType.Prism.Has(ItemEffectKind.Safe) && ItemType.Prism.Has(ItemEffectKind.Spread));

        // 기획서 6.2: 자석·스프링·운동화·색연필과 영웅 짝
        Assert.AreEqual(ItemType.Magnet, ItemType.Compass.BaseItem());
        Assert.AreEqual(ItemType.Spring, ItemType.Clockwork.BaseItem());
        Assert.AreEqual(ItemType.Sneakers, ItemType.RocketShoes.BaseItem());
        Assert.AreEqual(ItemType.ColorPencil, ItemType.RainbowBrush.BaseItem());
        Assert.IsTrue(ItemType.Magnet.Has(ItemEffectKind.Magnet) && ItemType.Compass.Has(ItemEffectKind.MagnetAll));
        Assert.IsTrue(ItemType.Spring.Has(ItemEffectKind.BulletSpeed) && ItemType.Clockwork.Has(ItemEffectKind.BulletSpeed));
        Assert.IsTrue(ItemType.Sneakers.Has(ItemEffectKind.MoveSpeed) && ItemType.RocketShoes.Has(ItemEffectKind.MoveSpeed));
        Assert.IsTrue(ItemType.ColorPencil.Has(ItemEffectKind.Mix) && ItemType.RainbowBrush.Has(ItemEffectKind.MixWhite));

        Assert.AreEqual(20f, config.Find(ItemType.Magnet).Effects[0].Duration);
        Assert.AreEqual(40f, config.Find(ItemType.Compass).Effects[0].Duration);
        Assert.AreEqual(10f, config.Find(ItemType.Spring).Effects[0].Duration);
        Assert.AreEqual(20f, config.Find(ItemType.Clockwork).Effects[0].Duration);
        Assert.AreEqual(10f, config.Find(ItemType.Sneakers).Effects[0].Duration);
        Assert.AreEqual(20f, config.Find(ItemType.RocketShoes).Effects[0].Duration);
        Assert.AreEqual(10, config.Find(ItemType.ColorPencil).Effects[0].Amount);
        Assert.AreEqual(20, config.Find(ItemType.RainbowBrush).Effects[0].Amount);
    }

    [Test]
    public void 줄이_없는_값은_없앤_아이템이다()
    {
        Assert.IsTrue(ItemType.Pierce.IsRetired());
        Assert.AreEqual("?", ItemType.Pierce.ToLabel());
        Assert.IsFalse(GameNames.Items.ContainsValue(ItemType.Pierce));
    }

    [Test]
    public void 줄을_지우면_이름_표에서_빠진다()
    {
        ItemConfig copy = EditedCopy(so =>
        {
            SerializedProperty items = so.FindProperty("_items");
            for (int i = items.arraySize - 1; i >= 0; i--)
            {
                if (items.GetArrayElementAtIndex(i).FindPropertyRelative("_type").intValue == (int)ItemType.PocketWatch)
                    items.DeleteArrayElementAtIndex(i);
            }
        });
        Assert.IsNull(copy.Find(ItemType.PocketWatch));
        Assert.IsEmpty(copy.Errors(), Report(copy.Errors()));
        CollectionAssert.DoesNotContain(copy.PairsOf(ItemType.Hourglass, "Heroic"), ItemType.PocketWatch);
    }

    [Test]
    public void 굴림은_뒤_등급부터_확률로_짝이_된다()
    {
        ItemConfig config = LoadAsset();
        Assert.AreEqual(ItemType.WaterBucket, config.Roll(ItemType.WaterBalloon, Sequence(0.1f, 0f)));
        Assert.AreEqual(ItemType.WaterBalloon, config.Roll(ItemType.WaterBalloon, Sequence(0.5f)));
        // 짝이 둘이면 두 번째 굴림으로 고르게 고른다(목록 순서: 대왕 스펀지, 프리즘).
        Assert.AreEqual(ItemType.BigSponge, config.Roll(ItemType.Sponge, Sequence(0f, 0.2f)));
        Assert.AreEqual(ItemType.Prism, config.Roll(ItemType.Sponge, Sequence(0f, 0.7f)));
        // 짝이 없는 냄비 뚜껑은 굴리지 않는다.
        Assert.AreEqual(ItemType.PotLid, config.Roll(ItemType.PotLid, Sequence(0f)));
    }

    // 그림이 빠지면 짝의 그림으로 대신 보여서 놓치기 쉽다(ItemArtSet.Get). 줄마다 물체와 등급 윤곽 실루엣이 있어야 한다.
    [Test]
    public void 모든_아이템에_그림과_등급_윤곽이_있다()
    {
        ItemArtSet art = GameAssets.ItemArt;
        Assert.IsNotNull(art, "GameAssets에 ItemArtSet이 연결돼 있어야 합니다");
        Assert.IsNotNull(art.Sparkle, "반짝임 그림");
        foreach (ItemDefinition item in LoadAsset().Items)
        {
            ItemArtSet.Entry entry = art.Find(item.Type);
            Assert.IsNotNull(entry, $"{item.Name}의 그림 줄");
            Assert.IsNotNull(entry.Edge, $"{item.Name}의 윤곽 실루엣");
        }
    }

    // 실제 확률로 여러 번 굴려 6.2의 비율이 나오는지 본다(시드 고정이라 결과가 늘 같다).
    [Test]
    public void 굴림은_15퍼센트가_영웅이고_스펀지는_두_짝이_반반이다()
    {
        ItemConfig config = LoadAsset();
        System.Random random = new System.Random(1234);
        Func<float> next = () => (float)random.NextDouble();
        const int count = 40000;

        int bucket = 0;
        for (int i = 0; i < count; i++)
        {
            if (config.Roll(ItemType.WaterBalloon, next) == ItemType.WaterBucket) bucket++;
        }
        Assert.AreEqual(0.15, bucket / (double)count, 0.01, "물풍선 → 물 양동이");

        int big = 0, prism = 0;
        for (int i = 0; i < count; i++)
        {
            ItemType rolled = config.Roll(ItemType.Sponge, next);
            if (rolled == ItemType.BigSponge) big++;
            else if (rolled == ItemType.Prism) prism++;
        }
        Assert.AreEqual(0.15, (big + prism) / (double)count, 0.01, "스펀지 → 영웅");
        Assert.AreEqual(0.5, big / (double)(big + prism), 0.05, "대왕 스펀지와 프리즘은 반반");

        for (int i = 0; i < 1000; i++) Assert.AreEqual(ItemType.PotLid, config.Roll(ItemType.PotLid, next));
    }

    [Test]
    public void 영웅을_직접_적은_보급은_굴림_없이_그대로다()
    {
        ItemConfig config = LoadAsset();
        Assert.AreEqual(ItemType.Prism, config.Roll(ItemType.Prism, Sequence(0f)));
        Assert.AreEqual(ItemType.WaterBucket, config.Roll(ItemType.WaterBucket, Sequence(0f)));
    }

    [Test]
    public void 등급을_더하면_그_등급부터_먼저_굴린다()
    {
        // 셋째 등급(전설)을 더하고 회중시계를 그 등급으로 옮긴다: 코드 수정 없이 설정만으로 된다.
        ItemConfig copy = EditedCopy(so =>
        {
            SerializedProperty grades = so.FindProperty("_grades");
            grades.InsertArrayElementAtIndex(grades.arraySize - 1);
            SerializedProperty legend = grades.GetArrayElementAtIndex(grades.arraySize - 1);
            legend.FindPropertyRelative("_id").stringValue = "Legend";
            legend.FindPropertyRelative("_name").stringValue = "전설";
            legend.FindPropertyRelative("_upgradeChance").floatValue = 0.05f;
            legend.FindPropertyRelative("_pickupPrefix").stringValue = "전설!";
            ItemRow(so, ItemType.PocketWatch).FindPropertyRelative("_grade").stringValue = "Legend";
        });
        Assert.IsEmpty(copy.Errors(), Report(copy.Errors()));
        Assert.AreEqual(ItemType.PocketWatch, copy.Roll(ItemType.Hourglass, Sequence(0.01f, 0f)));
        // 전설에 걸리지 않으면 영웅을 굴리는데, 모래시계의 영웅 짝이 이제 없으므로 그대로다.
        Assert.AreEqual(ItemType.Hourglass, copy.Roll(ItemType.Hourglass, Sequence(0.5f, 0f)));
        Assert.AreEqual("전설! 회중시계", copy.PickupLabel(copy.Find(ItemType.PocketWatch)));
    }

    [Test]
    public void 먹을_때_알림은_등급_머리말을_붙인다()
    {
        ItemConfig config = LoadAsset();
        Assert.AreEqual("스펀지!", config.PickupLabel(config.Find(ItemType.Sponge)));
        Assert.AreEqual("영웅! 프리즘", config.PickupLabel(config.Find(ItemType.Prism)));
    }

    [Test]
    public void 같은_종류나_이름을_두_번_쓰면_막는다()
    {
        ItemConfig copy = EditedCopy(so =>
        {
            ItemRow(so, ItemType.PocketWatch).FindPropertyRelative("_name").stringValue = "모래시계";
            ItemRow(so, ItemType.WaterBucket).FindPropertyRelative("_type").intValue = (int)ItemType.BigSponge;
        });
        List<string> errors = copy.Errors();
        Assert.IsTrue(errors.Any(e => e.Contains("'모래시계'이 겹칩니다")), Report(errors));
        Assert.IsTrue(errors.Any(e => e.Contains("같은 종류가 두 번")), Report(errors));
    }

    [Test]
    public void 없는_등급이나_기본_등급이_아닌_짝을_막는다()
    {
        ItemConfig copy = EditedCopy(so =>
        {
            ItemRow(so, ItemType.PocketWatch).FindPropertyRelative("_grade").stringValue = "없는등급";
            ItemRow(so, ItemType.FirstAidKit).FindPropertyRelative("_base").intValue = (int)ItemType.Prism;
        });
        List<string> errors = copy.Errors();
        Assert.IsTrue(errors.Any(e => e.Contains("'없는등급'가 등급 목록에 없습니다")), Report(errors));
        Assert.IsTrue(errors.Any(e => e.Contains("FirstAidKit") && e.Contains("기본 등급 아이템이 아닙니다")), Report(errors));
    }

    [Test]
    public void 기본_등급은_소개_요소가_있고_짝이_자기_자신이다()
    {
        ItemConfig copy = EditedCopy(so =>
        {
            SerializedProperty sponge = ItemRow(so, ItemType.Sponge);
            sponge.FindPropertyRelative("_element").stringValue = "";
            sponge.FindPropertyRelative("_base").intValue = (int)ItemType.PotLid;
        });
        List<string> errors = copy.Errors();
        Assert.IsTrue(errors.Any(e => e.Contains("Sponge") && e.Contains("소개 요소")), Report(errors));
        Assert.IsTrue(errors.Any(e => e.Contains("Sponge") && e.Contains("자기 자신")), Report(errors));
    }

    [Test]
    public void 지속_효과의_시간과_수가_0이면_막는다()
    {
        ItemConfig copy = EditedCopy(so =>
        {
            ItemRow(so, ItemType.Hourglass).FindPropertyRelative("_effects").GetArrayElementAtIndex(0)
                .FindPropertyRelative("Duration").floatValue = 0f;
            ItemRow(so, ItemType.Bandage).FindPropertyRelative("_effects").GetArrayElementAtIndex(0)
                .FindPropertyRelative("Amount").intValue = 0;
        });
        List<string> errors = copy.Errors();
        Assert.IsTrue(errors.Any(e => e.Contains("Hourglass") && e.Contains("시간")), Report(errors));
        Assert.IsTrue(errors.Any(e => e.Contains("Bandage") && e.Contains("수가")), Report(errors));
    }
}
