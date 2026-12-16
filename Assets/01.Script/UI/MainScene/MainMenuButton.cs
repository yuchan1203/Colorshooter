using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 메인 화면 양옆의 메뉴 버튼 하나(GameDesign 8.1): 메뉴 색 슬라임, 배에 흰 아이콘, 오른쪽 위 빨간 점, 아래 이름.
// MainSceneUI의 메뉴 목록에서 코드로 만든다(MapUi라 씬에 저장되지 않는다).
public sealed class MainMenuButton
{
    private static readonly Vector2 SlimeSize = new Vector2(140f, 136f);
    private const float IconSize = 46f;
    private const float IconY = 0.41f;            // 몸 높이에 대한 아이콘 가운데 높이(아래 끝 0)
    private const float BadgeSize = 44f;
    private static readonly Vector2 BadgeOffset = new Vector2(-10f, -8f);
    private const float LabelHeight = 46f;
    private const float LabelOverhang = 40f;      // 이름 칸이 버튼보다 넓은 만큼(긴 이름이 줄바꿈되지 않게)

    public RectTransform Root;
    public Button Button;
    public GameObject Badge;

    public static MainMenuButton Create(Transform parent, string name, string label, IconGraphic.Shape icon, TMP_FontAsset font)
    {
        RectTransform root = MapUi.NewRect(name, parent);
        root.sizeDelta = MainMenuLayout.ButtonSize;

        SlimeView slime = SlimeUi.Create(root, "Slime", UIRole.Menu, SlimeSize, SlimeEyeStyle.Open);
        slime.Root.anchorMin = new Vector2(0.5f, 1f);
        slime.Root.anchorMax = new Vector2(0.5f, 1f);
        slime.Root.pivot = new Vector2(0.5f, 1f);
        slime.Root.anchoredPosition = Vector2.zero;

        IconGraphic iconGraphic = MapUi.New<IconGraphic>("Icon", slime.Content);
        iconGraphic.IconShape = icon;
        iconGraphic.color = Color.white;
        iconGraphic.raycastTarget = false;
        MapUi.Place(iconGraphic, new Vector2(0.5f, IconY), Vector2.zero, Vector2.one * IconSize);

        SlimeView badge = SlimeUi.Create(slime.Content, "Badge", UIRole.Danger, Vector2.one * BadgeSize, SlimeEyeStyle.Open);
        badge.Body.raycastTarget = false;
        MapUi.Place(badge.Root, new Vector2(1f, 1f), BadgeOffset, Vector2.one * BadgeSize);
        badge.Root.gameObject.SetActive(false);

        TextMeshProUGUI text = MapUi.New<TextMeshProUGUI>("Label", root);
        if (font != null) text.font = font;
        text.text = label;
        text.fontSize = UiText.Small;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        RectTransform labelRect = text.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = new Vector2(1f, 0f);
        labelRect.pivot = new Vector2(0.5f, 0f);
        labelRect.anchoredPosition = Vector2.zero;
        labelRect.sizeDelta = new Vector2(LabelOverhang, LabelHeight);
        JellyStyle.Label(text, UIRole.Menu);   // 배경 위 흰 글자라 메뉴 윤곽색 밑그림자를 깐다

        // 누름은 자식 슬라임을 찾아 눌린다(JellyPress). 서브 메뉴는 팝업 열기 소리만 내므로 클릭음을 붙이지 않는다.
        Button button = root.gameObject.AddComponent<Button>();
        JellyStyle.MakeButton(button);

        return new MainMenuButton { Root = root, Button = button, Badge = badge.Root.gameObject };
    }
}
