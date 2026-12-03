using UnityEngine;
using UnityEngine.UI;

// 스크롤 목록 아래에 내용이 더 있으면 보이는 영역의 아래 가장자리를 패널 색으로 흐려, 끌어서 더 볼 수 있다는 것을 알린다.
// 끝까지 내리거나 내용이 짧아 스크롤이 필요 없으면 사라진다. 목록 팝업이 줄을 처음 만들 때 Attach로 붙인다.
[RequireComponent(typeof(CanvasRenderer))]
public class ScrollMoreHint : MaskableGraphic
{
    private const float Height = 130f;
    private const float FadeTime = 0.2f;
    private const float MinHidden = 4f;    // 이만큼도 안 남았으면 끝까지 내린 것으로 본다

    // 목록 팝업 패널(UITheme.PanelLarge) 아래쪽 색. 내용이 패널 속으로 사라지듯 보이고, 목록 영역 가장자리가 드러나지 않는다.
    private static readonly Color ShadeColor = new Color32(0, 123, 225, 255);

    private ScrollRect _scroll;
    private float _alpha;

    public static ScrollMoreHint Attach(ScrollRect scroll)
    {
        RectTransform view = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
        GameObject obj = new GameObject("MoreHint", typeof(RectTransform), typeof(ScrollMoreHint));
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(view, false);
        rect.SetAsLastSibling();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(0f, Height);

        ScrollMoreHint hint = obj.GetComponent<ScrollMoreHint>();
        hint._scroll = scroll;
        hint.raycastTarget = false;
        hint.color = ShadeColor;
        hint.canvasRenderer.SetAlpha(0f);
        return hint;
    }

    // 아래 가장자리에서 가장 진하고 위로 갈수록 빨리 옅어지는 띠
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        Rect r = rectTransform.rect;
        Color32 bottom = color;
        Color32 middle = new Color(color.r, color.g, color.b, color.a * 0.4f);
        Color32 top = new Color(color.r, color.g, color.b, 0f);
        float midY = Mathf.Lerp(r.yMin, r.yMax, 0.4f);

        vh.AddVert(new Vector2(r.xMin, r.yMin), bottom, Vector2.zero);
        vh.AddVert(new Vector2(r.xMax, r.yMin), bottom, Vector2.zero);
        vh.AddVert(new Vector2(r.xMin, midY), middle, Vector2.zero);
        vh.AddVert(new Vector2(r.xMax, midY), middle, Vector2.zero);
        vh.AddVert(new Vector2(r.xMin, r.yMax), top, Vector2.zero);
        vh.AddVert(new Vector2(r.xMax, r.yMax), top, Vector2.zero);
        vh.AddTriangle(0, 2, 3);
        vh.AddTriangle(0, 3, 1);
        vh.AddTriangle(2, 4, 5);
        vh.AddTriangle(2, 5, 3);
    }

    private void LateUpdate()
    {
        float target = HasMoreBelow() ? 1f : 0f;
        if (Mathf.Approximately(_alpha, target)) return;
        _alpha = Mathf.MoveTowards(_alpha, target, Time.unscaledDeltaTime / FadeTime);
        canvasRenderer.SetAlpha(_alpha);
    }

    private bool HasMoreBelow()
    {
        if (_scroll == null || _scroll.content == null || !_scroll.vertical) return false;

        RectTransform view = _scroll.viewport != null ? _scroll.viewport : (RectTransform)_scroll.transform;
        // 내용은 위쪽 기준으로 붙어 있고, 아래로 내릴수록 anchoredPosition.y가 커진다.
        float hidden = _scroll.content.rect.height - view.rect.height - _scroll.content.anchoredPosition.y;
        return hidden > MinHidden;
    }
}
