using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 스크롤 목록 안에 두는 슬라이더. 기본 Slider는 누르는 순간 값이 튀고 세로 끌기도 가로채서, 그 위에서는 목록이 스크롤되지 않는다.
// 끌기 문턱을 넘은 뒤 처음 움직인 방향으로 나눠, 세로면 끌기를 부모 ScrollRect에 넘기고 가로면 값을 바꾼다.
// 방향이 정해지기 전에는 값이 바뀌지 않고, 짧게 탭하면 그 자리로 값이 옮겨 간다.
public class ScrollAwareSlider : Slider, IBeginDragHandler, IEndDragHandler, IPointerClickHandler
{
    private ScrollRect _scroll;
    private bool _scrolling;
    private bool _sliding;

    // 사용자가 값을 바꾸는 조작(가로 끌기, 탭)을 끝냈을 때. 저장 시점으로 쓴다.
    public event Action Released;

    private ScrollRect Scroll
    {
        get
        {
            if (_scroll == null && transform.parent != null) _scroll = transform.parent.GetComponentInParent<ScrollRect>();
            return _scroll;
        }
    }

    // 값은 방향이 정해진 뒤(OnBeginDrag)나 탭(OnPointerClick)에서 바꾼다.
    public override void OnPointerDown(PointerEventData eventData)
    {
    }

    public override void OnInitializePotentialDrag(PointerEventData eventData)
    {
        // 기본 Slider는 끌기 문턱을 꺼서 바로 끌기를 시작한다. 방향을 보려면 문턱이 있어야 한다.
        eventData.useDragThreshold = true;
        if (Scroll != null) Scroll.OnInitializePotentialDrag(eventData);
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        Vector2 moved = eventData.position - eventData.pressPosition;
        if (Scroll != null && Mathf.Abs(moved.y) > Mathf.Abs(moved.x))
        {
            _scrolling = true;
            Scroll.OnBeginDrag(eventData);
            return;
        }

        if (!IsActive() || !IsInteractable() || eventData.button != PointerEventData.InputButton.Left) return;

        // 손잡이를 잡았으면 잡은 자리를 유지하고, 아니면 손가락 위치로 옮긴다.
        _sliding = true;
        base.OnPointerDown(eventData);
    }

    public override void OnDrag(PointerEventData eventData)
    {
        if (_scrolling) Scroll.OnDrag(eventData);
        else if (_sliding) base.OnDrag(eventData);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        bool slid = _sliding;
        if (_scrolling) Scroll.OnEndDrag(eventData);
        _scrolling = false;
        _sliding = false;
        if (slid) Released?.Invoke();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        // 끌기 뒤의 클릭은 무시한다(끌기를 놓은 자리가 슬라이더 위면 클릭도 온다).
        if (eventData.dragging || eventData.button != PointerEventData.InputButton.Left) return;
        if (!IsActive() || !IsInteractable()) return;

        // 손을 뗀 뒤라 누른 상태가 남지 않도록 바로 뗀 것으로 돌린다.
        base.OnPointerDown(eventData);
        base.OnPointerUp(eventData);
        Released?.Invoke();
    }

    protected override void OnDisable()
    {
        _scrolling = false;
        _sliding = false;
        base.OnDisable();
    }
}
