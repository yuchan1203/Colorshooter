using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 지도의 언덕 한 겹. 굽은 윗선을 밝은 테두리로 그리고, 아래로 갈수록 투명해져 땅색에 녹아든다.
// 점 좌표는 PathGraphic처럼 이 RectTransform 영역의 "아래 가운데"를 원점으로 한다.
[RequireComponent(typeof(CanvasRenderer))]
public class HillBandGraphic : MaskableGraphic
{
    private const float Feather = 1.5f;     // 윗선 계단 현상을 가리는 흐린 폭

    private Vector2[] _top = new Vector2[0];
    private float _depth;
    private float _rimWidth;
    private Color _rim;

    public void SetBand(IList<Vector2> top, float depth, float rimWidth, Color fill, Color rim)
    {
        _top = new Vector2[top.Count];
        top.CopyTo(_top, 0);
        _depth = depth;
        _rimWidth = rimWidth;
        _rim = rim;
        color = fill;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_top.Length < 2) return;

        Rect rect = rectTransform.rect;
        Vector2 origin = new Vector2(rect.center.x, rect.yMin);
        Color rimClear = _rim;
        rimClear.a = 0f;
        Color fillClear = color;
        fillClear.a = 0f;
        (float drop, Color color)[] rows =
        {
            (-Feather, rimClear), (0f, _rim), (_rimWidth, _rim), (_rimWidth + Feather, color), (_depth, fillClear)
        };

        foreach (Vector2 point in _top)
        {
            foreach ((float drop, Color rowColor) in rows) vh.AddVert(origin + point + Vector2.down * drop, rowColor, Vector4.zero);
        }
        for (int i = 0; i < _top.Length - 1; i++)
        {
            for (int row = 0; row < rows.Length - 1; row++)
            {
                int a = i * rows.Length + row;
                int b = a + rows.Length;
                vh.AddTriangle(a, b, a + 1);
                vh.AddTriangle(a + 1, b, b + 1);
            }
        }
    }
}
