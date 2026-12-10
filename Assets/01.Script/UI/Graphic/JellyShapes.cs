using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 젤리 톤 UI(슬라임 몸, 반사광, 눈, 왕관)가 함께 쓰는 외곽선과 선 도구.
public static class JellyShapes
{
    // 슬라임 몸은 단위 사각에서 정한다: 가장 넓은 곳의 높이, 평평한 바닥이 시작하는 x, 어깨·아래 모서리 곡선의 손잡이 비율.
    // 어깨 손잡이는 1/4 원(0.552)보다 조금 길게 해 위가 통통한 반원에 가깝다.
    private const float WidestHeight = 0.35f;
    private const float FootX = 0.3f;
    private const float ShoulderHandle = 0.6f;
    private const float CornerHandle = 0.55f;

    private static readonly Vector2 Top = new Vector2(0.5f, 1f);
    private static readonly Vector2 TopHandle = new Vector2(0.5f * (1f - ShoulderHandle), 1f);
    private static readonly Vector2 SideHandleUp = new Vector2(0f, WidestHeight + (1f - WidestHeight) * ShoulderHandle);
    private static readonly Vector2 Side = new Vector2(0f, WidestHeight);
    private static readonly Vector2 SideHandleDown = new Vector2(0f, WidestHeight * (1f - CornerHandle));
    private static readonly Vector2 FootHandle = new Vector2(FootX * (1f - CornerHandle), 0f);
    private static readonly Vector2 Foot = new Vector2(FootX, 0f);

    // 메시는 메인 스레드에서만 만드므로 점 목록을 돌려 쓴다.
    private static readonly List<Vector2> DotCore = new List<Vector2>();
    private static readonly List<Vector2> DotSoft = new List<Vector2>();

    // 아래가 평평한 둥근 슬라임 몸(GameDesign 7.3: 적과 같은 둥근 몸). 위는 반원에 가깝고 아래 모서리는 둥글게 말린다.
    // 단위 사각의 모양을 rect에 맞춰 늘리므로 가로로 늘리면 점도 가로로만 늘어난다. 위 가운데에서 시작해 반시계 방향이고,
    // segments가 같으면 rect가 달라도 점 수가 같아 AddRing으로 이을 수 있다. into를 주면 그 목록을 비우고 다시 채운다.
    public static List<Vector2> SlimeOutline(Rect rect, int segments, List<Vector2> into = null)
    {
        int shoulder = Mathf.Max(2, segments / 3);
        int corner = Mathf.Max(2, segments / 6);
        List<Vector2> outline = into ?? new List<Vector2>(shoulder * 2 + corner * 2 + 1);
        outline.Clear();

        // 왼쪽 절반: 위 가운데 → 왼쪽 가장 넓은 곳 → 바닥 왼쪽 끝
        for (int i = 0; i < shoulder; i++) outline.Add(Map(rect, Shoulder((float)i / shoulder)));
        for (int i = 0; i < corner; i++) outline.Add(Map(rect, Corner((float)i / corner)));
        outline.Add(Map(rect, Foot));

        // 오른쪽 절반은 왼쪽을 뒤집어 거꾸로: 바닥 오른쪽 끝 → 오른쪽 가장 넓은 곳 → 위 가운데 바로 앞
        for (int i = 0; i < corner; i++) outline.Add(Map(rect, Mirror(Corner(1f - (float)i / corner))));
        for (int i = 0; i < shoulder; i++) outline.Add(Map(rect, Mirror(Shoulder(1f - (float)i / shoulder))));
        return outline;
    }

    // 왼쪽 어깨(t 0 = 위 가운데, 1 = 왼쪽 가장 넓은 곳) 곡선 위의 점과 바깥쪽 법선. 반사광 자리를 정할 때 쓴다.
    public static Vector2 SlimeShoulder(Rect rect, float t, out Vector2 normal)
    {
        t = Mathf.Clamp01(t);
        float u = 1f - t;
        Vector2 slope = 3f * u * u * (TopHandle - Top) + 6f * u * t * (SideHandleUp - TopHandle) + 3f * t * t * (Side - SideHandleUp);
        Vector2 tangent = new Vector2(slope.x * rect.width, slope.y * rect.height);
        normal = new Vector2(tangent.y, -tangent.x).normalized;
        return Map(rect, Shoulder(t));
    }

    // angle(도)만큼 반시계 방향으로 돌린 타원
    public static List<Vector2> EllipseOutline(Vector2 center, float halfWidth, float halfHeight, float angle, int segments,
        List<Vector2> into = null)
    {
        List<Vector2> outline = into ?? new List<Vector2>(segments);
        outline.Clear();
        float rad = angle * Mathf.Deg2Rad;
        float cos = Mathf.Cos(rad);
        float sin = Mathf.Sin(rad);
        for (int i = 0; i < segments; i++)
        {
            float a = Mathf.PI * 2f * i / segments;
            float x = Mathf.Cos(a) * halfWidth;
            float y = Mathf.Sin(a) * halfHeight;
            outline.Add(center + new Vector2(x * cos - y * sin, x * sin + y * cos));
        }
        return outline;
    }

    // 점들을 잇는 둥근 이음·둥근 끝 선(왕관 테두리, 웃는 눈). 마디마다 원을 두고 양쪽 가장자리를 흐린다.
    public static void AddStroke(VertexHelper vh, IList<Vector2> points, bool closed, float halfWidth, float feather, Color color)
    {
        int count = points.Count;
        if (count < 2 || halfWidth <= 0f) return;

        Color clear = color;
        clear.a = 0f;
        int segmentCount = closed ? count : count - 1;
        for (int i = 0; i < segmentCount; i++)
        {
            Vector2 a = points[i];
            Vector2 b = points[(i + 1) % count];
            Vector2 direction = b - a;
            if (direction.sqrMagnitude < 1e-8f) continue;

            Vector2 normal = new Vector2(-direction.y, direction.x).normalized;
            Vector2 core = normal * halfWidth;
            Vector2 soft = normal * (halfWidth + feather);
            VectorShapes.AddQuad(vh, a + core, b + core, b - core, a - core, color);
            AddGradientQuad(vh, a + core, b + core, b + soft, a + soft, color, clear);
            AddGradientQuad(vh, a - core, b - core, b - soft, a - soft, color, clear);
        }
        for (int i = 0; i < count; i++) AddDot(vh, points[i], halfWidth, feather, color);
    }

    // 가장자리를 흐린 둥근 점
    public static void AddDot(VertexHelper vh, Vector2 center, float radius, float feather, Color color)
    {
        int segments = Mathf.Clamp(Mathf.CeilToInt(radius * 1.5f), 8, 24);
        VectorShapes.CircleOutline(center, radius, segments, DotCore);
        VectorShapes.CircleOutline(center, radius + feather, segments, DotSoft);
        Color clear = color;
        clear.a = 0f;
        VectorShapes.AddPolygonFan(vh, center, DotCore, color);
        VectorShapes.AddRing(vh, DotCore, DotSoft, color, clear);
    }

    // a·b 쪽은 near, c·d 쪽은 far 색인 사각형(흐림 띠)
    public static void AddGradientQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 near, Color32 far)
    {
        int start = vh.currentVertCount;
        vh.AddVert(a, near, Vector2.zero);
        vh.AddVert(b, near, Vector2.zero);
        vh.AddVert(c, far, Vector2.zero);
        vh.AddVert(d, far, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }

    private static Vector2 Shoulder(float t) => Bezier(Top, TopHandle, SideHandleUp, Side, t);

    private static Vector2 Corner(float t) => Bezier(Side, SideHandleDown, FootHandle, Foot, t);

    private static Vector2 Bezier(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float t)
    {
        float u = 1f - t;
        return u * u * u * a + 3f * u * u * t * b + 3f * u * t * t * c + t * t * t * d;
    }

    private static Vector2 Mirror(Vector2 point) => new Vector2(1f - point.x, point.y);

    private static Vector2 Map(Rect rect, Vector2 unit) =>
        new Vector2(rect.xMin + unit.x * rect.width, rect.yMin + unit.y * rect.height);
}
