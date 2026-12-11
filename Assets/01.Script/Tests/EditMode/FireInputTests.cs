using NUnit.Framework;

// 함께 누르기(GameDesign 4장): 혼합탄이 꺼져 있으면 누르고 있는 색 가운데 나중에 누른 하나만 쏜다.
public class FireInputTests
{
    [Test]
    public void 함께_누르면_나중에_누른_색이다()
    {
        Assert.AreEqual(ColorType.Green, FireInput.PickLatest(ColorType.Red | ColorType.Green, 1, 2, 0));
        Assert.AreEqual(ColorType.Red, FireInput.PickLatest(ColorType.Red | ColorType.Blue, 5, 0, 3));
    }

    [Test]
    public void 나중_색을_떼면_아직_누른_색으로_돌아간다()
    {
        // 초록(순번 2)을 뗐으니 누르는 것은 빨강뿐이다. 순번이 더 커도 떼어진 색은 고르지 않는다.
        Assert.AreEqual(ColorType.Red, FireInput.PickLatest(ColorType.Red, 1, 2, 0));
    }

    [Test]
    public void 미끄러뜨려_옮긴_색을_쏜다()
    {
        // 파랑을 누른 채 빨강에서 초록으로 미끄러뜨리면 초록이 새로 눌린 순번을 받는다.
        Assert.AreEqual(ColorType.Green, FireInput.PickLatest(ColorType.Green | ColorType.Blue, 1, 3, 2));
    }

    [Test]
    public void 세_색과_아무것도_없을_때()
    {
        Assert.AreEqual(ColorType.Blue, FireInput.PickLatest(ColorType.White, 1, 2, 3));
        Assert.AreEqual(ColorType.None, FireInput.PickLatest(ColorType.None, 1, 2, 3));
    }
}
