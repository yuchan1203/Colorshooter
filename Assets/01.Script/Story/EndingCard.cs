using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 엔딩(GameDesign 8.13)의 마무리 카드: 감사 문구, 내 기록 세 줄, 메인으로 버튼. 열릴 때 코드로 만든다.
public sealed class EndingCard : MonoBehaviour
{
    public const string Thanks = "플레이해 주셔서 감사합니다";
    public const string StarsLabel = "모은 별";
    public const string KillsLabel = "누적 처치";
    public const string TimeLabel = "총 플레이 시간";
    public const string HomeLabel = "메인으로";

    private const float Width = 900f;
    private const float Height = 820f;
    private const float RowTop = 190f;
    private const float RowGap = 100f;
    private const float RowInset = 110f;
    private const float FadeTime = 0.12f;

    private CanvasGroup _group;
    private RectTransform _panel;
    private TMP_FontAsset _font;
    private float _age;

    public static EndingCard Open(Transform parent, TMP_FontAsset font, Action onHome)
    {
        JellyBoxGraphic box = JellyStyle.Box(parent, "EndingCard", UIRole.Paper, large: true);
        RectTransform rect = box.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(Width, Height);
        rect.anchoredPosition = Vector2.zero;

        EndingCard card = box.gameObject.AddComponent<EndingCard>();
        card._font = font;
        card.Build(rect, onHome);
        return card;
    }

    private void Build(RectTransform rect, Action onHome)
    {
        _panel = rect;
        _group = gameObject.AddComponent<CanvasGroup>();

        Color text = GameAssets.UIPalette.Get(UIRole.Paper).Text;
        TMP_Text title = JellyStyle.CreateText(rect, "Thanks", Thanks, _font, UiText.Title, text,
            new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(Width - 80f, 100f));
        title.textWrappingMode = TextWrappingModes.NoWrap;

        StatsData stats = PlayerStats.Data;
        Row(0, StarsLabel, $"{PlayerStats.TotalStars} / {CampaignProgress.TotalStages * 3}", text);
        Row(1, KillsLabel, stats.TotalKills.ToString("N0"), text);
        Row(2, TimeLabel, StatsPopup.FormatPlayTime(stats.PlayTimeSeconds), text);

        SlimeView home = SlimeUi.CreateButton(rect, "HomeButton", new Vector2(420f, 190f), 0.22f, HomeLabel, _font, UiText.Body, out Button button);
        home.Root.anchorMin = home.Root.anchorMax = new Vector2(0.5f, 0f);
        home.Root.anchoredPosition = new Vector2(0f, 90f);
        UiAudio.AddClick(button);
        button.onClick.AddListener(() => onHome());

        UiAudio.Play(SfxId.UiPopupOpen);
        Apply();
    }

    private void Row(int index, string label, string value, Color color)
    {
        float y = -(RowTop + RowGap * (index + 0.5f));
        Vector2 size = new Vector2(Width - RowInset * 2f, 70f);
        JellyStyle.CreateText(_panel, label, label, _font, UiText.Body, GameAssets.UIPalette.NoteText,
            new Vector2(0.5f, 1f), new Vector2(0f, y), size).alignment = TextAlignmentOptions.Left;
        JellyStyle.CreateText(_panel, label + "Value", value, _font, UiText.Body, color,
            new Vector2(0.5f, 1f), new Vector2(0f, y), size).alignment = TextAlignmentOptions.Right;
    }

    private void Update()
    {
        _age += Time.unscaledDeltaTime;
        Apply();
    }

    private void Apply()
    {
        Vector2 scale = JellyMotion.Open(_age / JellyMotion.OpenDuration);
        _panel.localScale = new Vector3(scale.x, scale.y, 1f);
        _group.alpha = Mathf.Clamp01(_age / FadeTime);
    }
}
