using NUnit.Framework;
using UnityEngine;

// 커서 그림(GameCursor)과 클릭 원 이펙트 곡선(ClickRippleMath).
public class PointerFxTests
{
    private UIPalette _palette;

    [SetUp]
    public void SetUp() => _palette = ScriptableObject.CreateInstance<UIPalette>();

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_palette);

    private const int R = GameCursor.Resolution;
    private const float F = R / (float)GameCursor.Size;

    private static Color32 PixelAt(Color32[] pixels, int x, int yFromTop) => pixels[(R - 1 - yFromTop) * R + x];

    [Test]
    public void 커서_픽셀은_크기에_맞고_누름_위치_근처가_불투명하다()
    {
        Color32[] pixels = GameCursor.Pixels(false, _palette);
        Assert.AreEqual(R * R, pixels.Length);

        int hx = Mathf.RoundToInt(GameCursor.Hotspot.x * F);
        int hy = Mathf.RoundToInt(GameCursor.Hotspot.y * F);
        Assert.Greater(PixelAt(pixels, hx + 2, hy + 16).a, 200, "누름 위치 근처는 화살표 몸통이어야 한다");
    }

    [Test]
    public void 커서_바깥_모서리는_투명하다()
    {
        Color32[] pixels = GameCursor.Pixels(false, _palette);
        Assert.AreEqual(0, PixelAt(pixels, R - 1, 0).a);
        Assert.AreEqual(0, PixelAt(pixels, 0, R - 1).a);
        Assert.AreEqual(0, PixelAt(pixels, R - 1, R - 1).a);
    }

    [Test]
    public void 눌린_커서는_눌리지_않은_커서와_다르다()
    {
        Color32[] normal = GameCursor.Pixels(false, _palette);
        Color32[] pressed = GameCursor.Pixels(true, _palette);
        Assert.AreNotEqual(normal, pressed);
    }

    [Test]
    public void 원_이펙트는_작게_시작해_최대_반지름에서_끝난다()
    {
        Assert.AreEqual(ClickRippleMath.MaxRadius * ClickRippleMath.StartRadiusRatio, ClickRippleMath.Radius(0f), 0.001f);
        Assert.AreEqual(ClickRippleMath.MaxRadius, ClickRippleMath.Radius(1f), 0.001f);
    }

    [Test]
    public void 원_이펙트는_퍼지며_가늘어지고_사라진다()
    {
        float lastRadius = -1f;
        float lastThickness = float.MaxValue;
        float lastAlpha = float.MaxValue;
        for (float t = 0f; t <= 1.0001f; t += 0.1f)
        {
            Assert.GreaterOrEqual(ClickRippleMath.Radius(t), lastRadius);
            Assert.LessOrEqual(ClickRippleMath.Thickness(t), lastThickness);
            Assert.LessOrEqual(ClickRippleMath.RingAlpha(t), lastAlpha);
            lastRadius = ClickRippleMath.Radius(t);
            lastThickness = ClickRippleMath.Thickness(t);
            lastAlpha = ClickRippleMath.RingAlpha(t);
        }
        Assert.AreEqual(0f, ClickRippleMath.RingAlpha(1f), 0.001f);
        Assert.AreEqual(0f, ClickRippleMath.DotAlpha(ClickRippleMath.DotLife), 0.001f);
    }

    [Test]
    public void 원_이펙트_오브젝트_크기는_가장_큰_고리를_담는다()
    {
        // 가장 큰 때(t=1)의 바깥 윤곽이 오브젝트 안에 들어와야 잘리지 않는다.
        float outerEdge = ClickRippleMath.Radius(1f) + (ClickRippleMath.Thickness(1f) + ClickRippleMath.ShadowExtra) * 0.5f;
        Assert.GreaterOrEqual(ClickRippleMath.FieldSize * 0.5f, outerEdge);
    }
}
