using TMPro;
using UnityEngine;

// 게임 화면 HUD와 스테이지 인트로를 코드로 만들 때 함께 쓰는 도우미: 반투명 어두운 카드 판, 굵은 한 줄 글자, 카드 안 글자 자리, 스테이지 카드 배치.
// 게임 중 UI에는 슬라임 모양을 쓰지 않는다(GameDesign 7.3: 적이 슬라임이라 헷갈린다).
public static class HudUi
{
    // 인트로 카드가 HUD 스테이지 카드 자리로 날아가 그대로 HUD 카드가 되므로, 두 카드는 크기와 글자 배치가 같아야 한다.
    public const float StageCardWidth = 380f;
    public const float StageCardHeight = 140f;

    // HUD 카드는 어두운 판을 반투명하게 쓴다. GameHUD가 카드마다 고정 투명도를 한 번 더 곱한다(적이 뒤를 지나가도 바뀌지 않는다).
    public const float CardAlpha = 0.85f;

    // 카드의 작은 머리글(STAGE, SCORE) 색: 메뉴 바탕색
    public static Color LabelColor => GameAssets.UIPalette.Get(UIRole.Menu).Fill;

    // 어두운 톤 윤곽 판. 자리와 크기는 부르는 쪽이 정한다. 판 아래 두께만큼 글자 자리를 올리는 것도 부르는 쪽이 한다.
    public static JellyBoxGraphic Card(Transform parent, string name, float alpha = CardAlpha)
    {
        JellyBoxGraphic card = MapUi.New<JellyBoxGraphic>(name, parent);
        card.Role = UIRole.Dark;
        card.color = new Color(1f, 1f, 1f, alpha);
        card.raycastTarget = false;
        return card;
    }

    public static TMP_Text NewText(Transform parent, string name, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
    {
        TMP_Text text = JellyStyle.CreateText(parent, name, string.Empty, font, size, color, Vector2.zero, Vector2.zero, Vector2.zero);
        text.alignment = alignment;
        text.fontStyle = FontStyles.Bold;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    // 어두운 판 위 흰 글자: 윤곽색 밑그림자를 깐다.
    public static TMP_Text NewWhiteText(Transform parent, string name, TMP_FontAsset font, float size, TextAlignmentOptions alignment)
    {
        TMP_Text text = NewText(parent, name, font, size, Color.white, alignment);
        JellyStyle.Label(text, UIRole.Dark);
        return text;
    }

    // 카드 위 끝에서 top만큼 내려온 높이 height 띠에 좌우 여백을 두고 놓는다. 피벗은 튀는 연출의 중심이다.
    public static void Inset(TMP_Text text, float left, float top, float right, float height, float pivotX = 0.5f)
    {
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(pivotX, 0.5f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
    }

    // 스테이지 카드 글자: 위에 작은 "STAGE n", 아래에 큰 스테이지 이름(길면 줄여서 한 줄에 맞춘다).
    // 판 아래 두께(14)를 뺀 몸 안에 두 줄이 들어간다. 왼쪽 위 반사광이 머리글을 덮어 이 카드는 반사광을 끈다.
    public static void BuildStageCardText(RectTransform card, TMP_FontAsset font, out TMP_Text label, out TMP_Text stageName)
    {
        JellyBoxGraphic box = card.GetComponent<JellyBoxGraphic>();
        if (box != null) box.Highlight = false;
        label = NewText(card, "StageLabel", font, UiText.Small, LabelColor, TextAlignmentOptions.Left);
        Inset(label, 30f, 16f, 24f, 40f);
        stageName = NewWhiteText(card, "StageName", font, UiText.Body, TextAlignmentOptions.Left);
        Inset(stageName, 30f, 56f, 24f, 60f);
        stageName.enableAutoSizing = true;
        stageName.fontSizeMin = UiText.Small;
        stageName.fontSizeMax = UiText.Body;
    }
}
