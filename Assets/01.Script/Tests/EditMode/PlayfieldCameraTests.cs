using NUnit.Framework;

// 화면 맞춤(GameDesign 4장): 게임 영역(y −5~5)을 안전 영역 높이에 맞추되, 보이는 폭이 MinWidth보다 좁아지면 폭에 맞추고
// 게임 영역 위 끝을 안전 영역 위 끝에 붙여 남는 세로를 아래에 둔다.
public class PlayfieldCameraTests
{
    private const float Eps = 0.01f;

    // 월드 y가 화면 아래에서 몇 픽셀인지
    private static float PixelOf(float worldY, float screenHeight, float size, float centerY)
    {
        float pixelsPerUnit = screenHeight / (2f * size);
        return (worldY - (centerY - size)) * pixelsPerUnit;
    }

    [TestCase(1080f, 1920f, 0f, 1920f)]     // 9:16
    [TestCase(1536f, 2048f, 0f, 2048f)]     // 3:4
    [TestCase(1080f, 2280f, 0f, 2280f)]     // 9:19
    [TestCase(1080f, 2400f, 0f, 2400f)]     // 9:20
    [TestCase(1080f, 2400f, 60f, 2300f)]    // 9:20, 노치·홈 표시줄
    public void 게임_영역이_안전_영역_안에_들고_폭을_지킨다(float width, float height, float safeBottom, float safeTop)
    {
        PlayfieldCamera.Solve(width, height, safeBottom, safeTop, out float size, out float centerY, out float visibleBottom);

        float visibleWidth = size * 2f * width / height;
        Assert.GreaterOrEqual(visibleWidth, PlayfieldCamera.MinWidth - Eps, "보이는 폭");
        Assert.AreEqual(safeTop, PixelOf(PlayfieldCamera.FieldTop, height, size, centerY), 0.5f, "위 끝은 안전 영역 위 끝");
        Assert.GreaterOrEqual(PixelOf(PlayfieldCamera.FieldBottom, height, size, centerY), safeBottom - 0.5f, "아래 끝은 안전 영역 안");
        Assert.AreEqual(centerY - size, visibleBottom, Eps);
    }

    [Test]
    public void 넓은_화면은_높이에_꼭_맞는다()
    {
        PlayfieldCamera.Solve(1080f, 1920f, 0f, 1920f, out float size, out float centerY, out float visibleBottom);
        Assert.AreEqual(5f, size, Eps);
        Assert.AreEqual(0f, centerY, Eps);
        Assert.AreEqual(PlayfieldCamera.FieldBottom, visibleBottom, Eps);
    }

    [Test]
    public void 길쭉한_화면은_폭에_맞추고_아래가_남는다()
    {
        // 1080×2280: 폭 5.2유닛에 맞추면 게임 영역 아래로 약 200px가 남는다.
        PlayfieldCamera.Solve(1080f, 2280f, 0f, 2280f, out float size, out float centerY, out float visibleBottom);
        Assert.AreEqual(PlayfieldCamera.MinWidth, size * 2f * 1080f / 2280f, Eps);
        Assert.AreEqual(203f, PixelOf(PlayfieldCamera.FieldBottom, 2280f, size, centerY), 2f);
        Assert.Less(visibleBottom, PlayfieldCamera.FieldBottom);
    }
}
