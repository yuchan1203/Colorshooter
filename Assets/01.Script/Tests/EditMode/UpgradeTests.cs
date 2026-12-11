using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 업그레이드 항목 정의(GameDesign 8.10)와 레벨별 값·구매 판단. 저장(PlayerPrefs)은 쓰지 않는다.
public class UpgradeTests
{
    private const string AssetPath = "Assets/03.Data/UpgradeConfig.asset";

    // GameDesign 8.10 항목 표: 종류, 최대 레벨, 레벨당 비용, LV.0 값, 최대 레벨 값, 보이는 데 필요한 클리어 수
    private static readonly object[] Table =
    {
        new object[] { UpgradeType.DropChance, 10, 500, 0.01f, 0.11f, 5 },
        new object[] { UpgradeType.MaxHealth, 4, 2500, 1f, 5f, 0 },
        new object[] { UpgradeType.MoveSpeed, 5, 500, 0f, 0.5f, 0 },
        new object[] { UpgradeType.AttractRange, 5, 500, 1.1f, 2.1f, 5 },
        new object[] { UpgradeType.ItemDuration, 5, 500, 0f, 0.5f, 5 },
        new object[] { UpgradeType.StartShield, 1, 2500, 0f, 1f, 0 },
        new object[] { UpgradeType.StartSupply, 1, 2500, 0f, 1f, 5 },
    };

    private static UpgradeConfig LoadAsset()
    {
        UpgradeConfig config = AssetDatabase.LoadAssetAtPath<UpgradeConfig>(AssetPath);
        Assert.IsNotNull(config, $"{AssetPath}가 없습니다.");
        return config;
    }

    [Test]
    public void 에셋이_GameAssets에_연결되어_있다()
    {
        Assert.AreSame(LoadAsset(), GameAssets.Upgrades);
    }

    [Test]
    public void 에셋의_항목_순서가_기획서_표와_같다()
    {
        UpgradeConfig config = LoadAsset();
        Assert.AreEqual(Table.Length, config.Items.Count);
        for (int i = 0; i < Table.Length; i++)
        {
            Assert.AreEqual(((object[])Table[i])[0], config.Items[i].Type, $"{i + 1}번째 항목");
        }
    }

    [TestCaseSource(nameof(Table))]
    public void 에셋의_수치가_기획서_표와_같다(UpgradeType type, int maxLevel, int cost, float startValue, float maxValue, int requiredClears)
    {
        UpgradeDefinition item = LoadAsset().Get(type);
        Assert.IsNotNull(item, $"{type} 항목이 없습니다.");
        Assert.AreEqual(maxLevel, item.MaxLevel, "최대 레벨");
        Assert.AreEqual(cost, item.Cost, "레벨당 비용");
        Assert.AreEqual(startValue, item.ValueAt(0), 0.0001f, "LV.0 값");
        Assert.AreEqual(maxValue, item.ValueAt(maxLevel), 0.0001f, "최대 레벨 값");
        Assert.AreEqual(maxValue, item.ValueAt(maxLevel + 3), 0.0001f, "최대 레벨을 넘는 값");
        Assert.AreEqual(requiredClears, item.RequiredClears, "보이는 데 필요한 클리어 수");
        Assert.IsFalse(string.IsNullOrEmpty(item.Name), "이름");
    }

    [Test]
    public void 코드_기본값이_에셋과_같다()
    {
        UpgradeConfig defaults = ScriptableObject.CreateInstance<UpgradeConfig>();
        try
        {
            UpgradeConfig asset = LoadAsset();
            Assert.AreEqual(asset.Items.Count, defaults.Items.Count);
            for (int i = 0; i < asset.Items.Count; i++)
            {
                Assert.AreEqual(JsonUtility.ToJson(asset.Items[i]), JsonUtility.ToJson(defaults.Items[i]), $"{asset.Items[i].Type}");
            }
        }
        finally
        {
            Object.DestroyImmediate(defaults);
        }
    }

    [Test]
    public void 최대_레벨이면_살_수_없다()
    {
        UpgradeDefinition item = new UpgradeDefinition(UpgradeType.MoveSpeed, "이동", 5, 500, 0f, 0.1f, 0, UpgradeFormat.BonusPercent);
        Assert.IsTrue(item.CanBuy(4, 500, 0));
        Assert.IsFalse(item.CanBuy(5, 99999, 0));
        Assert.IsTrue(item.IsMaxed(5));
    }

    [Test]
    public void 골드가_모자라면_살_수_없다()
    {
        UpgradeDefinition item = new UpgradeDefinition(UpgradeType.MaxHealth, "체력", 4, 2500, 1f, 1f, 0, UpgradeFormat.Count);
        Assert.IsTrue(item.CanBuy(0, 2500, 0));
        Assert.IsFalse(item.CanBuy(0, 2499, 0));
    }

    [Test]
    public void 보이기_전이면_살_수_없다()
    {
        UpgradeDefinition item = new UpgradeDefinition(UpgradeType.DropChance, "드롭", 10, 500, 0.01f, 0.01f, 5, UpgradeFormat.Percent);
        Assert.IsFalse(item.IsVisible(4));
        Assert.IsFalse(item.CanBuy(0, 99999, 4));
        Assert.IsTrue(item.IsVisible(5));
        Assert.IsTrue(item.CanBuy(0, 500, 5));
    }

    [TestCase(UpgradeType.DropChance, 2, "3%")]
    [TestCase(UpgradeType.MaxHealth, 1, "2")]
    [TestCase(UpgradeType.MoveSpeed, 2, "+20%")]
    [TestCase(UpgradeType.AttractRange, 1, "1.3")]
    [TestCase(UpgradeType.ItemDuration, 1, "+10%")]
    [TestCase(UpgradeType.StartShield, 0, "없음")]
    [TestCase(UpgradeType.StartSupply, 1, "있음")]
    public void 값_표시가_기획서_예와_같다(UpgradeType type, int level, string expected)
    {
        Assert.AreEqual(expected, LoadAsset().Get(type).FormatValue(level));
    }
}
