using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 메시로 직접 그리는 UI 도형(별, 아이콘)이 함께 쓰는 삼각형·띠 도구.
public static class VectorShapes
{
    public static void AddPolygonFan(VertexHelper vh, Vector2 center, IList<Vector2> outline, Color32 color)
    {
        int start = vh.currentVertCount;
        vh.AddVert(center, color, Vector2.zero);
        for (int i = 0; i < outline.Count; i++) vh.AddVert(outline[i], color, Vector2.zero);

        for (int i = 0; i < outline.Count; i++)
        {
            int a = start + 1 + i;
            int b = start + 1 + (i + 1) % outline.Count;
            vh.AddTriangle(start, a, b);
        }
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
