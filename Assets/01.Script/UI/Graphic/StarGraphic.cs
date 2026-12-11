using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 벡터로 그리는 통통한 별(GameDesign 7.3). 안쪽을 키워 배가 볼록하고 꼭짓점·골을 둥글린 별이다.
// 테두리 별 위에 조금 작은 채움 별을 겹쳐 그린다. 크기는 RectTransform의 짧은 변에 맞춘다.
// 지도 노드와 결과 팝업이 같은 모양을 쓰도록 모양 값은 상수로 둔다.
[RequireComponent(typeof(CanvasRenderer))]
public class StarGraphic : MaskableGraphic
{
    private const float OutlineRatio = 0.12f;
    private const float InnerRatio = 0.6f;
    private const float Roundness = 0.32f;      // 꼭짓점마다 양옆 변의 이 비율만큼을 곡선으로 바꾼다
    private const float RoundGrow = 1.07f;      // 둥글리며 줄어든 꼭짓점 끝을 원래 크기 가까이 되돌린다
    private const int CornerSegments = 6;

    [Tooltip("SetColors로 정한다. 비워 두면(투명) 보상 색 윤곽이다")]
    [SerializeField] private Color _outlineColor = Color.clear;
    [SerializeField] private bool _highlight = true;

    private static readonly List<Vector2> Outline = new List<Vector2>(10 * (CornerSegments + 1));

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
        VectorShapes.AddPolygonFan(vh, center, RoundStar(center, radius), outline);

        float fillRadius = radius * (1f - OutlineRatio);
        VectorShapes.AddPolygonFan(vh, center, RoundStar(center, fillRadius), color);

        // 왼쪽 위에 밝은 하이라이트 조각을 얹어 입체감을 준다.
        if (_highlight)
        {
            Color32 shine = new Color(1f, 1f, 1f, 0.35f * color.a);
            Vector2 shineCenter = center + new Vector2(-fillRadius * 0.12f, fillRadius * 0.14f);
            VectorShapes.AddPolygonFan(vh, shineCenter, RoundStar(shineCenter, fillRadius * 0.42f), shine);
        }
    }

    // 뾰족한 별의 꼭짓점마다 양옆 변 위의 두 점을 꼭짓점을 조절점으로 하는 2차 곡선으로 잇는다.
    // 별은 중심에서 모든 점이 보이는 모양이라 결과를 그대로 부채꼴 메시로 채울 수 있다.
    private static List<Vector2> RoundStar(Vector2 center, float radius)
    {
        List<Vector2> sharp = VectorShapes.StarOutline(center, radius * RoundGrow, InnerRatio, 5);
        Outline.Clear();
        int count = sharp.Count;
        for (int i = 0; i < count; i++)
        {
            Vector2 corner = sharp[i];
            Vector2 from = Vector2.Lerp(corner, sharp[(i + count - 1) % count], Roundness);
            Vector2 to = Vector2.Lerp(corner, sharp[(i + 1) % count], Roundness);
            for (int k = 0; k <= CornerSegments; k++)
            {
                float s = (float)k / CornerSegments;
                Outline.Add((1f - s) * (1f - s) * from + 2f * (1f - s) * s * corner + s * s * to);
            }
        }
        return Outline;
    }
}
