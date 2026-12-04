using UnityEngine;
using UnityEngine.UI;

// 남은 비율만큼 줄어드는 고리. 12시에서 시작해 시계 방향으로 남은 부분을 그리고, 빈 부분은 옅은 바탕 고리로 둔다.
// HUD 아이템 효과 칩의 남은 시간 표시에 쓴다.
[RequireComponent(typeof(CanvasRenderer))]
public class RingGraphic : MaskableGraphic
{
    [SerializeField] private float _thickness = 8f;
    [SerializeField] private Color _trackColor = new Color(1f, 1f, 1f, 0.15f);
    [SerializeField, Range(0f, 1f)] private float _fill = 1f;

    public float Fill
    {
        get => _fill;
        set
        {
            value = Mathf.Clamp01(value);
            if (Mathf.Approximately(value, _fill)) return;
            _fill = value;
            SetVerticesDirty();
        }
    }

    public float Thickness
    {
        get => _thickness;
        set
        {
            _thickness = value;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = rectTransform.rect;
        float radius = Mathf.Min(rect.width, rect.height) * 0.5f - _thickness * 0.5f;
        if (radius <= 0f) return;

        Vector2 center = rect.center;
        if (_fill < 1f)
        {
            VectorShapes.AddArc(vh, center, radius, _thickness, 90f, 90f + 360f * (1f - _fill), 48, _trackColor);
        }
        if (_fill > 0f)
        {
            int segments = Mathf.Max(2, Mathf.CeilToInt(48 * _fill));
            VectorShapes.AddArc(vh, center, radius, _thickness, 90f - 360f * _fill, 90f, segments, color);
        }
    }
}
