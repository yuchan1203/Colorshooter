using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 환경설정의 진행 초기화 버튼. 실수로 지우지 않도록 3초 안에 두 번 눌러야 Confirmed를 낸다.
// 첫 누름: 버튼 바로 위에 경고 말풍선이 뜨고 버튼 안쪽 아래 막대가 3초 동안 줄어든다. 두 번째 누름: 완료 문구를 2초 보인다.
// 무엇을 지울지는 듣는 쪽(SettingsPopup)이 정한다. 연출은 실제 시간(unscaled)으로 돈다.
public class ResetConfirmButton : MonoBehaviour
{
    // 말풍선: 버튼 바로 위에 떠서 위 줄을 잠시 가린다(손가락이 버튼과 그 아래를 가리므로 위에 둔다).
    // 버튼에 바로 붙이고 폭도 버튼과 같게 해서 `진행` 제목을 다 덮는다. 바탕은 UI 키트의 안내 문구 막대(불투명)다.
    private const float BubbleHeight = 120f;
    private const float BubblePixelsPerUnit = 1.7f;
    private const float ConfirmBarInset = 60f;
    private const float ConfirmBarHeight = 10f;

    private const float ConfirmWindow = 3f;
    private const float DoneDuration = 2f;
    private const float BubbleFadeTime = 0.15f;
    private const string HintText = "계정 정보가 모두 초기화됩니다.\n한 번 더 눌러 초기화하세요.";
    private const string DoneText = "초기화했습니다";

    private static readonly Color WarningColor = new Color(1f, 0.74f, 0.68f);
    private static readonly Color DoneColor = new Color(0.88f, 0.94f, 1f);               // 환경설정 줄 이름 색과 같다
    private static readonly Color BubbleFallbackColor = new Color(0.04f, 0.1f, 0.28f);   // 테마가 없을 때만

    private CanvasGroup _bubble;
    private TMP_Text _bubbleText;
    private RectTransform _confirmBar;
    private float _armedUntil = -1f;
    private float _doneUntil = -1f;

    // 3초 안에 두 번 눌렀을 때
    public event Action Confirmed;

    // row(목록의 한 줄)를 꽉 채우는 빨간 버튼을 만든다. 말풍선은 이 줄의 자식이라 앞선 줄들보다 나중에 그려져 위에 뜬다.
    public static ResetConfirmButton Create(RectTransform row, TMP_FontAsset font, UITheme theme)
    {
        ResetConfirmButton reset = row.gameObject.AddComponent<ResetConfirmButton>();
        reset.Build(row, font, theme);
        return reset;
    }

    // 팝업을 열고 닫을 때 처음 상태(말풍선 없음)로 돌린다.
    public void Cancel()
    {
        Disarm();
        _doneUntil = -1f;
        _bubble.alpha = 0f;
        _bubble.blocksRaycasts = false;
    }

    private void Update()
    {
        float now = Time.unscaledTime;
        if (_armedUntil > 0f)
        {
            float remaining = _armedUntil - now;
            if (remaining <= 0f) Disarm();
            else SetConfirmBar(remaining / ConfirmWindow);
        }
        else if (_doneUntil > 0f && now >= _doneUntil)
        {
            _doneUntil = -1f;
        }

        bool show = _armedUntil > 0f || _doneUntil > 0f;
        _bubble.alpha = Mathf.MoveTowards(_bubble.alpha, show ? 1f : 0f, Time.unscaledDeltaTime / BubbleFadeTime);
        _bubble.blocksRaycasts = _bubble.alpha > 0f;
        float pop = Mathf.Lerp(0.92f, 1f, _bubble.alpha);
        _bubble.transform.localScale = new Vector3(pop, pop, 1f);
    }

    private void OnClicked()
    {
        if (_armedUntil < 0f)
        {
            _armedUntil = Time.unscaledTime + ConfirmWindow;
            _doneUntil = -1f;
            ShowBubble(HintText, WarningColor);
            _confirmBar.gameObject.SetActive(true);
            SetConfirmBar(1f);
            UiAudio.Play(SfxId.UiWarn);
            return;
        }

        Disarm();
        Confirmed?.Invoke();
        UiAudio.Play(SfxId.UiReset);
        _doneUntil = Time.unscaledTime + DoneDuration;
        ShowBubble(DoneText, DoneColor);
    }

    private void ShowBubble(string text, Color color)
    {
        _bubbleText.text = text;
        _bubbleText.color = color;
    }

    private void SetConfirmBar(float ratio)
    {
        float width = ((RectTransform)_confirmBar.parent).rect.width - ConfirmBarInset * 2f;
        _confirmBar.sizeDelta = new Vector2(Mathf.Max(0f, width * ratio), ConfirmBarHeight);
    }

    private void Disarm()
    {
        _armedUntil = -1f;
        _confirmBar.gameObject.SetActive(false);
    }

    private void Build(RectTransform row, TMP_FontAsset font, UITheme theme)
    {
        RectTransform buttonRect = NewRect("ResetButton", row);
        Fill(buttonRect);
        Image buttonImage = buttonRect.gameObject.AddComponent<Image>();
        Button button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(OnClicked);
        Fill(UIThemeStyle.CreateText(buttonRect, "Label", "초기화", font, 52f, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).rectTransform);
        UIThemeStyle.StyleButton(button, theme != null ? theme.ButtonRed : null);

        // 첫 누름 뒤 3초 동안 줄어드는 막대(버튼 안쪽 아래). 끝이 둥근 막대는 볼륨 막대와 같은 그림이다.
        _confirmBar = NewRect("ConfirmBar", buttonRect);
        _confirmBar.anchorMin = _confirmBar.anchorMax = Vector2.zero;
        _confirmBar.pivot = Vector2.zero;
        _confirmBar.anchoredPosition = new Vector2(ConfirmBarInset, 22f);
        _confirmBar.sizeDelta = new Vector2(0f, ConfirmBarHeight);
        Color barColor = new Color(1f, 1f, 1f, 0.85f);
        Image bar = _confirmBar.gameObject.AddComponent<Image>();
        bar.raycastTarget = false;
        bar.color = barColor;
        if (theme != null) UIThemeStyle.SetSliced(bar, theme.BarLight, barColor, 5.5f);
        _confirmBar.gameObject.SetActive(false);

        // 보이는 동안에는 아래 줄을 누르지 못하게 막는다.
        RectTransform bubbleRect = NewRect("Bubble", row);
        bubbleRect.anchorMin = new Vector2(0f, 1f);
        bubbleRect.anchorMax = new Vector2(1f, 1f);
        bubbleRect.pivot = new Vector2(0.5f, 0f);
        bubbleRect.offsetMin = Vector2.zero;
        bubbleRect.offsetMax = new Vector2(0f, BubbleHeight);
        Image bubbleImage = bubbleRect.gameObject.AddComponent<Image>();
        bubbleImage.color = BubbleFallbackColor;
        if (theme != null) UIThemeStyle.SetSliced(bubbleImage, theme.BarDark, Color.white, BubblePixelsPerUnit);
        _bubbleText = UIThemeStyle.CreateText(bubbleRect, "Text", string.Empty, font, 34f, WarningColor,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Fill(_bubbleText.rectTransform);
        _bubbleText.textWrappingMode = TextWrappingModes.Normal;
        _bubble = bubbleRect.gameObject.AddComponent<CanvasGroup>();
        _bubble.alpha = 0f;
        _bubble.blocksRaycasts = false;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        RectTransform rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
