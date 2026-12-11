using UnityEngine;

// 조이스틱 그림(GameDesign 4장·7.3): 반투명한 어두운 원 바탕 위에 흰 젤리 손잡이. 게임 중 스틱(JoystickView)과
// 1번 스테이지 조작 안내(ControlGuide)가 같이 쓴다. 입력은 받지 않는다(게임 영역 누름을 가로채지 않게).
public class JoystickArt : MonoBehaviour
{
    private const float BaseAlpha = 0.45f;
    private const float KnobAlpha = 0.92f;
    private const float KnobRatio = 0.46f;   // 손잡이 지름 / 바탕 지름

    private RectTransform _rect;
    private JellyBoxGraphic _base;
    private JellyBoxGraphic _knob;
    private float _alpha = 1f;
    private float _radius = -1f;

    public RectTransform Rect => _rect;

    public static JoystickArt Create(Transform parent, string name)
    {
        JoystickArt art = MapUi.New<JoystickArt>(name, parent);
        art.Build();
        return art;
    }

    private void Build()
    {
        _rect = (RectTransform)transform;
        _rect.anchorMin = _rect.anchorMax = new Vector2(0.5f, 0.5f);
        _rect.pivot = new Vector2(0.5f, 0.5f);

        _base = JellyStyle.Box(_rect, "Base", UIRole.Dark);
        _base.Flat = true;
        _base.Highlight = false;
        _base.raycastTarget = false;
        _base.rectTransform.anchorMin = _base.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);

        _knob = JellyStyle.Box(_rect, "Knob", UIRole.Paper);
        _knob.raycastTarget = false;
        _knob.rectTransform.anchorMin = _knob.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        SetRadius(130f);
        SetAlpha(1f);
    }

    // 바탕 원의 반지름(캔버스 단위).
    public void SetRadius(float radius)
    {
        if (Mathf.Approximately(_radius, radius)) return;
        _radius = radius;
        float baseSize = radius * 2f;
        float knobSize = baseSize * KnobRatio;
        _base.rectTransform.sizeDelta = new Vector2(baseSize, baseSize);
        _base.Radius = radius;
        _knob.rectTransform.sizeDelta = new Vector2(knobSize, knobSize + _knob.Depth);
        _knob.Radius = knobSize * 0.5f;
    }

    // 손잡이 자리(바탕 중심 기준, 캔버스 단위). 두께만큼 아래로 내려 몸 가운데가 그 자리에 오게 한다.
    public void SetKnob(Vector2 offset)
    {
        _knob.rectTransform.anchoredPosition = offset - new Vector2(0f, _knob.Depth * 0.5f);
    }

    public void SetAlpha(float alpha)
    {
        _alpha = Mathf.Clamp01(alpha);
        _base.color = new Color(1f, 1f, 1f, BaseAlpha * _alpha);
        _knob.color = new Color(1f, 1f, 1f, KnobAlpha * _alpha);
    }
}
