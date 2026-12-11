using NUnit.Framework;
using UnityEngine;

// 떠 있는 조이스틱 기울기(GameDesign 4장): 기울인 만큼 비례, 가장자리 밖은 최고, 중심 근처는 0.
public class VirtualStickTests
{
    private const float Radius = 100f;
    private const float DeadZone = 0.1f;

    [Test]
    public void 무시_범위_안은_움직이지_않는다()
    {
        Assert.AreEqual(Vector2.zero, VirtualStick.TiltOf(new Vector2(9f, 0f), Radius, DeadZone));
    }

    [Test]
    public void 가장자리에서_최고_속도다()
    {
        Assert.AreEqual(1f, VirtualStick.TiltOf(new Vector2(0f, 100f), Radius, DeadZone).magnitude, 0.0001f);
    }

    [Test]
    public void 가장자리_밖으로_밀어도_최고_속도를_넘지_않는다()
    {
        Vector2 tilt = VirtualStick.TiltOf(new Vector2(-300f, 400f), Radius, DeadZone);
        Assert.AreEqual(1f, tilt.magnitude, 0.0001f);
        Assert.AreEqual(new Vector2(-0.6f, 0.8f).x, tilt.x, 0.0001f, "방향은 민 쪽");
    }

    [Test]
    public void 중간은_기울인_만큼_비례한다()
    {
        // 무시 범위(0.1)를 뺀 0.1~1을 0~1로 펼친다: 0.55 → 0.5
        Assert.AreEqual(0.5f, VirtualStick.TiltOf(new Vector2(55f, 0f), Radius, DeadZone).x, 0.0001f);
    }

    [Test]
    public void 손잡이는_반지름까지만_나가고_떼면_멈춘다()
    {
        VirtualStick stick = new VirtualStick { Radius = Radius, DeadZone = DeadZone };
        stick.Press(new Vector2(500f, 500f));
        stick.Drag(new Vector2(800f, 500f));
        Assert.AreEqual(new Vector2(100f, 0f), stick.KnobOffset);
        Assert.AreEqual(1f, stick.Tilt.x, 0.0001f);

        stick.Release();
        Assert.IsFalse(stick.Active);
        Assert.AreEqual(Vector2.zero, stick.Tilt);
    }
}
