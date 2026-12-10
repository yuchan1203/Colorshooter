using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 켜기/끄기 토글 스위치. 이 컴포넌트가 붙은 영역(환경설정에서는 줄 전체) 아무 데나 누르거나, 선택된 상태에서 Enter·Space로 바뀐다.
// 사용자가 바꾸면 클릭음을 내고, 손잡이가 0.15초 동안 미끄러진 뒤 끝에서 살짝 눌렸다 펴지고, ValueChanged를 알린다.
// 코드로 넣는 값(SetIsOn)은 연출 없이 바로 맞춘다. 끌기는 부모 ScrollRect가 받으므로 목록을 스크롤하려고 끌면 바뀌지 않는다.
public class ToggleSwitch : Selectable, IPointerClickHandler, ISubmitHandler
{
    private const float SlideDuration = 0.15f;
    private const float SettleDuration = 0.1f;
    private const float SlideStretch = 0.22f;
    private const float SettleSquash = 0.1f;
    private const float PressTime = 0.08f;
    // 클릭음을 켤 때 조금 높게(+2반음), 끌 때 조금 낮게(-2반음) 낸다.
    private const float OnPitch = 1.12f;
    private const float OffPitch = 0.89f;

    [SerializeField] private SwitchGraphic _graphic;
    [SerializeField] private bool _isOn;

    private float _animTime = -1f;   // 0 이상이면 연출 중
    private float _from;
    private float _press;
    private bool _pressed;

    public event Action<bool> ValueChanged;

    public bool IsOn => _isOn;

    public SwitchGraphic Graphic
    {
        get => _graphic;
        set
        {
            _graphic = value;
            Snap();
        }
    }

    // 코드로 값을 넣는다. 값이 같으면 진행 중인 연출을 건드리지 않는다.
    public void SetIsOn(bool value, bool notify)
    {
        if (_isOn == value) return;
        _isOn = value;
        Snap();
        if (notify) ValueChanged?.Invoke(value);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        Flip();
    }

    public void OnSubmit(BaseEventData eventData) => Flip();

    private void Flip()
    {
        if (!IsActive() || !IsInteractable()) return;

        _isOn = !_isOn;
        _from = _graphic != null ? _graphic.Progress : (_isOn ? 0f : 1f);
        _animTime = 0f;
        UiAudio.Play(SfxId.UiClick, _isOn ? OnPitch : OffPitch);
        ValueChanged?.Invoke(_isOn);
    }

    private void Update()
    {
        if (_graphic == null) return;

        float dt = Time.unscaledDeltaTime;
        _press = Mathf.MoveTowards(_press, _pressed ? 1f : 0f, dt / PressTime);
        _graphic.Press = _press;

        if (_animTime < 0f) return;

        _animTime += dt;
        float target = _isOn ? 1f : 0f;
        if (_animTime < SlideDuration)
        {
            float p = _animTime / SlideDuration;
            float eased = 1f - (1f - p) * (1f - p) * (1f - p);
            _graphic.Progress = Mathf.Lerp(_from, target, eased);
            _graphic.Stretch = Mathf.Sin(p * Mathf.PI) * SlideStretch;
        }
        else if (_animTime < SlideDuration + SettleDuration)
        {
            float q = (_animTime - SlideDuration) / SettleDuration;
            _graphic.Progress = target;
            _graphic.Stretch = -Mathf.Sin(q * Mathf.PI) * SettleSquash;
        }
        else
        {
            Snap();
        }
    }

    private void Snap()
    {
        _animTime = -1f;
        if (_graphic == null) return;
        _graphic.Progress = _isOn ? 1f : 0f;
        _graphic.Stretch = 0f;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        Snap();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        _pressed = false;
        _press = 0f;
        if (_graphic != null) _graphic.Press = 0f;
        Snap();
    }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant);
        _pressed = state == SelectionState.Pressed;
        if (_graphic != null) _graphic.Dimmed = state == SelectionState.Disabled;
    }
}
