using UnityEngine;
using UnityEngine.UI;

// 메인 로고의 버블 글자 한 자(GameDesign 8.1). 뼈대(BubbleGlyphs)를 굵게 그린 글자를 두 층으로 나눠 그린다.
// 뒤층: 아래 두께 + 남색 바깥 테두리 + (흰 스티커 테두리). 앞층: 같은 색 짙은 톤 윤곽 + 위가 밝고 아래가 짙은 채움 + 반사광.
// 한 단어의 뒤층을 모두 앞층보다 먼저 그려야 이웃 글자의 테두리가 하나로 이어진다(BubbleLogo가 나눠 둔다).
// 글자 상자는 RectTransform이고, 높이가 글자 높이다. 테두리는 상자 밖으로 나간다.
[RequireComponent(typeof(CanvasRenderer))]
public class BubbleLetterGraphic : MaskableGraphic
{
    // 글자 높이에 대한 비율
    private const float EdgeWidth = 0.045f;
    private const float StickerWidth = 0.085f;
    private const float OutlineWidth = 0.065f;
    private const float DepthDrop = 0.075f;
    private const float EdgeDrop = 0.03f;
    private const float TopLight = 0.18f;       // 채움 위쪽을 흰색 쪽으로 섞는 비율
    private const float LightEnd = 0.3f;        // 위에서 이만큼 내려온 곳부터 본래 색

    public enum Layer { Back, Front }

    private char _letter = 'O';
    private Layer _layer;
    private bool _sticker = true;
    private Color _fill = Color.white;
    private Color _edge = Color.gray;
    private Color _shade = Color.gray;
    private Color _outline = Color.black;

    public static float OuterMargin(bool sticker) => EdgeWidth + (sticker ? StickerWidth : 0f) + OutlineWidth;

    public void Setup(char letter, Layer layer, bool sticker, Color outline)
    {
        _letter = letter;
        _layer = layer;
        _sticker = sticker;
        _outline = outline;
        raycastTarget = false;
        SetVerticesDirty();
    }

    // 채움, 같은 색 짙은 톤 윤곽, 채움 아래쪽 색
    public void SetColors(Color fill, Color edge, Color shade)
    {
        _fill = fill;
        _edge = edge;
        _shade = shade;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        BubbleGlyphs.Glyph glyph = BubbleGlyphs.Get(_letter);
        Rect rect = rectTransform.rect;
        float h = rect.height;
        if (glyph == null || h <= 0f) return;

        Vector2 origin = rect.min;
        float feather = VectorShapes.FeatherWidth(canvas);
        float stroke = BubbleGlyphs.StrokeHalf * h;
        float edge = stroke + EdgeWidth * h;

        if (_layer == Layer.Back)
        {
            float outer = edge + (_sticker ? StickerWidth * h : 0f) + OutlineWidth * h;
            AddGlyph(vh, glyph, origin + Vector2.down * (DepthDrop * h), h, outer, feather, _outline);
            AddGlyph(vh, glyph, origin, h, outer, feather, _outline);
            if (_sticker) AddGlyph(vh, glyph, origin, h, edge + StickerWidth * h, feather, Color.white);
            return;
        }

        AddGlyph(vh, glyph, origin + Vector2.down * (EdgeDrop * h), h, edge, feather, _edge);
        AddGlyph(vh, glyph, origin, h, edge, feather, _edge);

        int start = vh.currentVertCount;
        AddGlyph(vh, glyph, origin, h, stroke, feather, _fill);
        ShadeVertical(vh, start, origin.y, h);

        AddShine(vh, glyph, origin, h, feather);
    }

    private static void AddGlyph(VertexHelper vh, BubbleGlyphs.Glyph glyph, Vector2 origin, float h, float halfWidth, float feather, Color color)
    {
        for (int s = 0; s < glyph.Strokes.Count; s++)
        {
            Vector2[] skeleton = glyph.Strokes[s];
            Vector2[] points = new Vector2[skeleton.Length];
            for (int i = 0; i < skeleton.Length; i++) points[i] = origin + skeleton[i] * h;
            JellyShapes.AddStroke(vh, points, glyph.Closed[s], halfWidth, feather, color);
        }
    }

    // 채움 층의 점 색을 높이에 따라 바꾼다: 위는 밝게, 가운데는 본래 색, 아래는 짙게. 흐림 가장자리의 투명도는 둔다.
    private void ShadeVertical(VertexHelper vh, int start, float bottom, float h)
    {
        Color top = Color.Lerp(_fill, Color.white, TopLight);
        UIVertex vertex = new UIVertex();
        for (int i = start; i < vh.currentVertCount; i++)
        {
            vh.PopulateUIVertex(ref vertex, i);
            float fromTop = 1f - Mathf.Clamp01((vertex.position.y - bottom) / h);
            Color c = fromTop < LightEnd ? Color.Lerp(top, _fill, fromTop / LightEnd) : Color.Lerp(_fill, _shade, (fromTop - LightEnd) / (1f - LightEnd));
            c.a = vertex.color.a / 255f;
            vertex.color = c;
            vh.SetUIVertex(vertex, i);
        }
    }

    // 왼쪽 위 반사광: 글자 뼈대에서 가장 왼쪽 위에 있는 점에 비스듬한 타원 하나와 작은 점 하나
    private static void AddShine(VertexHelper vh, BubbleGlyphs.Glyph glyph, Vector2 origin, float h, float feather)
    {
        Vector2 best = Vector2.zero;
        float bestScore = float.NegativeInfinity;
        foreach (Vector2[] stroke in glyph.Strokes)
        {
            foreach (Vector2 p in stroke)
            {
                float score = p.y - p.x * 0.6f;
                if (score > bestScore) { bestScore = score; best = p; }
            }
        }

        Vector2 center = origin + (best + new Vector2(0.03f, 0.02f)) * h;
        Color shine = new Color(1f, 1f, 1f, 0.85f);
        VectorShapes.AddPolygonFan(vh, center, JellyShapes.EllipseOutline(center, 0.075f * h, 0.035f * h, 35f, 16), shine);
        JellyShapes.AddDot(vh, center + new Vector2(-0.07f, -0.075f) * h, 0.022f * h, feather, shine);
    }
}
