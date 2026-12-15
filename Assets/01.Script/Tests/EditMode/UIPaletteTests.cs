using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// UI 색 역할 팔레트(GameDesign 7.3). 필드 초깃값이 7.3 값과 같고, GameAssets에 에셋이 연결돼 있는지 본다.
public class UIPaletteTests
{
    private UIPalette _palette;

    [SetUp]
    public void SetUp() => _palette = ScriptableObject.CreateInstance<UIPalette>();

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(_palette);

    private static void AssertColor(string expectedHex, Color actual, string label)
    {
        Assert.AreEqual(expectedHex, ColorUtility.ToHtmlStringRGB(actual), label);
        Assert.AreEqual(1f, actual.a, label + " 불투명도");
    }

    private void AssertRole(UIRole role, string fill, string edge, string text)
    {
        UIRoleColors colors = _palette.Get(role);
        AssertColor(fill, colors.Fill, $"{role} 바탕");
        AssertColor(edge, colors.Edge, $"{role} 윤곽");
        AssertColor(text, colors.Text, $"{role} 글자");
    }

    [Test]
    public void 기본값은_7_3_색_역할과_같다()
    {
        AssertRole(UIRole.Primary, "5FE08A", "24A052", "0E4F28");
        AssertRole(UIRole.Menu, "9B7BFF", "5636C4", "FFFFFF");
        AssertRole(UIRole.Back, "FFA94D", "C96A10", "5A2C00");
        AssertRole(UIRole.Reward, "FFD24D", "D08A00", "6A3D00");
        AssertRole(UIRole.Danger, "FF6B7A", "C43A4A", "FFFFFF");
        AssertRole(UIRole.Paper, "FFF4E3", "DCAE74", "5A3A1A");
        AssertRole(UIRole.Dark, "2C2656", "463D80", "FFFFFF");

        AssertColor("FFFFFF", _palette.RowFill, "목록 줄 바탕");
        AssertColor("EED6B4", _palette.RowEdge, "목록 줄 윤곽");
        AssertColor("0D0B1D", _palette.Silhouette, "도감 실루엣");
        AssertColor("3B3566", _palette.EmptyFill, "빈 칸 바탕");
        AssertColor("2A2450", _palette.EmptyEdge, "빈 칸 윤곽");
        AssertColor("B9B4CC", _palette.LockedFill, "잠긴 노드 바탕");
        AssertColor("7C7795", _palette.LockedEdge, "잠긴 노드 윤곽");
        AssertColor("2A2455", _palette.BackgroundTop, "배경 가운데 위");
        AssertColor("15122B", _palette.BackgroundBottom, "배경 바깥");
        AssertColor("1E1B3A", _palette.Eye, "눈");
    }

    [Test]
    public void 두께_색은_어두운_판만_따로_짙다()
    {
        AssertColor("0D0B1D", _palette.DepthColor(UIRole.Dark), "어두운 판 두께");
        foreach (UIRole role in new[] { UIRole.Primary, UIRole.Menu, UIRole.Back, UIRole.Reward, UIRole.Danger, UIRole.Paper })
            Assert.AreEqual(_palette.Get(role).Edge, _palette.DepthColor(role), $"{role} 두께는 윤곽과 같다");
    }

    [Test]
    public void 연결된_팔레트_에셋도_어두운_판_두께가_7_3과_같다()
    {
        AssertColor("0D0B1D", GameAssets.UIPalette.DepthColor(UIRole.Dark), "에셋의 어두운 판 두께");
    }

    [Test]
    public void 크기_시작값은_7_3과_같다()
    {
        Assert.AreEqual(10f, _palette.Outline, "윤곽");
        Assert.AreEqual(14f, _palette.DepthSmall, "두께 작은 것");
        Assert.AreEqual(20f, _palette.DepthLarge, "두께 큰 것");
        Assert.AreEqual(44f, _palette.RadiusSmall, "모서리 작은 것");
        Assert.AreEqual(72f, _palette.RadiusLarge, "모서리 큰 것");
    }

    [Test]
    public void ToneEdge는_색상을_지키고_어둡게_한다()
    {
        Color fill = new Color32(0xFF, 0x4D, 0x5E, 0xFF);
        Color.RGBToHSV(fill, out float fillHue, out float fillSaturation, out float fillValue);
        Color.RGBToHSV(UIPalette.ToneEdge(fill), out float edgeHue, out float edgeSaturation, out float edgeValue);

        // 색상은 0과 1이 이어진 고리라 가까운 쪽 거리로 잰다(이 빨강은 0.98 근처다).
        Assert.AreEqual(0f, Mathf.DeltaAngle(fillHue * 360f, edgeHue * 360f) / 360f, 0.01f, "색상");
        Assert.AreEqual(fillValue * 0.65f, edgeValue, 0.01f, "명도");
        Assert.AreEqual(Mathf.Min(1f, fillSaturation * 1.1f), edgeSaturation, 0.01f, "채도");
    }

    [Test]
    public void GameAssets에_팔레트_에셋이_연결되어_있다()
    {
        Assert.AreEqual("Assets/03.Data/UIPalette.asset", AssetDatabase.GetAssetPath(GameAssets.UIPalette));
    }
}
