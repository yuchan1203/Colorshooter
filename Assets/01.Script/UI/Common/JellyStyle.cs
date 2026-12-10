using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 글자 크기 네 단계(GameDesign 7.3, 1080 기준). 손대는 화면의 글자는 이 중 가장 가까운 값으로 맞춘다.
public static class UiText
{
    public const float Display = 96f;
    public const float Title = 64f;
    public const float Body = 44f;
    public const float Small = 32f;
}

// 젤리 톤(GameDesign 7.3) UI를 코드로 만들 때 쓰는 도우미: 톤 윤곽 판, 글자 뒤 판, 역할 글자색, 젤리 버튼, 메뉴 배경색.
// 300Mind 킷을 입히던 UIThemeStyle을 대신한다.
public static class JellyStyle
{
    private const float UnderlayOffsetY = -0.4f;

    // (글꼴 기본 재질, 밑그림자 색)마다 재질 하나를 만들어 같은 역할 글자끼리 나눠 쓴다(한 번에 그려지게).
    private static readonly Dictionary<(Material, Color32), Material> UnderlayMaterials = new Dictionary<(Material, Color32), Material>();
    private static readonly HashSet<Material> OwnMaterials = new HashSet<Material>();

    // 역할 색 톤 윤곽 판을 parent 아래에 만든다. 자리와 크기는 부르는 쪽이 정한다.
    public static JellyBoxGraphic Box(Transform parent, string name, UIRole role, bool large = false)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        JellyBoxGraphic box = obj.AddComponent<JellyBoxGraphic>();
        box.Role = role;
        box.Large = large;
        return box;
    }

    // 글자 바로 뒤 같은 자리에 역할 판을 깔고 글자색도 그 역할로 맞춘다. 글자가 꺼지거나 비면 판도 숨는다(TextBacking).
    // 글자가 두께를 뺀 몸 가운데에 오도록 아래 여백에 두께를 더한다.
    public static JellyBoxGraphic Backing(TMP_Text text, UIRole role, Vector4 margin)
    {
        if (text == null) return null;

        RectTransform source = text.rectTransform;
        JellyBoxGraphic box = Box(source.parent, text.name + "_Backing", role);
        box.raycastTarget = false;
        RectTransform rect = box.rectTransform;
        rect.anchorMin = source.anchorMin;
        rect.anchorMax = source.anchorMax;
        rect.pivot = source.pivot;
        rect.anchoredPosition = source.anchoredPosition;
        rect.sizeDelta = source.sizeDelta;
        rect.SetSiblingIndex(source.GetSiblingIndex());
        box.gameObject.AddComponent<TextBacking>().Bind(text, box);

        text.margin = new Vector4(margin.x, margin.y, margin.z, margin.w + box.PressDepth);
        Label(text, role);
        return box;
    }

    // 역할의 글자색을 입힌다. 흰 글자(짙은 바탕)는 윤곽색 밑그림자(TMP Underlay)를 아래로 깔아 읽히게 한다.
    // 밑그림자는 글꼴 기본 재질에 켠 재질로 바꾸므로 다른 재질 효과(외곽선 등)를 쓰는 글자에는 쓰지 않는다.
    public static void Label(TMP_Text text, UIRole role)
    {
        if (text == null) return;

        UIRoleColors colors = GameAssets.UIPalette.Get(role);
        text.color = colors.Text;
        if (IsWhite(colors.Text)) SetUnderlay(text, colors.Edge);
        else ClearUnderlay(text);
    }

    // 표에 없는 바탕(게임 색 R/G/B 버튼) 위의 글자: 흰색에 그 바탕의 윤곽색 밑그림자를 깐다.
    public static void LabelOn(TMP_Text text, Color edge)
    {
        if (text == null) return;
        text.color = Color.white;
        SetUnderlay(text, edge);
    }

    // 젤리 버튼: 색 바꿈(transition)은 끄고 눌림은 JellyPress로만 보인다. 판·슬라임 그림은 버튼과 같은 오브젝트에 둔다.
    // 꺼진 모습이 필요하면 부르는 쪽이 색으로 정한다(예: 받을 수 없는 받기 버튼은 빈 칸 색).
    public static JellyPress MakeButton(Button button, RectTransform content = null, bool squish = true)
    {
        button.transition = Selectable.Transition.None;
        Graphic graphic = button.GetComponent<Graphic>();
        if (graphic != null) button.targetGraphic = graphic;
        return JellyPress.Attach(button, squish, content);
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

    // 메뉴 화면 카메라의 단색 배경을 배경 그라데이션의 바깥 색으로 둔다(BackdropGraphic이 덮지 않은 곳도 같은 색).
    public static void SetMenuBackground(Camera camera)
    {
        if (camera == null) return;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = GameAssets.UIPalette.BackgroundBottom;
    }

    private static bool IsWhite(Color color)
    {
        return color.r > 0.99f && color.g > 0.99f && color.b > 0.99f;
    }

    private static void SetUnderlay(TMP_Text text, Color color)
    {
        if (text.font == null) return;

        Material baseMaterial = text.font.material;
        (Material, Color32) key = (baseMaterial, color);
        if (!UnderlayMaterials.TryGetValue(key, out Material material) || material == null)
        {
            ShaderUtilities.GetShaderPropertyIDs();
            material = new Material(baseMaterial) { name = baseMaterial.name + " Underlay", hideFlags = HideFlags.DontSave };
            material.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            material.SetColor(ShaderUtilities.ID_UnderlayColor, color);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            material.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, UnderlayOffsetY);
            material.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0f);
            material.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
            UnderlayMaterials[key] = material;
            OwnMaterials.Add(material);
        }
        text.fontSharedMaterial = material;
    }

    // 이 도우미가 깐 밑그림자만 걷는다(다른 이유로 바꾼 재질은 그대로 둔다).
    private static void ClearUnderlay(TMP_Text text)
    {
        if (text.font != null && OwnMaterials.Contains(text.fontSharedMaterial)) text.fontSharedMaterial = text.font.material;
    }
}
