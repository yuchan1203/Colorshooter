using NUnit.Framework;

// 메인 화면 양옆 메뉴 열의 배치(GameDesign 8.1, MainMenuLayout): 메뉴가 늘어도 열이 화면 안에 들어간다.
public class MainMenuLayoutTests
{
    [Test]
    public void 세_줄은_씬의_원래_열_높이와_같고_놀이_영역을_건드리지_않는다()
    {
        Assert.AreEqual(584f, MainMenuLayout.Height(3), 0.01f);
        Assert.AreEqual(1f, MainMenuLayout.Scale(3));
        Assert.AreEqual(0f, MainMenuLayout.ExtraHeight(3));
        Assert.AreEqual(0f, MainMenuLayout.ExtraHeight(1));
    }

    [Test]
    public void 네_줄까지는_원래_크기로_아래로_길어진다()
    {
        Assert.AreEqual(1f, MainMenuLayout.Scale(4));
        Assert.AreEqual(MainMenuLayout.ButtonSize.y + MainMenuLayout.Gap, MainMenuLayout.ExtraHeight(4), 0.01f);
    }

    [Test]
    public void 네_줄을_넘으면_네_줄_높이_안에_줄여_넣는다([Values(5, 6, 8, 12)] int rows)
    {
        Assert.Less(MainMenuLayout.Scale(rows), 1f);
        Assert.AreEqual(MainMenuLayout.Height(MainMenuLayout.MaxFullRows), MainMenuLayout.Height(rows), 0.01f);
        Assert.AreEqual(MainMenuLayout.ExtraHeight(MainMenuLayout.MaxFullRows), MainMenuLayout.ExtraHeight(rows), 0.01f);
    }

    [Test]
    public void 마지막_버튼의_아래_끝이_열_높이와_맞는다([Values(1, 3, 4, 7)] int rows)
    {
        float bottom = MainMenuLayout.RowY(rows - 1) - MainMenuLayout.ButtonSize.y * 0.5f;
        Assert.AreEqual(-MainMenuLayout.NaturalHeight(rows), bottom, 0.01f);
    }
}
