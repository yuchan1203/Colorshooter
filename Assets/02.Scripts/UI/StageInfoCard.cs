using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 지도에서 노드를 탭하면 옆에 뜨는 정보 카드: 스테이지 이름, 최고 점수(잠겼으면 여는 조건), 시작 버튼.
// 지도 Content의 자식이라 노드와 함께 스크롤된다. 노드 쪽으로 꼬리를 달고, 폭은 내용에 맞추되 지도 밖으로 나가지 않게 줄인다.
// 언제 열고 닫을지는 StageMapView가 정한다. 연출은 unscaled 시간으로 돈다.
public class StageInfoCard : MonoBehaviour
{
    private const float PaddingX = 28f;
    private const float PaddingTop = 18f;
    private const float PaddingBottom = 22f;
    private const float TitleHeight = 54f;
    private const float DetailHeight = 40f;
    private const float ButtonGap = 14f;
    private const float ButtonWidth = 210f;
    private const float ButtonHeight = 80f;
    private const float MinWidth = 300f;
    private const float MaxWidth = 440f;
    private const float EdgeMargin = 16f;       // 지도 좌우 끝과 띄울 거리
    private const float NodeGap = 8f;           // 노드 가장자리와 꼬리 끝 사이
    private const float TailLength = 24f;
    private const float TailWidth = 40f;
    private const float TailOverlap = 6f;       // 꼬리 밑변을 카드 밑에 숨겨 이음매가 보이지 않게 한다
    private const float CardPixelsPerUnit = 1.7f;
    private const float ButtonPixelsPerUnit = 1.6f;
    private const float ShadowOffset = 8f;

    private const float TitleSize = 44f;
    private const float DetailSize = 30f;
    private const float ButtonTextSize = 40f;
    private const float MinTextScale = 0.75f;   // 지도가 좁아 카드가 줄면 글자를 이만큼까지 줄인다

    private const float OpenDuration = 0.12f;
    private const float CloseDuration = 0.08f;
    private const float OpenScale = 0.85f;
    private const float RiseDistance = 14f;

    // UITheme.BarDark 가운데 색. 꼬리를 카드 바탕과 같은 색으로 칠한다(테마가 없을 때 바탕색으로도 쓴다).
    private static readonly Color CardColor = new Color(0f, 0.282f, 0.537f);
    private static readonly Color DetailColor = new Color(0.74f, 0.86f, 1f);
    private static readonly Color ShadowColor = new Color(0f, 0.04f, 0.12f, 0.3f);
    private static readonly Color ButtonFallbackColor = new Color(0.2f, 0.72f, 0.25f);

    private RectTransform _rect;
    private CanvasGroup _group;
    private RectTransform _tail;
    private TMP_Text _title;
    private TMP_Text _detail;
    private Button _startButton;

    private Vector2 _basePosition;
    private float _room;
    private float _animStart;
    private float _closeFromAlpha;
    private bool _animating;
    private bool _closing;

    public int StageIndex { get; private set; } = -1;

    // 닫히는 중인 카드는 열린 것으로 보지 않는다(같은 노드를 다시 탭하면 새로 연다).
    public bool IsOpen => gameObject.activeSelf && !_closing;

    public event Action<int> StartRequested;

    public static StageInfoCard Create(Transform parent, TMP_FontAsset font, UITheme theme)
    {
        RectTransform rect = NewRect("InfoCard", parent);
        // 노드와 같이 Content 아래 끝 가운데를 기준점으로 쓴다.
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        StageInfoCard card = rect.gameObject.AddComponent<StageInfoCard>();
        card.Build(rect, font, theme);
        rect.gameObject.SetActive(false);
        return card;
    }

    // canStart가 false면 시작 버튼 없이 이름과 안내 한 줄만 보인다.
    // nodeCenter·nodeRadius는 Content 기준 노드 위치와 반지름, mapWidth는 지도(Content) 폭이다.
    public void Show(int stageIndex, string title, string detail, bool canStart,
        Vector2 nodeCenter, float nodeRadius, bool onRight, float mapWidth, bool animate)
    {
        StageIndex = stageIndex;
        gameObject.SetActive(true);
        _closing = false;
        _group.blocksRaycasts = true;

        // 노드 쪽 가장자리를 기준점으로 둔다. 커지는 연출이 노드에서 나오는 것처럼 보이고, 폭이 바뀌어도 꼬리 쪽은 그대로다.
        float side = onRight ? 1f : -1f;
        float edge = nodeRadius + NodeGap + TailLength - TailOverlap;
        _rect.pivot = new Vector2(onRight ? 0f : 1f, 0.5f);
        _basePosition = nodeCenter + new Vector2(side * edge, 0f);
        _room = mapWidth * 0.5f - EdgeMargin - side * _basePosition.x;

        _tail.anchorMin = _tail.anchorMax = new Vector2(onRight ? 0f : 1f, 0.5f);
        _tail.anchoredPosition = new Vector2(-side * (TailLength * 0.5f - TailOverlap), 0f);
        _tail.localScale = new Vector3(-side, 1f, 1f);

        SetContent(title, detail, canStart);

        if (animate)
        {
            _animating = true;
            _animStart = Time.unscaledTime;
            ApplyOpen(0f);
        }
        else
        {
            _animating = false;
            ApplyOpen(1f);
        }
    }

    public void Hide(bool animate)
    {
        if (!gameObject.activeSelf || _closing) return;

        if (!animate)
        {
            Close();
            return;
        }

        _closing = true;
        _animating = true;
        _animStart = Time.unscaledTime;
        _closeFromAlpha = _group.alpha;
        _group.blocksRaycasts = false;
    }

    private void Update()
    {
        if (!_animating) return;

        float elapsed = Time.unscaledTime - _animStart;
        if (_closing)
        {
            float t = Mathf.Clamp01(elapsed / CloseDuration);
            _group.alpha = _closeFromAlpha * (1f - t);
            if (t >= 1f) Close();
            return;
        }

        float open = Mathf.Clamp01(elapsed / OpenDuration);
        ApplyOpen(open);
        if (open >= 1f) _animating = false;
    }

    // 0 → 1: 조금 작고 낮은 자리에서 커지며 떠오른다. 투명도는 조금 먼저 다 찬다.
    private void ApplyOpen(float t)
    {
        float eased = 1f - Mathf.Pow(1f - t, 3f);
        _rect.localScale = Vector3.one * Mathf.Lerp(OpenScale, 1f, eased);
        _rect.anchoredPosition = _basePosition + Vector2.down * (RiseDistance * (1f - eased));
        _group.alpha = Mathf.Clamp01(t * 1.6f);
    }

    private void Close()
    {
        _closing = false;
        _animating = false;
        StageIndex = -1;
        gameObject.SetActive(false);
    }

    private void SetContent(string title, string detail, bool canStart)
    {
        _title.text = title;
        _detail.text = detail;
        _startButton.gameObject.SetActive(canStart);

        float textWidth = Mathf.Max(PreferredWidth(_title, title, TitleSize), PreferredWidth(_detail, detail, DetailSize));
        if (canStart) textWidth = Mathf.Max(textWidth, ButtonWidth);
        float width = Mathf.Min(Mathf.Clamp(textWidth + PaddingX * 2f, MinWidth, MaxWidth), _room);
        float height = PaddingTop + TitleHeight + DetailHeight + (canStart ? ButtonGap + ButtonHeight : 0f) + PaddingBottom;
        _rect.sizeDelta = new Vector2(width, height);
    }

    // 자동 크기 맞춤을 잠시 끄고 원래 글자 크기로 잰다.
    private static float PreferredWidth(TMP_Text text, string content, float size)
    {
        text.enableAutoSizing = false;
        text.fontSize = size;
        float width = text.GetPreferredValues(content).x;
        text.enableAutoSizing = true;
        return width;
    }

    // 시작 버튼은 클릭음 대신 시작 소리만 낸다. UiAudio는 씬이 바뀌어도 남아 소리가 게임 화면까지 이어진다.
    private void OnStartClicked()
    {
        if (!IsOpen || StageIndex < 0) return;

        UiAudio.Play(SfxId.UiStageStart);
        StartRequested?.Invoke(StageIndex);
    }

    private void Build(RectTransform rect, TMP_FontAsset font, UITheme theme)
    {
        _rect = rect;
        _group = rect.gameObject.AddComponent<CanvasGroup>();

        // 그리는 순서: 그림자 → 꼬리 → 바탕 → 글자 → 버튼. 꼬리 밑변은 바탕에 가려진다.
        Image shadow = NewImage("Shadow", rect, ShadowColor, false);
        Fill(shadow.rectTransform, new Vector2(0f, -ShadowOffset));

        _tail = NewRect("Tail", rect);
        _tail.pivot = new Vector2(0.5f, 0.5f);
        _tail.sizeDelta = new Vector2(TailLength, TailWidth);
        TriangleGraphic tail = _tail.gameObject.AddComponent<TriangleGraphic>();
        tail.color = CardColor;
        tail.raycastTarget = false;

        // 바탕은 눌림을 받아 카드 아래 노드나 지도 빈 곳이 눌리지 않게 막는다.
        Image background = NewImage("Background", rect, CardColor, true);
        Fill(background.rectTransform, Vector2.zero);
        if (theme != null)
        {
            UIThemeStyle.SetSliced(background, theme.BarDark, Color.white, CardPixelsPerUnit);
            UIThemeStyle.SetSliced(shadow, theme.BarDark, ShadowColor, CardPixelsPerUnit);
        }

        _title = NewText("Title", rect, font, TitleSize, Color.white);
        TopRow(_title.rectTransform, PaddingTop, TitleHeight);
        _detail = NewText("Detail", rect, font, DetailSize, DetailColor);
        TopRow(_detail.rectTransform, PaddingTop + TitleHeight, DetailHeight);

        RectTransform buttonRect = NewRect("StartButton", rect);
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0f);
        buttonRect.pivot = new Vector2(0.5f, 0f);
        buttonRect.anchoredPosition = new Vector2(0f, PaddingBottom);
        buttonRect.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);
        Image buttonImage = buttonRect.gameObject.AddComponent<Image>();
        buttonImage.color = ButtonFallbackColor;
        if (theme != null) UIThemeStyle.SetSliced(buttonImage, theme.ButtonGreen, Color.white, ButtonPixelsPerUnit);
        _startButton = buttonRect.gameObject.AddComponent<Button>();
        _startButton.targetGraphic = buttonImage;
        _startButton.onClick.AddListener(OnStartClicked);

        TMP_Text label = NewText("Label", buttonRect, font, ButtonTextSize, Color.white);
        label.text = "시작";
        // 버튼 그림 아래쪽 두께만큼 글자를 살짝 올린다.
        Fill(label.rectTransform, new Vector2(0f, 3f));
    }

    private void TopRow(RectTransform rect, float top, float height)
    {
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(PaddingX, -(top + height));
        rect.offsetMax = new Vector2(-PaddingX, -top);
    }

    // 지도는 씬에 저장되지 않으므로 카드도 저장하지 않는다.
    private static RectTransform NewRect(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.hideFlags = HideFlags.DontSaveInEditor;
        obj.transform.SetParent(parent, false);
        return (RectTransform)obj.transform;
    }

    private static Image NewImage(string name, Transform parent, Color color, bool raycast)
    {
        Image image = NewRect(name, parent).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = raycast;
        return image;
    }

    private static TMP_Text NewText(string name, Transform parent, TMP_FontAsset font, float size, Color color)
    {
        TextMeshProUGUI text = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) text.font = font;
        text.fontSize = size;
        text.fontSizeMax = size;
        text.fontSizeMin = size * MinTextScale;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.richText = false;
        return text;
    }

    private static void Fill(RectTransform rect, Vector2 offset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offset;
        rect.offsetMax = offset;
    }
}
