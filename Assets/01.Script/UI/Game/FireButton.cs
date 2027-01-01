using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// 화면 오른쪽 아래 R/G/B 발사 버튼 하나(FireButtonColumn). 여러 손가락(마우스 포함)이 각각 누를 수 있고, 누른 채 다른 버튼으로 미끄러뜨리면
// 그 버튼으로 옮겨 간다. 누르고 있는 버튼 전체의 색을 FireInput에 넘긴다.
// uGUI는 손을 뗄 때 PointerUp을 처음 누른 버튼에만 보내므로, 손을 떼면 모든 버튼에서 그 손가락을 지운다.
public class FireButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerEnterHandler, IPointerExitHandler
{
    private static readonly List<FireButton> Buttons = new List<FireButton>();

    private readonly HashSet<int> _pointers = new HashSet<int>();

    public ColorType Color { get; private set; }

    public void Init(ColorType color)
    {
        Color = color;
    }

    private void OnEnable() => Buttons.Add(this);

    private void OnDisable()
    {
        Buttons.Remove(this);
        _pointers.Clear();
        Publish();
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_pointers.Add(eventData.pointerId)) Publish();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        Release(eventData.pointerId);
    }

    // 발사 버튼에서 누른 채 들어오면(다른 버튼에서 미끄러져 오면) 이 버튼이 이어받는다.
    // 누르지 않고 지나가는 마우스, 게임 영역이나 다른 UI에서 시작한 손가락은 무시한다.
    // uGUI는 떠나는 버튼의 Exit를 먼저 보내므로 "다른 버튼이 누르고 있는지"가 아니라 처음 누른 대상으로 판단한다.
    public void OnPointerEnter(PointerEventData eventData)
    {
        GameObject pressed = eventData.pointerPress;
        if (pressed == null || pressed.GetComponent<FireButton>() == null) return;
        if (_pointers.Add(eventData.pointerId)) Publish();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_pointers.Remove(eventData.pointerId)) Publish();
    }

    private static void Release(int pointerId)
    {
        bool changed = false;
        foreach (FireButton button in Buttons) changed |= button._pointers.Remove(pointerId);
        if (changed) Publish();
    }

    // 일시정지·앱 전환처럼 손을 뗀 이벤트를 놓칠 수 있을 때 모두 뗀 것으로 본다.
    public static void ReleaseAll()
    {
        foreach (FireButton button in Buttons) button._pointers.Clear();
        Publish();
        FireInput.DiscardPresses();
    }

    private static void Publish()
    {
        ColorType mask = ColorType.None;
        foreach (FireButton button in Buttons)
        {
            if (button._pointers.Count > 0) mask |= button.Color;
        }
        FireInput.SetScreenHeld(mask);
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) ReleaseAll();
    }
}
