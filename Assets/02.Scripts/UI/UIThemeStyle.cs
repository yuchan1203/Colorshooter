using TMPro;
using UnityEngine;
using UnityEngine.UI;

// UITheme 스프라이트를 UI에 입히는 공용 도구. 각 씬의 UI 스크립트가 자기 참조로 호출한다.
public static class UIThemeStyle
{
    private static readonly Color MenuBackground = new Color(0.04f, 0.06f, 0.15f);

    private static UITheme _theme;

    public static UITheme Theme
    {
        get
        {
            if (_theme == null) _theme = Resources.Load<UITheme>("UITheme");
            return _theme;
        }
    }

    public static void SetMenuBackground()
    {
        Camera camera = Camera.main;
        if (camera == null) return;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = MenuBackground;
    }

    public static void StyleButton(Button button, Sprite sprite)
    {
        if (button == null) return;

        SetSliced(button.GetComponent<Image>(), sprite, Color.white, 1f);
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.color = Color.white;
    }

    public static void SetSliced(Image image, Sprite sprite, Color color, float pixelsPerUnitMultiplier)
    {
        if (image == null || sprite == null) return;

        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
        image.color = color;
    }

    // 텍스트와 같은 영역, 바로 뒤에 배경 이미지를 만든다.
    public static void AddBacking(TMP_Text text, Sprite sprite, Color color, float pixelsPerUnitMultiplier, Vector4 margin)
    {
        if (text == null || sprite == null) return;

        text.margin = margin;

        RectTransform source = text.rectTransform;
        GameObject obj = new GameObject(text.name + "_Backing", typeof(RectTransform), typeof(Image), typeof(TextBacking));
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(source.parent, false);
        rect.anchorMin = source.anchorMin;
        rect.anchorMax = source.anchorMax;
        rect.pivot = source.pivot;
        rect.anchoredPosition = source.anchoredPosition;
        rect.sizeDelta = source.sizeDelta;
        rect.SetSiblingIndex(source.GetSiblingIndex());

        Image image = obj.GetComponent<Image>();
        image.raycastTarget = false;
        SetSliced(image, sprite, color, pixelsPerUnitMultiplier);

        obj.GetComponent<TextBacking>().Bind(text, image);
    }

    public static TMP_Text CreateText(Transform parent, string name, string content, TMP_FontAsset font, float size,
        Color color, Vector2 anchor, Vector2 position, Vector2 sizeDelta)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = sizeDelta;

        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.richText = true;
        return text;
    }
}
