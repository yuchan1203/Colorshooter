using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 점 목록을 따라 일정한 폭의 띠를 그리는 UI 그래픽 (지도의 길)
// 점 좌표는 이 RectTransform 영역의 "아래 가운데"를 원점으로 한다.
// 끝부분을 길이 구간으로 흐리게 할 수 있다(깬 길이 안 깬 길 위에서 그라데이션으로 사라지게).
[RequireComponent(typeof(CanvasRenderer))]
public class PathGraphic : MaskableGraphic
{
    private Vector2[] _points = new Vector2[0];
    private float _width = 90f;
    private float _fadeFrom = float.PositiveInfinity;
    private float _fadeTo = float.PositiveInfinity;

    public void SetPath(IList<Vector2> points, float width, Color pathColor)
    {
        _points = new Vector2[points.Count];
        points.CopyTo(_points, 0);
        _width = width;
        color = pathColor;
        SetVerticesDirty();
    }

    // 시작점에서 잰 길이 from부터 to까지 불투명도를 1에서 0으로 부드럽게 줄인다. to 뒤 점은 그리지 않아도 된다.
    public void SetFade(float from, float to)
    {
        _fadeFrom = from;
        _fadeTo = Mathf.Max(from + 0.01f, to);
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_points.Length < 2) return;

        Rect rect = rectTransform.rect;
        Vector2 origin = new Vector2(rect.center.x, rect.yMin);
        float half = _width * 0.5f;
        float distance = 0f;

        for (int i = 0; i < _points.Length; i++)
        {
            if (i > 0) distance += Vector2.Distance(_points[i - 1], _points[i]);
            Color32 vertexColor = color;
            if (distance > _fadeFrom)
            {
                float fade = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(_fadeFrom, _fadeTo, distance));
                vertexColor.a = (byte)(vertexColor.a * fade);
            }

            Vector2 previous = _points[Mathf.Max(i - 1, 0)];
            Vector2 next = _points[Mathf.Min(i + 1, _points.Length - 1)];
            Vector2 tangent = (next - previous).normalized;
            Vector2 normal = new Vector2(-tangent.y, tangent.x) * half;
            Vector2 position = origin + _points[i];

            vh.AddVert(position + normal, vertexColor, Vector4.zero);
            vh.AddVert(position - normal, vertexColor, Vector4.zero);
        }

        for (int i = 0; i < _points.Length - 1; i++)
        {
            int a = i * 2;
            vh.AddTriangle(a, a + 1, a + 2);
            vh.AddTriangle(a + 1, a + 3, a + 2);
        }
    }
}
