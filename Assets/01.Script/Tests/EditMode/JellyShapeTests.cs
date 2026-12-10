using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// 젤리 톤 UI 모양: 톤 윤곽 판(JellyBoxGraphic)의 둥근 사각과 눌린 몸 자리, 슬라임 몸 외곽선, 슬라임 숨쉬기·뛰기 곡선.
public class JellyShapeTests
{
    private const float Tolerance = 0.001f;

    private static bool Inside(Rect rect, Vector2 point)
    {
        return point.x >= rect.xMin - Tolerance && point.x <= rect.xMax + Tolerance
            && point.y >= rect.yMin - Tolerance && point.y <= rect.yMax + Tolerance;
    }

    [Test]
    public void 둥근_사각_점_수는_모서리_분할로_정해진다()
    {
        Assert.AreEqual(28, VectorShapes.RoundedRectOutline(new Rect(0, 0, 200, 100), 30, 6).Count);
    }

    [Test]
    public void 둥근_사각은_사각_안에_있다()
    {
        Rect rect = new Rect(0, 0, 200, 100);
        foreach (Vector2 point in VectorShapes.RoundedRectOutline(rect, 30, 6))
        {
            Assert.That(Inside(rect, point), $"사각 밖의 점 {point}");
        }
    }

    [Test]
    public void 반지름이_크면_알약이_된다()
    {
        List<Vector2> outline = VectorShapes.RoundedRectOutline(new Rect(0, 0, 200, 100), 999, 6);
        Assert.AreEqual(0f, outline.Min(point => point.x), Tolerance, "왼쪽 끝");
        Assert.AreEqual(100f, outline.Max(point => point.y), Tolerance, "위 끝");
        Assert.AreEqual(200f, outline.Max(point => point.x), Tolerance, "오른쪽 끝");
    }

    [Test]
    public void 눌리지_않으면_몸이_두께만큼_위에_있다()
    {
        Assert.AreEqual(new Rect(0, 14, 100, 46), JellyBoxGraphic.BodyRect(new Rect(0, 0, 100, 60), 14, 0));
    }

    [Test]
    public void 다_눌리면_몸이_바닥까지_내려간다()
    {
        Assert.AreEqual(new Rect(0, 0, 100, 46), JellyBoxGraphic.BodyRect(new Rect(0, 0, 100, 60), 14, 1));
    }

    [Test]
    public void 슬라임은_바닥이_평평하고_좌우_대칭이다()
    {
        List<Vector2> outline = JellyShapes.SlimeOutline(new Rect(0, 0, 200, 180), 48);
        float bottom = outline.Min(point => point.y);
        Assert.AreEqual(0f, bottom, Tolerance, "바닥 높이");
        Assert.GreaterOrEqual(outline.Count(point => Mathf.Abs(point.y - bottom) <= Tolerance), 2, "바닥에 닿은 점 수");
        foreach (Vector2 point in outline)
        {
            Vector2 mirror = new Vector2(200f - point.x, point.y);
            Assert.That(outline.Any(other => Vector2.Distance(other, mirror) <= 0.5f), $"{point}와 좌우 대칭인 점이 없다");
        }
    }

    [Test]
    public void 슬라임은_사각_안에_있다()
    {
        Rect rect = new Rect(10, 20, 200, 180);
        List<Vector2> outline = JellyShapes.SlimeOutline(rect, 48);
        foreach (Vector2 point in outline) Assert.That(Inside(rect, point), $"사각 밖의 점 {point}");
        Assert.AreEqual(rect.yMax, outline.Max(point => point.y), Tolerance, "위 끝");
        Assert.AreEqual(rect.xMin, outline.Min(point => point.x), Tolerance, "왼쪽 끝");
        Assert.AreEqual(rect.xMax, outline.Max(point => point.x), Tolerance, "오른쪽 끝");
    }

    [Test]
    public void 슬라임을_가로로_늘리면_점이_가로로만_늘어난다()
    {
        List<Vector2> narrow = JellyShapes.SlimeOutline(new Rect(0, 0, 200, 180), 48);
        List<Vector2> wide = JellyShapes.SlimeOutline(new Rect(0, 0, 800, 180), 48);
        Assert.AreEqual(narrow.Count, wide.Count, "점 수");
        for (int i = 0; i < narrow.Count; i++)
        {
            Assert.AreEqual(narrow[i].x * 4f, wide[i].x, Tolerance, $"{i}번 x");
            Assert.AreEqual(narrow[i].y, wide[i].y, Tolerance, $"{i}번 y");
        }
    }

    [Test]
    public void 숨쉬기는_3퍼센트_안에서_움직인다()
    {
        Assert.AreEqual(Vector2.one, SlimeIdle.BreathScale(0f));
        float largest = 0f;
        for (int i = 0; i <= 48; i++)
        {
            float t = i * 0.05f;
            Vector2 scale = SlimeIdle.BreathScale(t);
            Assert.That(scale.x >= 0.97f - 1e-5f && scale.x <= 1.03f + 1e-5f, $"t={t} 가로 {scale.x}");
            Assert.That(scale.y >= 0.97f - 1e-5f && scale.y <= 1.03f + 1e-5f, $"t={t} 세로 {scale.y}");
            Assert.That((scale.x - 1f) * (scale.y - 1f) <= 0f, $"t={t} 가로·세로가 같은 쪽으로 움직였다 {scale}");
            Assert.AreEqual(1f, scale.x * scale.y, 0.002f, $"t={t} 넓이");
            largest = Mathf.Max(largest, Mathf.Abs(scale.x - 1f));
        }
        Assert.Greater(largest, 0.025f, "숨쉬기가 거의 움직이지 않는다");
    }

    [Test]
    public void 통통_튐은_0과_1_사이다()
    {
        Assert.AreEqual(0f, SlimeIdle.HopHeight(0f), 1e-6f);
        float highest = 0f;
        for (int i = 0; i <= 110; i++)
        {
            float height = SlimeIdle.HopHeight(i * 0.01f);
            Assert.That(height >= 0f && height <= 1f, $"t={i * 0.01f} 높이 {height}");
            highest = Mathf.Max(highest, height);
        }
        Assert.Greater(highest, 0.9f, "한 번 뛸 때 끝까지 오르지 않는다");
        Assert.AreEqual(0f, SlimeIdle.HopHeight(1.1f), Tolerance);
    }
}
