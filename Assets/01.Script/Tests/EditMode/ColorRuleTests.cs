using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 색 규칙(GameDesign의 색 빼기·토글). 적 색에서 탄 색을 빼거나 뒤집고, 무색이 되면 처치다.
public class ColorRuleTests
{
    private static IEnumerable<ColorType> AllColors() =>
        Enumerable.Range(0, 8).Select(value => (ColorType)value);

    [TestCase(ColorType.Red, ColorType.Red, ColorType.None)]
    [TestCase(ColorType.Yellow, ColorType.Red, ColorType.Green)]
    [TestCase(ColorType.White, ColorType.Blue, ColorType.Yellow)]
    [TestCase(ColorType.White, ColorType.Yellow, ColorType.Blue)]
    [TestCase(ColorType.Red, ColorType.Green, ColorType.Red)]
    [TestCase(ColorType.Cyan, ColorType.Magenta, ColorType.Green)]
    public void Safe는_탄_색만_빼고_없는_색은_무시한다(ColorType target, ColorType bullet, ColorType expected)
    {
        Assert.AreEqual(expected, target.Apply(bullet, HitMode.Safe));
    }

    [TestCase(ColorType.Red, ColorType.Red, ColorType.None)]
    [TestCase(ColorType.Red, ColorType.Green, ColorType.Yellow)]
    [TestCase(ColorType.Yellow, ColorType.Blue, ColorType.White)]
    [TestCase(ColorType.Cyan, ColorType.Magenta, ColorType.Yellow)]
    public void Toggle은_있는_색은_빼고_없는_색은_더한다(ColorType target, ColorType bullet, ColorType expected)
    {
        Assert.AreEqual(expected, target.Apply(bullet, HitMode.Toggle));
    }

    [Test]
    public void Safe_결과는_원래_색의_일부이고_탄_색을_남기지_않는다()
    {
        foreach (ColorType target in AllColors())
        foreach (ColorType bullet in AllColors())
        {
            ColorType result = target.Apply(bullet, HitMode.Safe);
            Assert.AreEqual(result, result & target, $"{target} - {bullet}");
            Assert.IsFalse(result.Has(bullet), $"{target} - {bullet} = {result}");
        }
    }

    [Test]
    public void 같은_탄으로_Toggle을_두_번_하면_원래_색으로_돌아온다()
    {
        foreach (ColorType target in AllColors())
        foreach (ColorType bullet in AllColors())
        {
            Assert.AreEqual(target, target.Apply(bullet, HitMode.Toggle).Apply(bullet, HitMode.Toggle), $"{target} ^ {bullet}");
        }
    }

    [Test]
    public void 결과에는_RGB_밖의_비트가_남지_않는다()
    {
        ColorType outside = (ColorType)8;
        foreach (HitMode mode in Enum.GetValues(typeof(HitMode)))
        {
            Assert.AreEqual(ColorType.Red, (ColorType.Red | outside).Apply(ColorType.None, mode));
            Assert.AreEqual(ColorType.None, ColorType.None.Apply(outside, mode));
        }
    }

    [TestCase(ColorType.None, 0)]
    [TestCase(ColorType.Red, 1)]
    [TestCase(ColorType.Green, 1)]
    [TestCase(ColorType.Blue, 1)]
    [TestCase(ColorType.Yellow, 2)]
    [TestCase(ColorType.Magenta, 2)]
    [TestCase(ColorType.Cyan, 2)]
    [TestCase(ColorType.White, 3)]
    public void BitCount는_섞인_원색_수다(ColorType color, int expected)
    {
        Assert.AreEqual(expected, color.BitCount());
    }

    [Test]
    public void 여덟_색의_한국어_이름과_표시_색은_모두_다르다()
    {
        List<ColorType> colors = AllColors().ToList();
        Assert.AreEqual(colors.Count, colors.Select(c => c.ToKoreanName()).Distinct().Count());
        Assert.AreEqual(colors.Count, colors.Select(c => c.ToColor()).Distinct().Count());
    }
}
