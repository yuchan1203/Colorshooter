using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 벡터로 그리는 색 도형. 원은 왼쪽 위가 밝은 구슬, 마름모는 면이 나뉜 보석 모양이다.
// 몸통 둘레에 옅은 빛번짐을 두고, 가장자리를 1px 남짓 흐리게 해 계단 현상을 줄인다.
// 크기는 RectTransform 짧은 변 기준이다. 터치는 짧은 변을 지름으로 하는 원 안에서 받아 몸통보다 조금 넉넉하다.
[RequireComponent(typeof(CanvasRenderer))]
public class ShapeGraphic : MaskableGraphic, ICanvasRaycastFilter
{
    public enum Shape
    {
        Circle,
        Diamond
    }

    private const float BodyRatio = 0.72f;   // 몸통 반지름 / 짧은 변의 절반
    private const float GlowRatio = 0.45f;   // 빛번짐 두께 / 몸통 반지름
    private const int CircleSegments = 48;
    private static readonly float Sqrt2 = Mathf.Sqrt(2f);

    [SerializeField] private Shape _shape = Shape.Circle;
    [SerializeField, Range(0f, 1f)] private float _glowAlpha = 0.3f;

    public Shape ShapeType
    {
        get => _shape;
        set
        {
            if (_shape == value) return;
            _shape = value;
            SetVerticesDirty();
        }
    }

    public float BodyRadius => HalfSize * BodyRatio;

    // 빛번짐까지 포함해 눈에 보이는 반지름(크기 배율 1 기준)
    public float VisualRadius => BodyRadius * (1f + GlowRatio) + FeatherWidth;

    private float HalfSize
    {
        get
        {
            Rect rect = rectTransform.rect;
            return Mathf.Min(rect.width, rect.height) * 0.5f;
        }
    }

    // 화면에서 약 1.3px. 캔버스 배율이 작으면 캔버스 단위로는 넓어진다.
    private float FeatherWidth
    {
        get
        {
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            return Mathf.Clamp(1.3f / Mathf.Max(0.01f, scale), 0.75f, 3f);
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        float radius = BodyRadius;
        if (radius <= 0f) return;

        Vector2 c = rectTransform.rect.center;
        float feather = FeatherWidth;
        Color body = color;
        Color32 rim = Shade(body, -0.12f);
        Color32 glow = WithAlpha(body, body.a * _glowAlpha);
        Color32 clear = WithAlpha(body, 0f);

        // 바깥부터: 빛번짐 → 가장자리 흐림 → 몸통 → 하이라이트
        VectorShapes.AddRing(vh, Outline(c, radius, feather), Outline(c, radius, feather + radius * GlowRatio), glow, clear);
        VectorShapes.AddRing(vh, Outline(c, radius, 0f), Outline(c, radius, feather), rim, glow);

        if (_shape == Shape.Circle) AddOrb(vh, c, radius, body, rim, feather);
        else AddGem(vh, c, radius, body);
    }

    // 몸통 외곽선을 offset만큼 밖으로 민 외곽선. 마름모는 변을 offset만큼 밀면 꼭짓점이 √2배 멀어진다.
    private List<Vector2> Outline(Vector2 center, float radius, float offset)
    {
        return _shape == Shape.Circle
            ? VectorShapes.CircleOutline(center, radius + offset, CircleSegments)
            : VectorShapes.DiamondOutline(center, radius + offset * Sqrt2);
    }

    // 원: 빛을 받는 왼쪽 위가 밝고 테두리로 갈수록 진해지는 구슬, 동그란 하이라이트
    private static void AddOrb(VertexHelper vh, Vector2 c, float radius, Color body, Color32 rim, float feather)
    {
        Vector2 lit = c + new Vector2(-0.28f, 0.3f) * radius;
        VectorShapes.AddPolygonFan(vh, lit, VectorShapes.CircleOutline(c, radius, CircleSegments), Shade(body, 0.45f), rim);

        Vector2 hc = c + new Vector2(-0.33f, 0.36f) * radius;
        float hr = radius * 0.2f;
        Color32 shine = new Color(1f, 1f, 1f, 0.65f * body.a);
        Color32 shineClear = new Color(1f, 1f, 1f, 0f);
        List<Vector2> highlight = VectorShapes.CircleOutline(hc, hr, 20);
        VectorShapes.AddPolygonFan(vh, hc, highlight, shine);
        VectorShapes.AddRing(vh, highlight, VectorShapes.CircleOutline(hc, hr + feather * 2f, 20), shine, shineClear);
    }

    // 마름모: 가운데 평평한 면과 빛 방향(왼쪽 위)에 따라 밝기가 다른 네 면, 반짝이
    private static void AddGem(VertexHelper vh, Vector2 c, float radius, Color body)
    {
        List<Vector2> outer = VectorShapes.DiamondOutline(c, radius);
        Vector2 tableCenter = c + new Vector2(-0.05f, 0.05f) * radius;
        List<Vector2> table = VectorShapes.DiamondOutline(tableCenter, radius * 0.46f);

        // i번 면은 outer[i]~outer[i+1] 사이: 오른쪽 위, 오른쪽 아래, 왼쪽 아래, 왼쪽 위
        float[] facetShade = { 0.18f, -0.25f, -0.06f, 0.45f };
        for (int i = 0; i < 4; i++)
        {
            int next = (i + 1) % 4;
            VectorShapes.AddQuad(vh, outer[i], outer[next], table[next], table[i], Shade(body, facetShade[i]));
        }
        VectorShapes.AddPolygonFan(vh, tableCenter, table, Shade(body, 0.3f));

        Vector2 sparkle = c + new Vector2(-0.38f, 0.3f) * radius;
        Color32 white = new Color(1f, 1f, 1f, 0.85f * body.a);
        VectorShapes.AddPolygonFan(vh, sparkle, VectorShapes.StarOutline(sparkle, radius * 0.18f, 0.28f, 4), white);
    }

    // amount가 양수면 흰색, 음수면 검은색 쪽으로 섞는다. 알파는 그대로 둔다.
    private static Color32 Shade(Color c, float amount)
    {
        Color shaded = amount >= 0f ? Color.Lerp(c, Color.white, amount) : Color.Lerp(c, Color.black, -amount);
        shaded.a = c.a;
        return shaded;
    }

    private static Color32 WithAlpha(Color c, float alpha)
    {
        c.a = alpha;
        return c;
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out Vector2 local))
        {
            return false;
        }

        float half = HalfSize;
        return (local - rectTransform.rect.center).sqrMagnitude <= half * half;
    }
}
