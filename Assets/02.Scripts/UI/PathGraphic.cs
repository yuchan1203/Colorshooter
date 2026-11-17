using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 점 목록을 따라 일정한 폭으로 이어지는 띠를 그리는 UI 그래픽. (지도의 구부러진 길)
// 점 좌표는 이 RectTransform 영역의 "아래 가운데"를 원점으로 한다.
[RequireComponent(typeof(CanvasRenderer))]
public class PathGraphic : MaskableGraphic
{
    private Vector2[] _points = new Vector2[0];
    private float _width = 90f;

    public void SetPath(IList<Vector2> points, float width, Color pathColor)
    {
        _points = new Vector2[points.Count];
        points.CopyTo(_points, 0);
        _width = width;
        color = pathColor;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_points.Length < 2) return;

        Rect rect = rectTransform.rect;
        Vector2 origin = new Vector2(rect.center.x, rect.yMin);
        float half = _width * 0.5f;

        for (int i = 0; i < _points.Length; i++)
        {
            Vector2 previous = _points[Mathf.Max(i - 1, 0)];
            Vector2 next = _points[Mathf.Min(i + 1, _points.Length - 1)];
            Vector2 tangent = (next - previous).normalized;
            Vector2 normal = new Vector2(-tangent.y, tangent.x) * half;
            Vector2 position = origin + _points[i];

            vh.AddVert(position + normal, color, Vector4.zero);
            vh.AddVert(position - normal, color, Vector4.zero);
        }

        for (int i = 0; i < _points.Length - 1; i++)
        {
            int a = i * 2;
            vh.AddTriangle(a, a + 1, a + 2);
            vh.AddTriangle(a + 1, a + 3, a + 2);
        }
    }
}
