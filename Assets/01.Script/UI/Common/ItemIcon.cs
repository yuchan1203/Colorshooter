using UnityEngine;
using UnityEngine.UI;

// UI에 그리는 아이템 그림(GameDesign 6.2 그림): 등급 윤곽(실루엣에 등급 색) + 물체 + 등급 반짝임.
// HUD 효과 칩, 안내 카드, 도감이 같은 그림을 쓴다. 반짝임은 일시정지와 무관하게 실제 시간으로 깜빡인다.
public class ItemIcon : MonoBehaviour
{
    private Image _edge;
    private Image _body;
    private Image[] _sparkles;
    private float _side;
    private int _sparkleCount;
    private float _alpha = 1f;
    private bool _silhouette;

    private const float SilhouetteScale = 0.87f;   // 윤곽 실루엣을 물체 크기로 줄이는 배율(등급 윤곽 띠만큼)

    public ItemType Type { get; private set; } = (ItemType)(-1);

    // side: 그림 한 변(물체는 그 안에 여백을 두고 그려져 있다)
    public static ItemIcon Create(RectTransform parent, string name, Vector2 position, float side)
    {
        RectTransform rect = MapUi.NewRect(name, parent);
        MapUi.Place(rect, new Vector2(0.5f, 0.5f), position, Vector2.one * side);
        ItemIcon icon = rect.gameObject.AddComponent<ItemIcon>();
        icon._side = side;
        icon._edge = icon.Layer("Edge", side);
        icon._body = icon.Layer("Body", side);
        icon._sparkles = new Image[ItemSparkles.Max];
        for (int i = 0; i < icon._sparkles.Length; i++)
        {
            Image sparkle = icon.Layer($"Sparkle{i}", side * ItemSparkles.Size(i));
            sparkle.rectTransform.anchoredPosition = ItemSparkles.Spot(i) * side;
            icon._sparkles[i] = sparkle;
        }
        return icon;
    }

    private Image Layer(string name, float side)
    {
        Image image = MapUi.NewImage(name, (RectTransform)transform, null, Color.white);
        image.preserveAspect = true;
        image.raycastTarget = false;
        MapUi.Place(image, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * side);
        return image;
    }

    // silhouette: 도감의 만남 페이지. 물체를 한 색(UIPalette.Silhouette)으로 칠하고 등급 윤곽·반짝임은 그리지 않는다(GameDesign 8.11.1).
    public void Show(ItemType type, bool silhouette = false)
    {
        if (Type == type && _silhouette == silhouette) return;
        Type = type;
        _silhouette = silhouette;

        // 실루엣은 흰 윤곽 실루엣을 그 색으로 칠해 쓴다. 물체 그림에 색을 곱하면 짙은 윤곽선이 더 검게 비친다.
        ItemArtSet art = ItemArtSet.Load();
        ItemGradeDefinition grade = silhouette ? null : type.Grade();
        _body.sprite = art != null ? art.Get(type) : null;
        _edge.sprite = art != null ? art.GetEdge(type) : null;
        _edge.color = silhouette ? GameAssets.UIPalette.Silhouette : grade != null ? grade.Color : Color.clear;
        _body.enabled = _body.sprite != null && !silhouette;
        _edge.enabled = _edge.sprite != null && (silhouette || grade != null);
        _edge.rectTransform.localScale = Vector3.one * (silhouette ? SilhouetteScale : 1f);

        _sparkleCount = grade != null && art != null && art.Sparkle != null ? Mathf.Min(grade.Sparkles, _sparkles.Length) : 0;
        for (int i = 0; i < _sparkles.Length; i++)
        {
            _sparkles[i].sprite = art != null ? art.Sparkle : null;
            _sparkles[i].color = grade != null ? ItemSparkles.Tint(grade.Color) : Color.white;
            _sparkles[i].enabled = i < _sparkleCount;
        }
        SetAlpha(_alpha);
    }

    // 칩이 끝나기 전 깜빡임 등. 모든 겹에 같은 불투명도를 준다.
    public void SetAlpha(float alpha)
    {
        _alpha = alpha;
        _edge.canvasRenderer.SetAlpha(alpha);
        _body.canvasRenderer.SetAlpha(alpha);
        foreach (Image sparkle in _sparkles) sparkle.canvasRenderer.SetAlpha(alpha);
    }

    private void Update()
    {
        for (int i = 0; i < _sparkleCount; i++)
        {
            _sparkles[i].rectTransform.localScale = Vector3.one * ItemSparkles.Twinkle(Time.unscaledTime, i);
        }
    }
}
