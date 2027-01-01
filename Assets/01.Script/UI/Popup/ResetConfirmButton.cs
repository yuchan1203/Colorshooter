using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 두 번 눌러 확인하는 버튼(환경설정의 진행 초기화, 업그레이드 팝업의 강화 되돌리기). 실수하지 않도록 3초 안에 두 번 눌러야 Confirmed를 낸다.
// 첫 누름: 버튼 바로 위에 경고 말풍선이 뜨고 버튼 안쪽 아래 막대가 3초 동안 줄어든다. 두 번째 누름: 완료 문구를 2초 보인다.
// 색과 문구는 만들 때 받고, 무엇을 지울지는 듣는 쪽이 정한다. 연출은 실제 시간(unscaled)으로 돈다.
public class ResetConfirmButton : MonoBehaviour
{
    // 말풍선: 버튼 바로 위에 떠서 위 줄을 잠시 가린다(손가락이 버튼과 그 아래를 가리므로 위에 둔다).
    // 버튼과 살짝 띄우고 폭은 버튼과 같게 한다. 바탕은 어두운 판(불투명)이다.
    private const float BubbleHeight = 120f;
    private const float BubbleGap = 14f;      // 버튼과 말풍선 사이 여백
    private const float ConfirmBarInset = 60f;
    private const float ConfirmBarHeight = 10f;
    private const float ConfirmBarGap = 14f;   // 두께를 뺀 몸 아래 가장자리에서 막대까지

    private const float ConfirmWindow = 3f;
    private const float DoneDuration = 2f;
    private const float BubbleFadeTime = 0.15f;

    private UIRole _role;
    private string _hintText;
    private string _doneText;
    private JellyBoxGraphic _plate;
    private Button _button;
    private CanvasGroup _bubble;
    private TMP_Text _bubbleText;
    private RectTransform _confirmBar;
    private float _armedUntil = -1f;
    private float _doneUntil = -1f;

    // 3초 안에 두 번 눌렀을 때
    public event Action Confirmed;

    public RectTransform ButtonRect => _plate.rectTransform;
    public RectTransform Content { get; private set; }   // 눌릴 때 함께 내려가는 묶음. 아이콘을 더할 때 여기에 둔다.
    public TMP_Text Label { get; private set; }

    // row(목록의 한 줄)를 꽉 채우는 버튼을 만든다. 말풍선은 이 줄의 자식이라 앞선 줄들보다 나중에 그려져 위에 뜬다.
    public static ResetConfirmButton Create(RectTransform row, TMP_FontAsset font, UIRole role, string label, string hint, string done)
    {
        ResetConfirmButton reset = row.gameObject.AddComponent<ResetConfirmButton>();
        reset._role = role;
        reset._hintText = hint;
        reset._doneText = done;
        reset.Build(row, font, label);
        return reset;
    }

    // 꺼지면 잠긴 색으로 흐려지고 누를 수 없다(말풍선은 그대로 둬 완료 문구가 끝까지 보인다).
    public void SetInteractable(bool on)
    {
        _button.interactable = on;
        UIPalette palette = GameAssets.UIPalette;
        if (on)
        {
            _plate.Role = _role;
            JellyStyle.Label(Label, _role);
            return;
        }
        _plate.SetColors(palette.LockedFill, palette.LockedEdge);
        JellyStyle.Label(Label, UIRole.Paper);   // 어두운 글자라 밑그림자를 끈다
        Label.color = palette.LockedEdge;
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
            // 안내 문구는 어두운 판 위에서 버튼 색으로 보인다.
            ShowBubble(_hintText, GameAssets.UIPalette.Get(_role).Fill);
            _confirmBar.gameObject.SetActive(true);
            SetConfirmBar(1f);
            UiAudio.Play(SfxId.UiWarn);
            return;
        }

        Disarm();
        Confirmed?.Invoke();
        UiAudio.Play(SfxId.UiReset);
        _doneUntil = Time.unscaledTime + DoneDuration;
        ShowBubble(_doneText, GameAssets.UIPalette.Get(UIRole.Dark).Text);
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

    private void Build(RectTransform row, TMP_FontAsset font, string labelText)
    {
        // 역할 색 톤 윤곽 판. 글자와 줄어드는 막대는 눌릴 때 두께만큼 함께 내려가는 묶음(Content)에 둔다.
        JellyBoxGraphic plate = JellyStyle.Box(row, "ResetButton", _role);
        _plate = plate;
        RectTransform buttonRect = plate.rectTransform;
        MapUi.Stretch(buttonRect);
        float depth = plate.PressDepth;
        RectTransform content = MapUi.NewRect("Content", buttonRect);
        MapUi.Stretch(content);
        Content = content;
        Button button = buttonRect.gameObject.AddComponent<Button>();
        _button = button;
        button.onClick.AddListener(OnClicked);
        JellyStyle.MakeButton(button, content);

        TMP_Text label = JellyStyle.CreateText(content, "Label", labelText, font, UiText.Body, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        MapUi.Stretch(label.rectTransform);
        label.margin = new Vector4(0f, 0f, 0f, depth);
        JellyStyle.Label(label, _role);
        Label = label;

        // 첫 누름 뒤 3초 동안 줄어드는 막대(몸 안쪽 아래, 버튼 윤곽색)
        JellyBoxGraphic bar = JellyStyle.Box(content, "ConfirmBar", _role);
        Color barColor = GameAssets.UIPalette.Get(_role).Edge;
        bar.SetColors(barColor, barColor);
        bar.Flat = true;
        bar.Highlight = false;
        bar.Radius = 999f;
        bar.raycastTarget = false;
        _confirmBar = bar.rectTransform;
        _confirmBar.anchorMin = _confirmBar.anchorMax = Vector2.zero;
        _confirmBar.pivot = Vector2.zero;
        _confirmBar.anchoredPosition = new Vector2(ConfirmBarInset, depth + ConfirmBarGap);
        _confirmBar.sizeDelta = new Vector2(0f, ConfirmBarHeight);
        _confirmBar.gameObject.SetActive(false);

        // 보이는 동안에는 아래 줄을 누르지 못하게 막는다.
        JellyBoxGraphic bubbleBox = JellyStyle.Box(row, "Bubble", UIRole.Dark);
        RectTransform bubbleRect = bubbleBox.rectTransform;
        bubbleRect.anchorMin = new Vector2(0f, 1f);
        bubbleRect.anchorMax = new Vector2(1f, 1f);
        bubbleRect.pivot = new Vector2(0.5f, 0f);
        bubbleRect.offsetMin = new Vector2(0f, BubbleGap);
        bubbleRect.offsetMax = new Vector2(0f, BubbleGap + BubbleHeight);
        _bubbleText = JellyStyle.CreateText(bubbleRect, "Text", string.Empty, font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        MapUi.Stretch(_bubbleText.rectTransform);
        _bubbleText.margin = new Vector4(0f, 0f, 0f, bubbleBox.PressDepth);
        _bubbleText.textWrappingMode = TextWrappingModes.Normal;
        JellyStyle.Label(_bubbleText, UIRole.Dark);
        _bubble = bubbleRect.gameObject.AddComponent<CanvasGroup>();
        _bubble.alpha = 0f;
        _bubble.blocksRaycasts = false;
    }
}
