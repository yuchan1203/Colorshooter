using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 톤 윤곽 판(GameDesign 7.3). 바탕색의 짙은 톤으로 윤곽을 두르고 아래로 같은 톤의 두께를 준 둥근 사각이다(크게 주면 알약·원).
// 어두운 판만 두께를 윤곽보다 짙은 색(UIPalette.DepthColor)으로 그린다.
// 색은 UIPalette의 역할 색이나 SetColors로 정한 색이고, Graphic.color는 전체에 곱한다(반투명 판은 알파만 낮춘다).
// 눌리면(Pressed, JellyPress가 정한다) 몸이 두께를 덮으며 내려간다. 면을 겹치지 않고 그려 반투명해도 고르게 비친다.
[RequireComponent(typeof(CanvasRenderer))]
public class JellyBoxGraphic : MaskableGraphic, IJellyPressable
{
    // 반사광 타원의 너비·높이 / 몸의 짧은 변. 큰 판에서 너무 커지지 않게 짧은 변은 HighlightMaxSide까지만 본다.
    private const float HighlightWidth = 0.18f;
    private const float HighlightHeight = 0.09f;
    private const float HighlightMaxSide = 300f;
    private const float HighlightTilt = 20f;   // 오른쪽 끝이 올라가게 기울이는 각(도)
    private const float HighlightAngle = 125f; // 왼쪽 위 모서리 호의 중심에서 반사광 쪽 방향(도)
    private const float HighlightAlpha = 0.7f;
    private const int HighlightSegments = 20;

    [SerializeField] private UIRole _role = UIRole.Primary;
    [Tooltip("큰 판: 두께와 모서리에 팔레트의 큰 값을 쓴다")]
    [SerializeField] private bool _large;
    [Tooltip("역할 색 대신 아래 두 색을 쓴다(게임 색, 목록 줄, 빈 칸)")]
    [SerializeField] private bool _useCustom;
    [SerializeField] private Color _customFill = Color.white;
    [SerializeField] private Color _customEdge = Color.gray;
    [SerializeField] private bool _highlight = true;
    [Tooltip("모서리 반지름. 0이면 팔레트 값이고, 짧은 변의 절반보다 크면 알약·원이 된다")]
    [SerializeField, Min(0f)] private float _radius;
    [Tooltip("두께 없이 납작하게 그린다(슬라이더·진행도 막대의 홈과 채움)")]
    [SerializeField] private bool _flat;
    [Tooltip("윤곽 두께(px). 0이면 팔레트 값이다. 골드 칩처럼 얇은 윤곽이 어울리는 판에만 준다(GameDesign 7.3)")]
    [SerializeField, Min(0f)] private float _outline;

    private readonly List<Vector2> _fill = new List<Vector2>();
    private readonly List<Vector2> _fillSoft = new List<Vector2>();
    private readonly List<Vector2> _body = new List<Vector2>();
    private readonly List<Vector2> _outer = new List<Vector2>();
    private readonly List<Vector2> _outerSoft = new List<Vector2>();
    private readonly List<Vector2> _shine = new List<Vector2>();
    private readonly List<Vector2> _shineSoft = new List<Vector2>();

    private float _pressed;

    // 정하면 SetColors로 정한 색 대신 역할 색으로 그린다.
    public UIRole Role
    {
        get => _role;
        set
        {
            if (_role == value && !_useCustom) return;
            _role = value;
            _useCustom = false;
            SetVerticesDirty();
        }
    }

    public bool Large
    {
        get => _large;
        set
        {
            if (_large == value) return;
            _large = value;
            SetVerticesDirty();
        }
    }

    public float Radius
    {
        get => _radius;
        set
        {
            value = Mathf.Max(0f, value);
            if (Mathf.Approximately(_radius, value)) return;
            _radius = value;
            SetVerticesDirty();
        }
    }

    public bool Highlight
    {
        get => _highlight;
        set
        {
            if (_highlight == value) return;
            _highlight = value;
            SetVerticesDirty();
        }
    }

    public bool Flat
    {
        get => _flat;
        set
        {
            if (_flat == value) return;
            _flat = value;
            SetVerticesDirty();
        }
    }

    // 0 = 그대로, 1 = 두께만큼 다 눌림
    public float Pressed
    {
        get => _pressed;
        set
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(_pressed, value)) return;
            _pressed = value;
            SetVerticesDirty();
        }
    }

    public float Depth => _flat ? 0f : _large ? GameAssets.UIPalette.DepthLarge : GameAssets.UIPalette.DepthSmall;

    // 그리는 두께이자 다 눌렸을 때 몸이 내려가는 거리. 아주 낮은 판에서도 몸이 남도록 높이의 절반까지만 쓴다.
    public float PressDepth => Mathf.Min(Depth, rectTransform.rect.height * 0.5f);

    // 표에 없는 색(게임 색, 목록 줄, 빈 칸)으로 그린다.
    public void SetColors(Color fill, Color edge)
    {
        _useCustom = true;
        _customFill = fill;
        _customEdge = edge;
        SetVerticesDirty();
    }

    // 두께를 뺀 몸 자리. 눌린 만큼(0~1) 아래로 내려가 두께를 덮고, 높이는 그대로다.
    public static Rect BodyRect(Rect rect, float depth, float pressed)
    {
        float lift = depth * (1f - Mathf.Clamp01(pressed));
        return new Rect(rect.x, rect.y + lift, rect.width, Mathf.Max(0f, rect.height - depth));
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f) return;

        UIPalette palette = GameAssets.UIPalette;
        Color fill;
        Color edge;
        Color depthColor;
        if (_useCustom)
        {
            fill = _customFill;
            edge = _customEdge;
            depthColor = _customEdge;
        }
        else
        {
            UIRoleColors colors = palette.Get(_role);
            fill = colors.Fill;
            edge = colors.Edge;
            depthColor = palette.DepthColor(_role);
        }
        fill *= color;
        edge *= color;
        depthColor *= color;

        Rect body = BodyRect(rect, PressDepth, _pressed);
        float shortSide = Mathf.Min(body.width, body.height);
        float radius = Mathf.Min(_radius > 0f ? _radius : _large ? palette.RadiusLarge : palette.RadiusSmall, shortSide * 0.5f);
        // 가는 막대는 윤곽이 바탕을 덮지 않게 짧은 변의 4분의 1까지만 쓴다.
        float outline = Mathf.Min(_outline > 0f ? _outline : palette.Outline, shortSide * 0.25f);
        float feather = VectorShapes.FeatherWidth(canvas);
        float soft = Mathf.Min(feather, outline * 0.5f);
        int segments = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(radius + feather) * 1.2f), 4, 16);

        // 바탕은 몸에서 윤곽 두께만큼 줄인 자리, 겉은 몸 위쪽과 바닥에 남은 두께를 합친 자리(안 눌리면 rect 전체)다.
        // 다섯 외곽선은 모서리 중심이 같고(겉은 아래 모서리만 두께만큼 내려감) 분할이 같아 점끼리 이어진다.
        Rect inner = VectorShapes.Grow(body, -outline);
        float innerRadius = Mathf.Max(0f, radius - outline);
        Rect silhouette = Rect.MinMaxRect(body.xMin, rect.yMin, body.xMax, body.yMax);
        VectorShapes.RoundedRectOutline(inner, innerRadius, segments, _fill);
        VectorShapes.RoundedRectOutline(VectorShapes.Grow(inner, soft), innerRadius + soft, segments, _fillSoft);
        VectorShapes.RoundedRectOutline(body, radius, segments, _body);
        VectorShapes.RoundedRectOutline(silhouette, radius, segments, _outer);
        VectorShapes.RoundedRectOutline(VectorShapes.Grow(silhouette, feather), radius + feather, segments, _outerSoft);

        // 안에서 밖으로: 바탕 → 바탕과 윤곽 사이 흐림 → 윤곽 → 두께(몸 아래로 드러난 띠) → 바깥 흐림
        VectorShapes.AddPolygonFan(vh, inner.center, _fill, fill);
        VectorShapes.AddRing(vh, _fill, _fillSoft, fill, edge);
        VectorShapes.AddRing(vh, _fillSoft, _body, edge, edge);
        VectorShapes.AddRing(vh, _body, _outer, depthColor, depthColor);

        // 바깥 흐림은 아래 모서리(두께가 드러난 곳)만 두께 색에서, 나머지는 윤곽색에서 투명으로 간다.
        bool showsDepth = body.yMin - rect.yMin > 0.01f;
        float depthBelow = silhouette.yMin + radius + 0.01f;
        int start = vh.currentVertCount;
        for (int i = 0; i < _outer.Count; i++)
        {
            Color c = showsDepth && _outer[i].y <= depthBelow ? depthColor : edge;
            vh.AddVert(_outer[i], c, Vector2.zero);
            vh.AddVert(_outerSoft[i], VectorShapes.WithAlpha(c, 0f), Vector2.zero);
        }
        for (int i = 0; i < _outer.Count; i++)
        {
            int v = start + i * 2;
            int next = start + (i + 1) % _outer.Count * 2;
            vh.AddTriangle(v, next, next + 1);
            vh.AddTriangle(v, next + 1, v + 1);
        }

        if (_highlight) AddHighlight(vh, inner, innerRadius, Mathf.Min(shortSide, HighlightMaxSide), feather);
    }

    // 왼쪽 위 모서리 호 안쪽에 오른쪽 끝이 살짝 올라간 흰 타원을 둔다. 판 밖으로 나가지 않게 모서리 반지름과 크기로 자리를 정한다.
    private void AddHighlight(VertexHelper vh, Rect inner, float innerRadius, float side, float feather)
    {
        float halfWidth = side * HighlightWidth * 0.5f;
        float halfHeight = side * HighlightHeight * 0.5f;
        float tilt = HighlightTilt * Mathf.Deg2Rad;
        float cos = Mathf.Cos(tilt);
        float sin = Mathf.Sin(tilt);
        float extentX = Mathf.Sqrt(halfWidth * cos * halfWidth * cos + halfHeight * sin * halfHeight * sin);
        float extentY = Mathf.Sqrt(halfWidth * sin * halfWidth * sin + halfHeight * cos * halfHeight * cos);
        float pad = side * 0.03f + feather;
        if (halfWidth <= 0f || inner.width < (extentX + pad) * 2f || inner.height < (extentY + pad) * 2f) return;

        // 모서리 호의 중심에서 왼쪽 위로, 타원 끝이 호 밖으로 나가지 않을 만큼만 옮긴다.
        Vector2 corner = new Vector2(inner.xMin + innerRadius, inner.yMax - innerRadius);
        float reach = Mathf.Clamp(innerRadius - halfWidth - pad, 0f, innerRadius * 0.62f);
        float angle = HighlightAngle * Mathf.Deg2Rad;
        Vector2 center = corner + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * reach;
        center.x = Mathf.Max(center.x, inner.xMin + extentX + pad);
        center.y = Mathf.Min(center.y, inner.yMax - extentY - pad);

        Color shine = color;
        shine.a *= HighlightAlpha;
        JellyShapes.EllipseOutline(center, halfWidth, halfHeight, HighlightTilt, HighlightSegments, _shine);
        JellyShapes.EllipseOutline(center, halfWidth + feather * 2f, halfHeight + feather * 2f, HighlightTilt, HighlightSegments, _shineSoft);
        VectorShapes.AddPolygonFan(vh, center, _shine, shine);
        VectorShapes.AddRing(vh, _shine, _shineSoft, shine, VectorShapes.WithAlpha(shine, 0f));
    }
}
