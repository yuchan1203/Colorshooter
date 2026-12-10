using TMPro;
using UnityEngine;

// 게임 화면 HUD와 스테이지 인트로를 코드로 만들 때 함께 쓰는 도우미: 굵은 한 줄 글자, 카드 안 글자 자리, 스테이지 카드 배치.
public static class HudUi
{
    // 카드의 작은 머리글(STAGE, SCORE) 색
    public static readonly Color LabelColor = new Color(0.62f, 0.85f, 1f);

    // 인트로 카드가 HUD 스테이지 카드 자리로 날아가 그대로 HUD 카드가 되므로, 두 카드는 크기와 글자 배치가 같아야 한다.
    public const float StageCardWidth = 380f;
    public const float StageCardHeight = 140f;

    public static TMP_Text NewText(Transform parent, string name, TMP_FontAsset font, float size, Color color, TextAlignmentOptions alignment)
    {
        TMP_Text text = UIThemeStyle.CreateText(parent, name, string.Empty, font, size, color, Vector2.zero, Vector2.zero, Vector2.zero);
        text.alignment = alignment;
        text.fontStyle = FontStyles.Bold;
        text.textWrappingMode = TextWrappingModes.NoWrap;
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
    public static void BuildStageCardText(RectTransform card, TMP_FontAsset font, out TMP_Text label, out TMP_Text stageName)
    {
        label = NewText(card, "StageLabel", font, 30f, LabelColor, TextAlignmentOptions.Left);
        Inset(label, 30f, 18f, 24f, 40f);
        stageName = NewText(card, "StageName", font, 52f, Color.white, TextAlignmentOptions.Left);
        Inset(stageName, 30f, 58f, 24f, 66f);
        stageName.enableAutoSizing = true;
        stageName.fontSizeMin = 32f;
        stageName.fontSizeMax = 52f;
    }
}
