using System;
using System.Collections.Generic;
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
    private const float IconRow = 70f;          // 소개 요소 그림 줄(H-1)
    private const float IconSize = 62f;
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
    private RectTransform _icons;
    private TMP_FontAsset _font;
    private int _iconCount;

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
        RectTransform rect = MapUi.NewRect("InfoCard", parent);
        // 노드와 같이 Content 아래 끝 가운데를 기준점으로 쓴다.
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        StageInfoCard card = rect.gameObject.AddComponent<StageInfoCard>();
        card.Build(rect, font, theme);
        rect.gameObject.SetActive(false);
        return card;
    }

    // canStart가 false면 시작 버튼 없이 이름과 안내 한 줄만 보인다.
    // nodeCenter·nodeRadius는 Content 기준 노드 위치와 반지름, mapWidth는 지도(Content) 폭이다.
    // introKeys: 이 스테이지가 소개하는 요소(안내 카드 키). 열린 스테이지에서만 작은 그림으로 보인다.
    public void Show(int stageIndex, string title, string detail, bool canStart, IReadOnlyList<string> introKeys,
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

        SetIcons(canStart ? introKeys : null);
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
        textWidth = Mathf.Max(textWidth, _iconCount * IconRow);
        float width = Mathf.Min(Mathf.Clamp(textWidth + PaddingX * 2f, MinWidth, MaxWidth), _room);
        float height = PaddingTop + TitleHeight + DetailHeight + (_iconCount > 0 ? IconRow : 0f) +
                       (canStart ? ButtonGap + ButtonHeight : 0f) + PaddingBottom;
        _rect.sizeDelta = new Vector2(width, height);
    }

    // 소개 요소마다 안내 카드의 대표 그림 하나를 가운데 정렬로 늘어놓는다.
    private void SetIcons(IReadOnlyList<string> keys)
    {
        // Destroy는 프레임 끝에 지우므로 옛 칸이 아직 자식으로 남는다. 새로 만든 칸만 모아 늘어놓는다.
        for (int i = _icons.childCount - 1; i >= 0; i--) Destroy(_icons.GetChild(i).gameObject);
        List<RectTransform> cells = new List<RectTransform>();
        if (keys != null)
        {
            foreach (string key in keys)
            {
                IntroCards.Entry entry = IntroCards.Find(key);
                if (entry == null) continue;
                RectTransform cell = MapUi.NewRect("Icon_" + key, _icons);
                cell.sizeDelta = new Vector2(IconSize, IconSize);
                IntroCardView.BuildIcon(cell, entry, IconSize, _font);
                cells.Add(cell);
            }
        }
        _iconCount = cells.Count;
        for (int i = 0; i < cells.Count; i++)
        {
            cells[i].anchorMin = cells[i].anchorMax = new Vector2(0.5f, 0.5f);
            cells[i].anchoredPosition = new Vector2((i - (_iconCount - 1) * 0.5f) * IconRow, 0f);
        }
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

    // 시작의 결정감은 게임 화면의 인트로 소리가 맡는다. 긴 시작 소리를 따로 내면 인트로 소리와 겹친다.
    private void OnStartClicked()
    {
        if (!IsOpen || StageIndex < 0) return;

        UiAudio.Click();
        StartRequested?.Invoke(StageIndex);
    }

    private void Build(RectTransform rect, TMP_FontAsset font, UITheme theme)
    {
        _rect = rect;
        _group = rect.gameObject.AddComponent<CanvasGroup>();

        // 그리는 순서: 그림자 → 꼬리 → 바탕 → 글자 → 버튼. 꼬리 밑변은 바탕에 가려진다.
        Image shadow = MapUi.NewImage("Shadow", rect, null, ShadowColor);
        Fill(shadow.rectTransform, new Vector2(0f, -ShadowOffset));

        _tail = MapUi.NewRect("Tail", rect);
        _tail.pivot = new Vector2(0.5f, 0.5f);
        _tail.sizeDelta = new Vector2(TailLength, TailWidth);
        TriangleGraphic tail = _tail.gameObject.AddComponent<TriangleGraphic>();
        tail.color = CardColor;
        tail.raycastTarget = false;

        // 바탕은 눌림을 받아 카드 아래 노드나 지도 빈 곳이 눌리지 않게 막는다.
        Image background = MapUi.NewImage("Background", rect, null, CardColor, true);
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
        _font = font;
        _icons = MapUi.NewRect("Icons", rect);
        TopRow(_icons, PaddingTop + TitleHeight + DetailHeight, IconRow);

        RectTransform buttonRect = MapUi.NewRect("StartButton", rect);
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

    // 지도가 좁아 카드가 줄면 글자도 MinTextScale까지 줄어든다.
    private static TMP_Text NewText(string name, Transform parent, TMP_FontAsset font, float size, Color color)
    {
        TextMeshProUGUI text = MapUi.New<TextMeshProUGUI>(name, parent);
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
