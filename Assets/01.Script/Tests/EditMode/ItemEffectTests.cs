using System;
using System.Collections.Generic;
using NUnit.Framework;

// 아이템 효과 계산(GameDesign 6.2 효과 세부): 색 지우기의 색 고르기, 같은 효과 나눠 쓰기, 최대 체력 효과.
public class ItemEffectTests
{
    // 늘 첫 후보를 고른다.
    private static readonly Func<int, int> First = n => 0;
    // 늘 마지막 후보를 고른다.
    private static readonly Func<int, int> Last = n => n - 1;

    [Test]
    public void 화면의_적에게_있는_원색에서만_고른다()
    {
        // 노랑(빨강+초록)과 빨강만 있으면 파랑은 고르지 않는다.
        var colors = new[] { ColorType.Yellow, ColorType.Red };
        CollectionAssert.AreEqual(new[] { ColorType.Red }, ItemEffectRules.PickColors(colors, 1, First));
        CollectionAssert.AreEqual(new[] { ColorType.Green }, ItemEffectRules.PickColors(colors, 1, Last));
    }

    [Test]
    public void 두_색은_서로_다르고_빨강_초록_파랑_순서다()
    {
        var colors = new[] { ColorType.White };
        List<ColorType> picked = ItemEffectRules.PickColors(colors, 2, Last);
        CollectionAssert.AreEqual(new[] { ColorType.Green, ColorType.Blue }, picked);
        Assert.AreEqual("초록, 파랑", ItemEffectRules.ColorNames(picked));
    }

    [Test]
    public void 있는_원색이_하나뿐이면_그_하나만_지운다()
    {
        var colors = new[] { ColorType.Blue, ColorType.Blue };
        CollectionAssert.AreEqual(new[] { ColorType.Blue }, ItemEffectRules.PickColors(colors, 2, First));
    }

    [Test]
    public void 적이_없으면_세_원색에서_고른다()
    {
        CollectionAssert.AreEqual(new[] { ColorType.Blue }, ItemEffectRules.PickColors(new ColorType[0], 1, Last));
        Assert.AreEqual(2, ItemEffectRules.PickColors(new[] { ColorType.None }, 2, First).Count);
    }

    [Test]
    public void 같은_효과는_남은_시간이_긴_쪽을_따른다()
    {
        // 대왕 스펀지(10초) 뒤에 스펀지(5초)를 먹어도 짧아지지 않는다.
        Assert.AreEqual(8f, ItemEffectRules.Extend(8f, 5f));
        Assert.AreEqual(5f, ItemEffectRules.Extend(2f, 5f));
        Assert.AreEqual(5f, ItemEffectRules.Extend(0f, 5f));
    }

    [TestCase(3, 2, 4, 3, TestName = "최대_체력이_늘고_늘어난_칸도_찬다")]
    [TestCase(5, 5, 6, 6, TestName = "한계까지는_늘어난다")]
    [TestCase(6, 4, 6, 5, TestName = "한계면_1_회복만_한다")]
    [TestCase(6, 6, 6, 6, TestName = "한계이고_가득하면_그대로다")]
    public void 최대_체력_효과(int max, int current, int expectedMax, int expectedCurrent)
    {
        ItemEffectRules.GrowMaxHealth(max, current, 1, 6, out int newMax, out int newCurrent);
        Assert.AreEqual(expectedMax, newMax);
        Assert.AreEqual(expectedCurrent, newCurrent);
    }

    [Test]
    public void 효과가_있는_줄은_모두_효과_종류로_나뉜다()
    {
        // 아이템마다 따로 짠 코드가 없도록, 모든 아이템 효과가 ItemEffectKind의 값이어야 한다.
        foreach (ItemDefinition item in ItemConfig.Instance.Items)
        {
            foreach (ItemEffect effect in item.Effects)
                Assert.IsTrue(Enum.IsDefined(typeof(ItemEffectKind), effect.Kind), $"{item.Name}: 모르는 효과 {(int)effect.Kind}");
        }
    }
}
