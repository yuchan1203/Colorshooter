using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 십자 반짝이: 가늘고 긴 꼭짓점 4개와 가운데 둥근 빛. 가운데가 가장 밝고 꼭짓점 끝으로 갈수록 투명해져 빛이 스치는 것처럼 보인다.
// 스테이지 지도의 얻은 별 위에 StarTwinkle이 잠깐씩 띄운다. 크기는 RectTransform의 짧은 변에 맞춘다.
[RequireComponent(typeof(CanvasRenderer))]
public class GlintGraphic : MaskableGraphic
{
    private const float InnerRatio = 0.14f;   // 꼭짓점 사이 오목한 곳의 반지름 비율
    private const float BodyAlpha = 0.85f;    // 오목한 곳의 불투명도
    private const float CoreRatio = 0.3f;     // 가운데 둥근 빛의 반지름 비율
    private const int CoreSegments = 16;

    private readonly List<Vector2> _core = new List<Vector2>(CoreSegments);

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = rectTransform.rect;
        float radius = Mathf.Min(rect.width, rect.height) * 0.5f;
        if (radius <= 0f) return;

        Vector2 center = rect.center;
        Color32 bright = color;
        Color32 body = new Color(color.r, color.g, color.b, color.a * BodyAlpha);
        Color32 clear = new Color(color.r, color.g, color.b, 0f);

        // 꼭짓점(짝수 번째 점)은 투명하게, 오목한 곳(홀수 번째 점)은 진하게 두어 빛줄기가 끝으로 갈수록 사라진다.
        List<Vector2> outline = VectorShapes.StarOutline(center, radius, InnerRatio, 4);
        int start = vh.currentVertCount;
        vh.AddVert(center, bright, Vector2.zero);
        for (int i = 0; i < outline.Count; i++) vh.AddVert(outline[i], i % 2 == 0 ? clear : body, Vector2.zero);
        for (int i = 0; i < outline.Count; i++)
        {
            vh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % outline.Count);
        }

        VectorShapes.AddPolygonFan(vh, center, VectorShapes.CircleOutline(center, radius * CoreRatio, CoreSegments, _core),
            bright, clear);
    }
}
