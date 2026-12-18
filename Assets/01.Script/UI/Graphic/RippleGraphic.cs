using UnityEngine;
using UnityEngine.UI;

// 클릭 지점에 퍼지는 작은 원 하나(고리 + 가운데 점). 수치는 ClickRippleMath의 곡선을 진행도로 읽는다.
// 사각형 가운데가 중심이고, PixelScale은 1080×1920 기준 px을 화면 px로 바꾸는 비율이다.
[RequireComponent(typeof(CanvasRenderer))]
public class RippleGraphic : MaskableGraphic
{
    private const int Segments = 40;

    private float _progress;
    private float _pixelScale = 1f;
    private Color _ringColor = Color.white;
    private Color _edgeColor = Color.black;
    private Color _dotColor = Color.white;

    public void Setup(Color ring, Color edge, Color dot)
    {
        _ringColor = ring;
        _edgeColor = edge;
        _dotColor = dot;
        SetVerticesDirty();
    }

    public void SetProgress(float progress, float pixelScale)
    {
        _progress = Mathf.Clamp01(progress);
        _pixelScale = pixelScale;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Vector2 center = rectTransform.rect.center;
        float radius = ClickRippleMath.Radius(_progress) * _pixelScale;
        float thickness = ClickRippleMath.Thickness(_progress) * _pixelScale;
        float ringAlpha = ClickRippleMath.RingAlpha(_progress);

        if (ringAlpha > 0.001f)
        {
            // 윤곽을 먼저 깔고 그 위에 고리를 올린다.
            float extra = ClickRippleMath.ShadowExtra * _pixelScale;
            VectorShapes.AddArc(vh, center, radius, thickness + extra, 0f, 360f, Segments,
                VectorShapes.WithAlpha(_edgeColor, _edgeColor.a * ringAlpha * 0.45f));
            VectorShapes.AddArc(vh, center, radius, thickness, 0f, 360f, Segments,
                VectorShapes.WithAlpha(_ringColor, _ringColor.a * ringAlpha));
        }

        float dotAlpha = ClickRippleMath.DotAlpha(_progress);
        float dotRadius = ClickRippleMath.DotRadius(_progress) * _pixelScale;
        if (dotAlpha > 0.001f && dotRadius > 0.5f)
        {
            var outline = VectorShapes.CircleOutline(center, dotRadius, Segments);
            VectorShapes.AddPolygonFan(vh, center, outline, VectorShapes.WithAlpha(_dotColor, _dotColor.a * dotAlpha));
        }
    }
}
