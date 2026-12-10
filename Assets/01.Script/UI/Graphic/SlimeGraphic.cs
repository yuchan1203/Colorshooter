using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 슬라임 모양 UI(GameDesign 7.3). "누르면 앞으로 나아가는 버튼"과 "살아 있는 것"(지도 노드, 알림 방울)에만 쓴다.
// 아래가 평평한 둥근 몸에 바탕의 짙은 톤 윤곽, 바닥 쪽 음영 띠, 왼쪽 위 반사광, 발밑 그림자를 그리고 보스면 왕관을 씌운다.
// 몸은 rect에 맞춰 늘어나므로 넓은 버튼은 몸만 옆으로 늘어나고, 반사광·왕관은 몸 높이로 크기를 정한다.
// 숨쉬기(Squash)·누름(Pressed, JellyPress가 정한다)·뛰기(Lift)는 메시로 몸을 바꾸고, Content(눈, 배의 아이콘·글자)도 같은 만큼 옮긴다.
[RequireComponent(typeof(CanvasRenderer))]
public class SlimeGraphic : MaskableGraphic, ICanvasRaycastFilter, IJellyPressable
{
    // rect 안의 몸 자리. 좌우는 짧은 변 기준 여백, 아래는 그림자 자리(그림자를 끄면 FloorSpace), 위는 숨쉬기로 늘어날 자리다.
    private const float SideMargin = 0.05f;
    private const float ShadowSpace = 0.12f;
    private const float FloorSpace = 0.04f;
    private const float TopSpace = 0.04f;

    private const float PressWiden = 0.06f;    // 다 눌리면 가로 1.06배
    private const float PressFlatten = 0.1f;   // 다 눌리면 세로 0.9배
    private const float OutlineRatio = 0.08f;  // 작은 슬라임은 윤곽을 몸 크기의 이 비율까지만

    private const float ShadeAlpha = 0.45f;
    private const float ShadeHeight = 0.07f;   // 바닥 음영 띠 두께 / 몸 높이

    private const float ShineAlpha = 0.7f;
    private const float ShineHalfWidth = 0.13f;   // 반사광 타원 / 몸 높이
    private const float ShineHalfHeight = 0.07f;
    private const float ShineInset = 0.04f;       // 바탕 가장자리에서 반사광까지 / 몸 높이
    private const float ShineAt = 0.45f;          // 왼쪽 어깨 곡선에서의 자리(0 위 가운데 ~ 1 가장 넓은 곳)

    private const float ShadowAlpha = 0.35f;
    private const float ShadowHalfWidth = 0.68f;   // 몸 반폭에 대한 비율
    private const float ShadowHalfHeight = 0.084f; // 몸 높이에 대한 비율
    private const float ShadowDrop = 0.048f;       // 몸 바닥에서 그림자 가운데까지 / 몸 높이

    private const float CrownStroke = 0.065f;      // 왕관 테두리 두께 / 몸 높이

    // 왕관 꼭짓점: 몸 위 가운데가 원점이고 몸 높이가 1이다. 왼쪽 아래 → 봉우리 셋 → 오른쪽 아래. 밑변은 머리에 조금 묻힌다.
    private static readonly Vector2[] CrownShape =
    {
        new Vector2(-0.29f, -0.065f), new Vector2(-0.194f, 0.194f), new Vector2(-0.097f, 0.032f), new Vector2(0f, 0.258f),
        new Vector2(0.097f, 0.032f), new Vector2(0.194f, 0.194f), new Vector2(0.29f, -0.065f)
    };
    private static readonly int[] CrownTriangles = { 0, 1, 2, 0, 2, 4, 0, 4, 6, 2, 3, 4, 4, 5, 6 };

    [SerializeField] private UIRole _role = UIRole.Primary;
    [Tooltip("역할 색 대신 아래 두 색을 쓴다(메인 화면 배경 슬라임의 게임 색, 잠긴 노드의 회색)")]
    [SerializeField] private bool _useCustom;
    [SerializeField] private Color _customFill = Color.white;
    [SerializeField] private Color _customEdge = Color.gray;
    [Tooltip("보스 노드의 왕관. 몸 위로 rect 밖까지 나온다")]
    [SerializeField] private bool _crown;
    [Tooltip("왕관을 보상 색 대신 몸과 같은 색으로 그린다(잠긴 보스 노드의 회색 왕관)")]
    [SerializeField] private bool _crownMatchesBody;
    [Tooltip("발밑의 납작한 그림자")]
    [SerializeField] private bool _shadow = true;
    [Tooltip("몸을 따라 늘고 줄며 뛰는 자식 묶음(눈, 배의 아이콘·글자). 이 rect를 가득 채우게(앵커 0~1, 여백 0) 둔다")]
    [SerializeField] private RectTransform _content;

    private readonly List<Vector2> _fill = new List<Vector2>();
    private readonly List<Vector2> _fillSoft = new List<Vector2>();
    private readonly List<Vector2> _outer = new List<Vector2>();
    private readonly List<Vector2> _outerSoft = new List<Vector2>();
    private readonly List<Vector2> _shape = new List<Vector2>();
    private readonly List<Vector2> _shapeSoft = new List<Vector2>();

    private float _pressed;
    private Vector2 _squash = Vector2.one;
    private float _lift;

    // 정하면 SetColors로 정한 색 대신 역할 색으로 그린다.
    public UIRole Role
    {
        get => _role;
        set
        {
            _role = value;
            _useCustom = false;
            SetVerticesDirty();
        }
    }

    public bool Crown
    {
        get => _crown;
        set
        {
            _crown = value;
            SetVerticesDirty();
        }
    }

    public bool CrownMatchesBody
    {
        get => _crownMatchesBody;
        set
        {
            _crownMatchesBody = value;
            SetVerticesDirty();
        }
    }

    // 몸 자리가 바뀌므로 눈 자리는 SlimeUi.PlaceEyes로 다시 정한다.
    public bool Shadow
    {
        get => _shadow;
        set
        {
            _shadow = value;
            SetVerticesDirty();
            ApplyContent();
        }
    }

    public RectTransform Content
    {
        get => _content;
        set
        {
            if (_content == value) return;
            PlaceContent(_content, Vector2.one, 0f);
            _content = value;
            ApplyContent();
        }
    }

    // 0 = 그대로, 1 = 다 눌려 가로 1.06 × 세로 0.9로 납작해짐
    public float Pressed
    {
        get => _pressed;
        set
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(_pressed, value)) return;
            _pressed = value;
            Deformed();
        }
    }

    // 눌린 몸은 Content를 스스로 옮기므로 JellyPress가 따로 내릴 것이 없다.
    public float PressDepth => 0f;

    // 숨쉬기용 배율. 몸 바닥 가운데를 기준으로 늘고 준다.
    public Vector2 Squash
    {
        get => _squash;
        set
        {
            if (_squash == value) return;
            _squash = value;
            Deformed();
        }
    }

    // 뛰어오른 높이(px). 그림자는 땅에 남는다.
    public float Lift
    {
        get => _lift;
        set
        {
            if (Mathf.Approximately(_lift, value)) return;
            _lift = value;
            Deformed();
        }
    }

    // 몸 반지름(짧은 변의 절반 × 0.9). 메인 화면 배경 슬라임이 서로 부딪는 거리를 잴 때 쓴다.
    public float BodyRadius
    {
        get
        {
            Rect rect = rectTransform.rect;
            return Mathf.Min(rect.width, rect.height) * 0.5f * (1f - SideMargin * 2f);
        }
    }

    // 숨쉬기·누름·뛰기 전의 몸 자리(이 rect의 로컬 좌표). 눈·글자 자리를 정할 때 쓴다.
    public Rect BodyRect
    {
        get
        {
            Rect rect = rectTransform.rect;
            float margin = Mathf.Min(rect.width, rect.height) * SideMargin;
            float bottom = rect.height * (_shadow ? ShadowSpace : FloorSpace);
            return Rect.MinMaxRect(rect.xMin + margin, rect.yMin + bottom, rect.xMax - margin, rect.yMax - rect.height * TopSpace);
        }
    }

    private Vector2 DeformScale =>
        new Vector2(_squash.x * (1f + PressWiden * _pressed), _squash.y * (1f - PressFlatten * _pressed));

    // 표에 없는 색(메인 화면 배경 슬라임의 게임 색, 잠긴 노드의 회색)으로 그린다.
    public void SetColors(Color fill, Color edge)
    {
        _useCustom = true;
        _customFill = fill;
        _customEdge = edge;
        SetVerticesDirty();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        ApplyContent();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        PlaceContent(_content, Vector2.one, 0f);
    }

    protected override void OnRectTransformDimensionsChange()
    {
        base.OnRectTransformDimensionsChange();
        ApplyContent();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect body = BodyRect;
        if (body.width <= 0f || body.height <= 0f) return;

        UIPalette palette = GameAssets.UIPalette;
        Color fill;
        Color edge;
        if (_useCustom)
        {
            fill = _customFill;
            edge = _customEdge;
        }
        else
        {
            UIRoleColors colors = palette.Get(_role);
            fill = colors.Fill;
            edge = colors.Edge;
        }
        UIRoleColors crown = _crownMatchesBody ? new UIRoleColors(fill, edge, edge) : palette.Get(UIRole.Reward);
        fill *= color;
        edge *= color;

        float height = body.height;
        float feather = VectorShapes.FeatherWidth(canvas);
        float outline = Mathf.Min(palette.Outline, Mathf.Min(body.width, height) * OutlineRatio);
        float soft = Mathf.Min(feather, outline * 0.5f);
        int segments = Mathf.Clamp(Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(body.width, height)) * 4f), 24, 72);
        Vector2 pivot = new Vector2(body.center.x, body.yMin);
        Vector2 scale = DeformScale;

        if (_shadow) AddShadow(vh, body, scale.x, feather);

        // 몸: 바탕(윤곽만큼 줄인 자리) → 바탕과 윤곽 사이 흐림 → 윤곽 → 바깥 흐림.
        // 네 외곽선은 같은 모양을 크기만 달리한 것이라 점끼리 이어진다.
        Rect inner = Grow(body, -outline);
        JellyShapes.SlimeOutline(inner, segments, _fill);
        JellyShapes.SlimeOutline(Grow(inner, soft), segments, _fillSoft);
        JellyShapes.SlimeOutline(body, segments, _outer);
        JellyShapes.SlimeOutline(Grow(body, feather), segments, _outerSoft);
        Deform(_fill, pivot, scale);
        Deform(_fillSoft, pivot, scale);
        Deform(_outer, pivot, scale);
        Deform(_outerSoft, pivot, scale);

        Vector2 middle = Deform(new Vector2(body.center.x, body.yMin + height * 0.45f), pivot, scale);
        VectorShapes.AddPolygonFan(vh, middle, _fill, fill);
        VectorShapes.AddRing(vh, _fill, _fillSoft, fill, edge);
        VectorShapes.AddRing(vh, _fillSoft, _outer, edge, edge);
        VectorShapes.AddRing(vh, _outer, _outerSoft, edge, WithAlpha(edge, 0f));

        AddShade(vh, WithAlpha(edge, edge.a * ShadeAlpha), height * ShadeHeight * scale.y, feather);
        AddShine(vh, inner, height, pivot, scale, feather);
        if (_crown) AddCrown(vh, body, pivot, scale, crown, feather);
    }

    // 발밑의 납작한 그림자. 뛰어오르면 땅에 남은 채 작고 옅어진다.
    private void AddShadow(VertexHelper vh, Rect body, float scaleX, float feather)
    {
        float height = body.height;
        float rise = Mathf.Clamp01(_lift / (height * 0.12f));
        float shrink = 1f - 0.35f * rise;
        Vector2 center = new Vector2(body.center.x, body.yMin - height * ShadowDrop);
        float halfWidth = body.width * 0.5f * ShadowHalfWidth * scaleX * shrink;
        float halfHeight = height * ShadowHalfHeight * shrink;
        Color shadow = new Color(0f, 0f, 0f, ShadowAlpha * color.a * (1f - 0.3f * rise));

        JellyShapes.EllipseOutline(center, halfWidth, halfHeight, 0f, 24, _shape);
        JellyShapes.EllipseOutline(center, halfWidth + feather * 1.5f, halfHeight + feather * 1.5f, 0f, 24, _shapeSoft);
        VectorShapes.AddPolygonFan(vh, center, _shape, shadow);
        VectorShapes.AddRing(vh, _shape, _shapeSoft, shadow, WithAlpha(shadow, 0f));
    }

    // 바닥 쪽 음영 띠: 바탕의 아래 가장자리를 따라 가운데가 가장 두껍고, 옆으로 갈수록 얇아져 사라진다.
    private void AddShade(VertexHelper vh, Color shade, float thickness, float feather)
    {
        Color clear = WithAlpha(shade, 0f);
        int count = _fill.Count;
        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            float weightA = ShadeWeight(i);
            float weightB = ShadeWeight(next);
            if (weightA <= 0f && weightB <= 0f) continue;

            Vector2 a = _fill[i];
            Vector2 b = _fill[next];
            Vector2 aTop = a + Vector2.up * (thickness * weightA);
            Vector2 bTop = b + Vector2.up * (thickness * weightB);
            Vector2 aSoft = aTop + Vector2.up * (feather * Mathf.Clamp01(weightA * 4f));
            Vector2 bSoft = bTop + Vector2.up * (feather * Mathf.Clamp01(weightB * 4f));
            VectorShapes.AddQuad(vh, a, b, bTop, aTop, shade);
            JellyShapes.AddGradientQuad(vh, aTop, bTop, bSoft, aSoft, shade, clear);
        }
    }

    // 바깥 법선이 아래를 향한 정도의 제곱. 바닥은 1, 옆으로 갈수록 0이다.
    private float ShadeWeight(int index)
    {
        int count = _fill.Count;
        Vector2 tangent = _fill[(index + 1) % count] - _fill[(index - 1 + count) % count];
        // 외곽선이 반시계 방향이라 바깥 법선은 (tangent.y, -tangent.x)이고, 그 아래쪽 성분은 tangent.x / |tangent|다.
        float down = Mathf.Clamp01(tangent.x / Mathf.Max(1e-5f, tangent.magnitude));
        return down * down;
    }

    // 왼쪽 어깨 곡선 안쪽에 곡선을 따라 누운 흰 타원
    private void AddShine(VertexHelper vh, Rect inner, float height, Vector2 pivot, Vector2 scale, float feather)
    {
        float halfWidth = height * ShineHalfWidth;
        float halfHeight = height * ShineHalfHeight;
        Vector2 edgePoint = JellyShapes.SlimeShoulder(inner, ShineAt, out Vector2 normal);
        Vector2 center = edgePoint - normal * (halfHeight + height * ShineInset);
        float angle = Mathf.Atan2(normal.y, normal.x) * Mathf.Rad2Deg - 90f;
        Color shine = color;
        shine.a *= ShineAlpha;

        JellyShapes.EllipseOutline(center, halfWidth, halfHeight, angle, 20, _shape);
        JellyShapes.EllipseOutline(center, halfWidth + feather * 2f, halfHeight + feather * 2f, angle, 20, _shapeSoft);
        Deform(_shape, pivot, scale);
        Deform(_shapeSoft, pivot, scale);
        VectorShapes.AddPolygonFan(vh, Deform(center, pivot, scale), _shape, shine);
        VectorShapes.AddRing(vh, _shape, _shapeSoft, shine, WithAlpha(shine, 0f));
    }

    // 몸 위 가운데에 얹은 왕관(보상 색, 잠긴 보스는 몸과 같은 회색). 몸 높이로 크기를 정해 넓은 몸에서도 찌그러지지 않는다.
    private void AddCrown(VertexHelper vh, Rect body, Vector2 pivot, Vector2 scale, UIRoleColors colors, float feather)
    {
        float height = body.height;
        Vector2 top = new Vector2(body.center.x, body.yMax);
        _shape.Clear();
        foreach (Vector2 point in CrownShape) _shape.Add(Deform(top + point * height, pivot, scale));

        Color fill = colors.Fill * color;
        int start = vh.currentVertCount;
        foreach (Vector2 point in _shape) vh.AddVert(point, fill, Vector2.zero);
        for (int i = 0; i < CrownTriangles.Length; i += 3)
        {
            vh.AddTriangle(start + CrownTriangles[i], start + CrownTriangles[i + 1], start + CrownTriangles[i + 2]);
        }
        JellyShapes.AddStroke(vh, _shape, true, height * CrownStroke * 0.5f, feather, colors.Edge * color);
    }

    private void Deformed()
    {
        SetVerticesDirty();
        ApplyContent();
    }

    // 꺼져 있으면 Content는 제자리에 둔다.
    private void ApplyContent()
    {
        if (isActiveAndEnabled) PlaceContent(_content, DeformScale, _lift);
    }

    // Content를 몸과 같이 바닥 가운데 기준으로 늘이고 줄이고 올린다. Content는 이 rect를 가득 채운 자리가 제자리다.
    private void PlaceContent(RectTransform content, Vector2 scale, float lift)
    {
        if (content == null) return;

        Rect rect = rectTransform.rect;
        Rect body = BodyRect;
        Vector2 pivot = new Vector2(body.center.x, body.yMin);
        Vector2 rest = rect.min + Vector2.Scale(content.pivot, rect.size);
        Vector3 position = pivot + Vector2.Scale(rest - pivot, scale) + new Vector2(0f, lift);
        Vector3 localScale = new Vector3(scale.x, scale.y, 1f);
        if (content.localScale != localScale) content.localScale = localScale;
        if (content.localPosition != position) content.localPosition = position;
    }

    private Vector2 Deform(Vector2 point, Vector2 pivot, Vector2 scale)
    {
        return pivot + Vector2.Scale(point - pivot, scale) + new Vector2(0f, _lift);
    }

    private void Deform(List<Vector2> points, Vector2 pivot, Vector2 scale)
    {
        for (int i = 0; i < points.Count; i++) points[i] = Deform(points[i], pivot, scale);
    }

    // 누름은 rect에 내접한 타원 안에서 받는다(몸보다 조금 넉넉하다).
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 local))
        {
            return false;
        }

        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f) return false;
        float x = (local.x - rect.center.x) / (rect.width * 0.5f);
        float y = (local.y - rect.center.y) / (rect.height * 0.5f);
        return x * x + y * y <= 1f;
    }

    private static Rect Grow(Rect rect, float amount)
    {
        return new Rect(rect.x - amount, rect.y - amount, rect.width + amount * 2f, rect.height + amount * 2f);
    }

    private static Color WithAlpha(Color c, float alpha)
    {
        c.a = alpha;
        return c;
    }
}
