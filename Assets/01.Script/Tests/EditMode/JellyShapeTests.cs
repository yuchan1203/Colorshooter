using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// 톤 윤곽 판(JellyBoxGraphic)의 둥근 사각 외곽선과, 눌림에 따라 두께를 덮으며 내려가는 몸 자리.
public class JellyShapeTests
{
    private const float Tolerance = 0.001f;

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
            Assert.That(point.x >= rect.xMin - Tolerance && point.x <= rect.xMax + Tolerance
                && point.y >= rect.yMin - Tolerance && point.y <= rect.yMax + Tolerance, $"사각 밖의 점 {point}");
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
}
