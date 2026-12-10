using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 젤리 움직임(GameDesign 7.3): 놓을 때 출렁임과 팝업 열기·닫기 곡선(JellyMotion), 누름(JellyPress)이 눌린 채 굳지 않는지.
public class JellyMotionTests
{
    private const float Tolerance = 0.001f;

    // JellyPress가 눌림을 전하는 시험용 그림
    private class FakePressable : MonoBehaviour, IJellyPressable
    {
        public float Pressed { get; set; }
        public float PressDepth => 0f;
    }

    private GameObject _object;

    [TearDown]
    public void TearDown()
    {
        if (_object != null) Object.DestroyImmediate(_object);
    }

    private JellyPress NewPress()
    {
        _object = new GameObject("JellyPressTest", typeof(RectTransform));
        _object.AddComponent<FakePressable>();
        return _object.AddComponent<JellyPress>();
    }

    private static void AssertScale(Vector2 expected, Vector2 actual, string label)
    {
        Assert.AreEqual(expected.x, actual.x, Tolerance, label + " 가로");
        Assert.AreEqual(expected.y, actual.y, Tolerance, label + " 세로");
    }

    [Test]
    public void 놓음_출렁임은_1에서_시작해_1로_끝난다()
    {
        AssertScale(Vector2.one, JellyMotion.Release(0f), "시작");
        AssertScale(Vector2.one, JellyMotion.Release(1f), "끝");
    }

    [Test]
    public void 놓음_출렁임의_키_값은_7_3과_같다()
    {
        AssertScale(new Vector2(1.13f, 0.85f), JellyMotion.Release(0.3f), "0.3");
        AssertScale(new Vector2(0.94f, 1.08f), JellyMotion.Release(0.55f), "0.55");
        AssertScale(new Vector2(1.03f, 0.98f), JellyMotion.Release(0.8f), "0.8");
    }

    [Test]
    public void 팝업_열기의_키_값은_7_3과_같다()
    {
        AssertScale(new Vector2(0.2f, 0.1f), JellyMotion.Open(0f), "0");
        AssertScale(new Vector2(1.08f, 0.92f), JellyMotion.Open(0.45f), "0.45");
        AssertScale(new Vector2(0.97f, 1.04f), JellyMotion.Open(0.7f), "0.7");
        AssertScale(Vector2.one, JellyMotion.Open(1f), "1");
    }

    [Test]
    public void 팝업_닫기는_납작하게_작아진다()
    {
        AssertScale(Vector2.one, JellyMotion.Close(0f), "시작");
        AssertScale(new Vector2(0.6f, 0.2f), JellyMotion.Close(1f), "끝");
        Assert.AreEqual(1f, JellyMotion.CloseAlpha(0.2f), Tolerance, "앞 30%는 그대로 보인다");
        Assert.AreEqual(0f, JellyMotion.CloseAlpha(1f), Tolerance, "끝나면 사라진다");
    }

    [Test]
    public void 범위_밖_p는_자른다()
    {
        AssertScale(JellyMotion.Release(0f), JellyMotion.Release(-1f), "Release(-1)");
        AssertScale(Vector2.one, JellyMotion.Open(2f), "Open(2)");
    }

    [Test]
    public void 손을_떼면_눌림이_풀린다()
    {
        JellyPress press = NewPress();
        PointerEventData pointer = new PointerEventData(null);

        press.OnPointerDown(pointer);
        Assert.IsTrue(press.IsHeld, "누르면 눌린다");
        press.OnPointerUp(pointer);
        Assert.IsFalse(press.IsHeld, "떼면 풀린다");
    }

    [Test]
    public void 밖으로_끌어도_눌림이_풀린다()
    {
        JellyPress press = NewPress();
        PointerEventData pointer = new PointerEventData(null);

        press.OnPointerDown(pointer);
        Assert.IsTrue(press.IsHeld, "누르면 눌린다");
        press.OnPointerExit(pointer);
        Assert.IsFalse(press.IsHeld, "밖으로 나가면 풀린다");
    }

    [Test]
    public void 비활성_버튼은_눌리지_않는다()
    {
        JellyPress press = NewPress();
        _object.AddComponent<Button>().interactable = false;

        press.OnPointerDown(new PointerEventData(null));
        Assert.IsFalse(press.IsHeld);
    }
}
