using UnityEngine;
using UnityEngine.UI;

// 벡터로 그리는 별. 테두리 별 위에 조금 작은 채움 별을 겹쳐 그린다. 크기는 RectTransform의 짧은 변에 맞춘다.
[RequireComponent(typeof(CanvasRenderer))]
public class StarGraphic : MaskableGraphic
{
    [Tooltip("SetColors로 정한다. 비워 두면(투명) 보상 색 윤곽이다")]
    [SerializeField] private Color _outlineColor = Color.clear;
    [SerializeField, Range(0f, 0.3f)] private float _outlineRatio = 0.12f;
    [SerializeField, Range(0.3f, 0.7f)] private float _innerRatio = 0.48f;
    [SerializeField] private bool _highlight = true;

    public void SetColors(Color fill, Color outline)
    {
        color = fill;
        _outlineColor = outline;
        SetVerticesDirty();
    }

    // 왼쪽 위 밝은 조각. 빈 별(못 얻은 별)은 끈다.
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

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = rectTransform.rect;
        float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
        if (radius <= 0f) return;

        // 별의 무게중심이 아래로 쏠려 보이지 않도록 살짝 내린다.
        Vector2 center = rect.center + new Vector2(0f, -radius * 0.04f);

        Color outlineColor = _outlineColor.a > 0f ? _outlineColor : GameAssets.UIPalette.Get(UIRole.Reward).Edge;
        Color32 outline = outlineColor * new Color(1f, 1f, 1f, color.a);
        VectorShapes.AddPolygonFan(vh, center, VectorShapes.StarOutline(center, radius, _innerRatio, 5), outline);

        float fillRadius = radius * (1f - _outlineRatio);
        VectorShapes.AddPolygonFan(vh, center, VectorShapes.StarOutline(center, fillRadius, _innerRatio, 5), color);

        // 왼쪽 위에 밝은 하이라이트 조각을 얹어 입체감을 준다.
        if (_highlight)
        {
            Color32 shine = new Color(1f, 1f, 1f, 0.35f * color.a);
            VectorShapes.AddPolygonFan(vh, center + new Vector2(-fillRadius * 0.12f, fillRadius * 0.14f),
                VectorShapes.StarOutline(center + new Vector2(-fillRadius * 0.12f, fillRadius * 0.14f),
                    fillRadius * 0.42f, _innerRatio, 5), shine);
        }
    }
}
