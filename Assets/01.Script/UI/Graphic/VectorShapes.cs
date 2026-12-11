using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 메시로 직접 그리는 UI 도형(별, 아이콘, 메인 화면 배경 도형)이 함께 쓰는 삼각형·띠 도구.
public static class VectorShapes
{
    // 계단 현상을 줄이는 가장자리 흐림 폭. 화면에서 약 1.3px이라 캔버스 배율이 작으면 캔버스 단위로는 넓어진다.
    public static float FeatherWidth(Canvas canvas)
    {
        float scale = canvas != null ? canvas.scaleFactor : 1f;
        return Mathf.Clamp(1.3f / Mathf.Max(0.01f, scale), 0.75f, 3f);
    }

    public static void AddPolygonFan(VertexHelper vh, Vector2 center, IList<Vector2> outline, Color32 color)
    {
        AddPolygonFan(vh, center, outline, color, color);
    }

    // 가운데 점과 테두리의 색이 다른 다각형. 가운데에서 테두리로 색이 부드럽게 바뀐다.
    public static void AddPolygonFan(VertexHelper vh, Vector2 center, IList<Vector2> outline, Color32 centerColor, Color32 edgeColor)
    {
        int start = vh.currentVertCount;
        vh.AddVert(center, centerColor, Vector2.zero);
        for (int i = 0; i < outline.Count; i++) vh.AddVert(outline[i], edgeColor, Vector2.zero);

        for (int i = 0; i < outline.Count; i++)
        {
            int a = start + 1 + i;
            int b = start + 1 + (i + 1) % outline.Count;
            vh.AddTriangle(start, a, b);
        }
    }

    // 안쪽 외곽선과 바깥쪽 외곽선 사이의 띠. 두 외곽선은 점 개수가 같아야 한다.
    // 바깥쪽 알파를 0으로 두면 빛번짐이나 가장자리 흐림(계단 현상 완화)이 된다.
    public static void AddRing(VertexHelper vh, IList<Vector2> inner, IList<Vector2> outer, Color32 innerColor, Color32 outerColor)
    {
        int count = Mathf.Min(inner.Count, outer.Count);
        int start = vh.currentVertCount;
        for (int i = 0; i < count; i++)
        {
            vh.AddVert(inner[i], innerColor, Vector2.zero);
            vh.AddVert(outer[i], outerColor, Vector2.zero);
        }

        for (int i = 0; i < count; i++)
        {
            int v = start + i * 2;
            int next = start + (i + 1) % count * 2;
            vh.AddTriangle(v, next, next + 1);
            vh.AddTriangle(v, next + 1, v + 1);
        }
    }

    // into를 주면 그 목록을 비우고 다시 채운다. 매 프레임 그리는 곳에서 할당을 줄인다.
    public static List<Vector2> CircleOutline(Vector2 center, float radius, int segments, List<Vector2> into = null)
    {
        List<Vector2> outline = into ?? new List<Vector2>(segments);
        outline.Clear();
        for (int i = 0; i < segments; i++)
        {
            float angle = Mathf.PI * 2f * i / segments;
            outline.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
        }
        return outline;
    }

    // 모서리가 둥근 직사각형. 오른쪽 위 모서리부터 반시계 방향으로 모서리마다 cornerSegments칸씩 나눈다.
    // 반지름은 짧은 변의 절반까지라 크게 주면 알약·원이 된다. 점 수는 늘 (cornerSegments + 1) × 4라
    // 분할이 같으면 크기가 달라도 AddRing으로 이을 수 있다. into를 주면 그 목록을 비우고 다시 채운다.
    public static List<Vector2> RoundedRectOutline(Rect rect, float radius, int cornerSegments, List<Vector2> into = null)
    {
        radius = Mathf.Min(radius, rect.width * 0.5f, rect.height * 0.5f);
        List<Vector2> outline = into ?? new List<Vector2>((cornerSegments + 1) * 4);
        outline.Clear();
        for (int corner = 0; corner < 4; corner++)
        {
            Vector2 c = new Vector2(corner == 0 || corner == 3 ? rect.xMax - radius : rect.xMin + radius,
                corner < 2 ? rect.yMax - radius : rect.yMin + radius);
            for (int i = 0; i <= cornerSegments; i++)
            {
                float angle = (corner + (float)i / cornerSegments) * Mathf.PI * 0.5f;
                outline.Add(c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius);
            }
        }
        return outline;
    }

    // 짧은 변을 지름으로 하는 둥근 끝 막대(알약)의 외곽선. grow만큼 바깥으로 민다(음수면 안쪽).
    // 점 수는 크기와 상관없이 같아서 AddRing으로 두 외곽선을 이을 수 있다.
    public static List<Vector2> PillOutline(Vector2 center, float width, float height, float grow, int cornerSegments,
        List<Vector2> into = null)
    {
        Rect rect = new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height);
        return RoundedRectOutline(Grow(rect, grow), Mathf.Min(width, height) * 0.5f + grow, cornerSegments, into);
    }

    // 네 변을 amount만큼 바깥으로 민 사각형(음수면 안쪽)
    public static Rect Grow(Rect rect, float amount)
    {
        return new Rect(rect.x - amount, rect.y - amount, rect.width + amount * 2f, rect.height + amount * 2f);
    }

    public static Color WithAlpha(Color c, float alpha)
    {
        c.a = alpha;
        return c;
    }

    public static void AddTriangle(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color32 color)
    {
        int start = vh.currentVertCount;
        vh.AddVert(a, color, Vector2.zero);
        vh.AddVert(b, color, Vector2.zero);
        vh.AddVert(c, color, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
    }

    public static void AddQuad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
    {
        int start = vh.currentVertCount;
        vh.AddVert(a, color, Vector2.zero);
        vh.AddVert(b, color, Vector2.zero);
        vh.AddVert(c, color, Vector2.zero);
        vh.AddVert(d, color, Vector2.zero);
        vh.AddTriangle(start, start + 1, start + 2);
        vh.AddTriangle(start, start + 2, start + 3);
    }

    public static void AddRect(VertexHelper vh, Rect rect, Color32 color)
    {
        AddQuad(vh, new Vector2(rect.xMin, rect.yMin), new Vector2(rect.xMin, rect.yMax),
            new Vector2(rect.xMax, rect.yMax), new Vector2(rect.xMax, rect.yMin), color);
    }

    // 두께가 있는 원호. 각도는 도 단위, 반시계 방향.
    public static void AddArc(VertexHelper vh, Vector2 center, float radius, float thickness,
        float startDeg, float endDeg, int segments, Color32 color)
    {
        float inner = radius - thickness * 0.5f;
        float outer = radius + thickness * 0.5f;
        int start = vh.currentVertCount;

        for (int i = 0; i <= segments; i++)
        {
            float rad = Mathf.Lerp(startDeg, endDeg, (float)i / segments) * Mathf.Deg2Rad;
            Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            vh.AddVert(center + dir * inner, color, Vector2.zero);
            vh.AddVert(center + dir * outer, color, Vector2.zero);
        }

        for (int i = 0; i < segments; i++)
        {
            int v = start + i * 2;
            vh.AddTriangle(v, v + 1, v + 3);
            vh.AddTriangle(v, v + 3, v + 2);
        }
    }

    // 뾰족한 꼭짓점 points개짜리 별. 첫 꼭짓점은 위쪽.
    public static List<Vector2> StarOutline(Vector2 center, float outerRadius, float innerRatio, int points)
    {
        List<Vector2> outline = new List<Vector2>(points * 2);
        float step = Mathf.PI / points;
        for (int i = 0; i < points * 2; i++)
        {
            float r = i % 2 == 0 ? outerRadius : outerRadius * innerRatio;
            float angle = Mathf.PI * 0.5f + step * i;
            outline.Add(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r);
        }
        return outline;
    }
}
