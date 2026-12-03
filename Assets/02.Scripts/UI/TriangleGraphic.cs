using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 꼭짓점이 RectTransform 오른쪽 가운데를 가리키는 삼각형. 스테이지 정보 카드의 꼬리로 쓴다(왼쪽을 가리키려면 x 배율을 -1로 둔다).
// 가장자리를 1px 남짓 흐리게 해 계단 현상을 줄인다.
[RequireComponent(typeof(CanvasRenderer))]
public class TriangleGraphic : MaskableGraphic
{
    private readonly List<Vector2> _inner = new List<Vector2>(3);
    private readonly List<Vector2> _outer = new List<Vector2>(3);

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

        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f) return;

        Vector2 a = new Vector2(rect.xMin, rect.yMax);
        Vector2 b = new Vector2(rect.xMax, rect.center.y);
        Vector2 c = new Vector2(rect.xMin, rect.yMin);

        // 내심을 중심으로 키우면 세 변이 모두 같은 거리만큼 바깥으로 밀린다. 그 띠를 투명하게 흐린다.
        float la = Vector2.Distance(b, c);
        float lb = Vector2.Distance(c, a);
        float lc = Vector2.Distance(a, b);
        float perimeter = la + lb + lc;
        Vector2 incenter = (a * la + b * lb + c * lc) / perimeter;
        float area = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (c.x - a.x) * (b.y - a.y)) * 0.5f;
        float inradius = area / (perimeter * 0.5f);
        float grow = (inradius + FeatherWidth) / inradius;

        _inner.Clear();
        _inner.Add(a);
        _inner.Add(b);
        _inner.Add(c);
        _outer.Clear();
        foreach (Vector2 point in _inner) _outer.Add(incenter + (point - incenter) * grow);

        Color32 fill = color;
        VectorShapes.AddPolygonFan(vh, incenter, _inner, fill);
        VectorShapes.AddRing(vh, _inner, _outer, fill, new Color(color.r, color.g, color.b, 0f));
    }
}
