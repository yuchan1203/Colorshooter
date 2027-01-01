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

    [TearDown]
    public void 화면_버튼을_뗀다()
    {
        FireInput.SetScreenHeld(ColorType.None);
        FireInput.DiscardPresses();
    }

    [Test]
    public void 누르고_있어도_한_번만_나온다()
    {
        FireInput.SetScreenHeld(ColorType.Red);
        Assert.AreEqual(ColorType.Red, FireInput.TakePress());
        Assert.AreEqual(ColorType.None, FireInput.TakePress());
    }

    [Test]
    public void 읽기_전에_떼어도_누른_색이_남는다()
    {
        FireInput.SetScreenHeld(ColorType.Green);
        FireInput.SetScreenHeld(ColorType.None);
        Assert.AreEqual(ColorType.Green, FireInput.TakePress());
    }

    [Test]
    public void 미끄러뜨리면_새_색이_나오고_떼면_나오지_않는다()
    {
        FireInput.SetScreenHeld(ColorType.Red);
        FireInput.TakePress();
        FireInput.SetScreenHeld(ColorType.Red | ColorType.Blue);
        Assert.AreEqual(ColorType.Blue, FireInput.TakePress());
        FireInput.SetScreenHeld(ColorType.Red);
        Assert.AreEqual(ColorType.None, FireInput.TakePress(), "나중 색을 떼도 앞 색이 다시 나가지 않는다");
    }

    [Test]
    public void 버린_누름은_나오지_않는다()
    {
        FireInput.SetScreenHeld(ColorType.Red);
        FireInput.DiscardPresses();
        Assert.AreEqual(ColorType.None, FireInput.TakePress());
    }

    [Test]
    public void 기억한_누름은_한_번_나오고_시간이_지나면_잊는다()
    {
        PressMemory memory = new PressMemory();
        memory.Press(ColorType.Red);
        memory.Press(ColorType.Blue);
        memory.Press(ColorType.None);
        memory.Tick(PressMemory.Duration * 0.9f);
        Assert.AreEqual(ColorType.Blue, memory.Take());
        Assert.AreEqual(ColorType.None, memory.Take());

        memory.Press(ColorType.Red);
        memory.Tick(PressMemory.Duration);
        Assert.AreEqual(ColorType.None, memory.Take());
    }
}
