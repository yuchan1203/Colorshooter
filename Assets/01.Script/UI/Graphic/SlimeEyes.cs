using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 슬라임 눈 모양. 숫자로 저장되므로 새 값은 맨 뒤에만 더한다.
public enum SlimeEyeStyle
{
    Open,   // 뜬 눈. 깜빡인다
    Happy,  // 웃는 눈(^ ^)
    Closed  // 감은 눈. 잠긴 노드가 잔다
}

// 슬라임의 짙은 눈 두 개(GameDesign 7.3). 크기와 사이는 px로 정해 몸을 옆으로 늘려도 눈은 둥글다. rect 가운데에 나란히 그린다.
// 몸을 따라 움직이도록 SlimeGraphic.Content 아래에 둔다.
[RequireComponent(typeof(CanvasRenderer))]
public class SlimeEyes : MaskableGraphic
{
    // 눈 지름을 1로 본 모양 값(시안). 감은 눈은 둥근 끝 선, 웃는 눈은 위로 볼록한 둥근 끝 곡선이다.
    private const float LineWidth = 1.58f;
    private const float LineThickness = 0.42f;
    private const int SmileSegments = 8;
    private static readonly Vector2 SmileStart = new Vector2(-0.577f, -0.192f);
    private static readonly Vector2 SmileHandle = new Vector2(0f, 0.577f);
    private static readonly Vector2 SmileEnd = new Vector2(0.577f, -0.192f);

    [SerializeField] private SlimeEyeStyle _style = SlimeEyeStyle.Open;
    [Tooltip("눈 하나의 지름(px)")]
    [SerializeField, Min(0f)] private float _eyeSize = 12f;
    [Tooltip("두 눈 사이(가장자리 사이, px)")]
    [SerializeField, Min(0f)] private float _gap = 19f;

    private readonly List<Vector2> _core = new List<Vector2>();
    private readonly List<Vector2> _soft = new List<Vector2>();
    private float _blink;

    public SlimeEyeStyle Style
    {
        get => _style;
        set
        {
            if (_style == value) return;
            _style = value;
            SetVerticesDirty();
        }
    }

    public float EyeSize
    {
        get => _eyeSize;
        set
        {
            _eyeSize = Mathf.Max(0f, value);
            SetVerticesDirty();
        }
    }

    public float Gap
    {
        get => _gap;
        set
        {
            _gap = Mathf.Max(0f, value);
            SetVerticesDirty();
        }
    }

    // 0 = 뜸, 1 = 감은 선. 뜬 눈(Open)에만 보인다.
    public float Blink
    {
        get => _blink;
        set
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(_blink, value)) return;
            _blink = value;
            if (_style == SlimeEyeStyle.Open) SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_eyeSize <= 0f) return;

        Color eye = GameAssets.UIPalette.Eye * color;
        float feather = VectorShapes.FeatherWidth(canvas);
        Vector2 center = rectTransform.rect.center;
        float offset = (_eyeSize + _gap) * 0.5f;
        AddEye(vh, center + new Vector2(-offset, 0f), eye, feather);
        AddEye(vh, center + new Vector2(offset, 0f), eye, feather);
    }

    private void AddEye(VertexHelper vh, Vector2 center, Color eye, float feather)
    {
        if (_style == SlimeEyeStyle.Happy)
        {
            _core.Clear();
            for (int i = 0; i <= SmileSegments; i++) _core.Add(center + Smile((float)i / SmileSegments) * _eyeSize);
            JellyShapes.AddStroke(vh, _core, false, _eyeSize * LineThickness * 0.5f, feather, eye);
            return;
        }

        // 뜬 눈은 원이고, 깜빡이거나 감으면 끝이 둥근 가로 막대가 된다.
        float closed = _style == SlimeEyeStyle.Closed ? 1f : _blink;
        float width = Mathf.Lerp(1f, LineWidth, closed) * _eyeSize;
        float height = Mathf.Lerp(1f, LineThickness, closed) * _eyeSize;
        Rect rect = new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height);
        Rect softRect = new Rect(rect.x - feather, rect.y - feather, rect.width + feather * 2f, rect.height + feather * 2f);
        VectorShapes.RoundedRectOutline(rect, height, 6, _core);
        VectorShapes.RoundedRectOutline(softRect, height + feather, 6, _soft);
        Color clear = eye;
        clear.a = 0f;
        VectorShapes.AddPolygonFan(vh, center, _core, eye);
        VectorShapes.AddRing(vh, _core, _soft, eye, clear);
    }

    private static Vector2 Smile(float t)
    {
        float u = 1f - t;
        return u * u * SmileStart + 2f * u * t * SmileHandle + t * t * SmileEnd;
    }
}
