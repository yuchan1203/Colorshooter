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
    private const float TitleExtraLine = 50f;  // 제목이 두 줄이 되면 늘어나는 높이
    private const float ButtonGap = 14f;
    private const float IconRow = 70f;          // 소개 요소 그림 줄(H-1)
    private const float IconSize = 62f;
    private const float ButtonWidth = 190f;
    private const float ButtonHeight = 104f;
    private const float ButtonSink = 10f;       // 시작 슬라임의 그림자 자리를 아래 여백에 묻는다
    private const float ButtonEyeDrop = 0.18f;  // 배에 글자를 얹으려고 눈을 위로 올린다
    private const float MinWidth = 300f;
    private const float MaxWidth = 440f;
    private const float EdgeMargin = 16f;       // 지도 좌우 끝과 띄울 거리
    private const float NodeGap = 8f;           // 노드 가장자리와 꼬리 끝 사이

    // 꼬리: 윤곽색 삼각형 위에 바탕색 삼각형을 겹쳐 꼬리에도 윤곽을 두른다. 둘 다 밑변을 카드 안에 묻어
    // 바탕색 삼각형이 카드 윤곽을 덮으므로 카드와 꼬리가 한 판으로 이어진다.
    private const float TailLength = 30f;       // 카드 가장자리에서 꼬리 끝까지
    private const float TailWidth = 48f;        // 윤곽 삼각형 밑변
    private const float TailOverlap = 8f;       // 윤곽 삼각형 밑변을 카드 윤곽 안에 묻는 깊이(카드 윤곽 두께보다 얕게)
    private const float TailOutline = 8f;
    private const float TailFillOverlap = 14f;  // 바탕 삼각형 밑변은 카드 윤곽을 지나 바탕까지 들어간다

    private const float TitleSize = UiText.Body;
    private const float DetailSize = UiText.Small;
    private const float LockSize = 44f;        // 잠긴 스테이지 이름 왼쪽 자물쇠
    private const float LockGap = 10f;
    private const float MinTextScale = 0.75f;   // 지도가 좁아 카드가 줄면 글자를 이만큼까지 줄인다

    private const float OpenDuration = 0.12f;
    private const float CloseDuration = 0.08f;
    private const float OpenScale = 0.85f;
    private const float RiseDistance = 14f;

    private RectTransform _rect;
    private CanvasGroup _group;
    private JellyBoxGraphic _background;
    private RectTransform _tail;
    private TMP_Text _title;
    private TMP_Text _detail;
    private IconGraphic _lock;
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

    public static StageInfoCard Create(Transform parent, TMP_FontAsset font)
    {
        RectTransform rect = MapUi.NewRect("InfoCard", parent);
        // 노드와 같이 Content 아래 끝 가운데를 기준점으로 쓴다.
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        StageInfoCard card = rect.gameObject.AddComponent<StageInfoCard>();
        card.Build(rect, font);
        rect.gameObject.SetActive(false);
        return card;
    }

    // canStart가 false면 시작 버튼 없이 이름과 안내 한 줄만 보인다.
    // nodeCenter·nodeRadius는 Content 기준 노드 위치와 반지름, mapWidth는 지도(Content) 폭이다.
    // introKeys: 이 스테이지가 소개하는 요소(안내 카드 키). 열린 스테이지에서만 작은 그림으로 보인다.
    public void Show(int stageIndex, string title, string detail, bool canStart, bool locked, IReadOnlyList<string> introKeys,
        Vector2 nodeCenter, float nodeRadius, bool onRight, float mapWidth, bool animate)
    {
        StageIndex = stageIndex;
        gameObject.SetActive(true);
        _closing = false;
        _group.blocksRaycasts = true;

        // 노드 쪽 가장자리를 기준점으로 둔다. 커지는 연출이 노드에서 나오는 것처럼 보이고, 폭이 바뀌어도 꼬리 쪽은 그대로다.
        // 판 아래 두께를 뺀 몸 가운데(꼬리 자리)가 노드 가운데 높이에 오도록 두께의 절반만큼 내린다.
        float side = onRight ? 1f : -1f;
        float edge = nodeRadius + NodeGap + TailLength;
        float depth = _background.Depth;
        _rect.pivot = new Vector2(onRight ? 0f : 1f, 0.5f);
        _basePosition = nodeCenter + new Vector2(side * edge, -depth * 0.5f);
        _room = mapWidth * 0.5f - EdgeMargin - side * _basePosition.x;

        // 꼬리 묶음의 +x가 노드 쪽을 향하게 뒤집는다.
        _tail.anchorMin = _tail.anchorMax = new Vector2(onRight ? 0f : 1f, 0.5f);
        _tail.anchoredPosition = new Vector2(0f, depth * 0.5f);
        _tail.localScale = new Vector3(-side, 1f, 1f);

        SetIcons(canStart ? introKeys : null);
        SetContent(title, detail, canStart, locked);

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

    private void SetContent(string title, string detail, bool canStart, bool locked)
    {
        // 제목은 어절 단위로 줄바꿈한다. 한 줄에 들어가면 한 줄, 카드 최대 폭에도 안 들어가면 두 줄이다.
        // (TMP는 한글을 낱자 단위로 끊으므로 어절마다 <nobr>로 묶는다.) 한 어절이 폭보다 길면 글자 크기가 줄어든다.
        _title.text = Wrapped(title);
        _detail.text = detail;
        _startButton.gameObject.SetActive(canStart);

        _detail.gameObject.SetActive(detail.Length > 0);
        float titleWidth = PreferredWidth(_title, _title.text, TitleSize);
        float lockSpace = locked ? LockSize + LockGap : 0f;
        _lock.gameObject.SetActive(locked);

        float maxWidth = Mathf.Min(MaxWidth, _room);
        float available = maxWidth - PaddingX * 2f - lockSpace;
        bool twoLines = titleWidth > available;
        float titleHeight = TitleHeight + (twoLines ? TitleExtraLine : 0f);
        float detailTop = PaddingTop + titleHeight;
        TopRow(_title.rectTransform, PaddingTop, titleHeight);
        TopRow(_detail.rectTransform, detailTop, DetailHeight);
        TopRow(_icons, detailTop + (detail.Length > 0 ? DetailHeight : 0f), IconRow);
        // 자물쇠가 있으면 제목 칸의 왼쪽을 그만큼 비운다.
        _title.rectTransform.offsetMin = new Vector2(PaddingX + lockSpace, _title.rectTransform.offsetMin.y);

        float textWidth = Mathf.Max(Mathf.Min(titleWidth, available) + lockSpace, detail.Length > 0 ? PreferredWidth(_detail, detail, DetailSize) : 0f);
        if (canStart) textWidth = Mathf.Max(textWidth, ButtonWidth);
        textWidth = Mathf.Max(textWidth, _iconCount * IconRow);
        float width = Mathf.Min(Mathf.Clamp(textWidth + PaddingX * 2f, MinWidth, MaxWidth), _room);

        // 자물쇠는 제목 왼쪽, 제목 덩어리의 세로 가운데에 둔다. 한 줄이면 자물쇠와 이름을 한 덩어리로 가운데에 둔다.
        float lockX = twoLines
            ? -width * 0.5f + PaddingX + LockSize * 0.5f
            : -(titleWidth + lockSpace) * 0.5f + LockSize * 0.5f;
        _lock.rectTransform.anchoredPosition = new Vector2(lockX, -(PaddingTop + titleHeight * 0.5f));

        float height = PaddingTop + titleHeight + (detail.Length > 0 ? DetailHeight : 0f) + (_iconCount > 0 ? IconRow : 0f) +
                       (canStart ? ButtonGap + ButtonHeight - ButtonSink : 0f) + PaddingBottom + _background.Depth;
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

    // TMP는 이 프로젝트 설정에서 한글을 낱자 단위로 끊는다. 어절마다 묶어 띄어쓰기에서만 줄이 바뀌게 한다.
    private static string Wrapped(string text)
    {
        return "<nobr>" + text.Replace(" ", "</nobr> <nobr>") + "</nobr>";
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

    private void Build(RectTransform rect, TMP_FontAsset font)
    {
        _rect = rect;
        _group = rect.gameObject.AddComponent<CanvasGroup>();
        UIPalette palette = GameAssets.UIPalette;
        UIRoleColors paper = palette.Get(UIRole.Paper);

        // 그리는 순서: 바탕 → 꼬리 → 글자 → 버튼. 꼬리 밑변은 카드 윤곽을 덮어 카드와 이어진다.
        // 바탕은 눌림을 받아 카드 아래 노드나 지도 빈 곳이 눌리지 않게 막는다.
        _background = MapUi.New<JellyBoxGraphic>("Background", rect);
        _background.Role = UIRole.Paper;
        Fill(_background.rectTransform, Vector2.zero);

        _tail = MapUi.NewRect("Tail", rect);
        _tail.pivot = new Vector2(0.5f, 0.5f);
        _tail.sizeDelta = Vector2.zero;
        BuildTail(_tail, paper);

        _title = NewText("Title", rect, font, TitleSize, paper.Text);
        TopRow(_title.rectTransform, PaddingTop, TitleHeight);
        _title.textWrappingMode = TextWrappingModes.Normal;
        _title.richText = true;
        _detail = NewText("Detail", rect, font, DetailSize, GameAssets.UIPalette.NoteText);
        TopRow(_detail.rectTransform, PaddingTop + TitleHeight, DetailHeight);
        _lock = MapUi.New<IconGraphic>("Lock", rect);
        _lock.IconShape = IconGraphic.Shape.Padlock;
        _lock.color = paper.Text;
        _lock.raycastTarget = false;
        _lock.rectTransform.anchorMin = _lock.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        _lock.rectTransform.sizeDelta = Vector2.one * LockSize;
        _lock.gameObject.SetActive(false);
        _font = font;
        _icons = MapUi.NewRect("Icons", rect);
        TopRow(_icons, PaddingTop + TitleHeight + DetailHeight, IconRow);

        // 시작: 주 행동 색 슬라임. 그림자가 판에 붙은 채 출렁인다.
        SlimeView slime = SlimeUi.CreateButton(rect, "StartButton", new Vector2(ButtonWidth, ButtonHeight), ButtonEyeDrop, "시작",
            font, UiText.Body, out _startButton);
        RectTransform buttonRect = slime.Root;
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0.5f, 0f);
        buttonRect.anchoredPosition = new Vector2(0f, _background.Depth + PaddingBottom - ButtonSink);
        _startButton.onClick.AddListener(OnStartClicked);
    }

    // 꼬리 묶음의 원점은 카드 가장자리이고 +x가 노드 쪽이다. 윤곽 삼각형과 바탕 삼각형의 비스듬한 변이 나란하도록
    // 바탕 삼각형 끝을 윤곽 두께 / sin(반꼭지각)만큼 물린다.
    private static void BuildTail(RectTransform tail, UIRoleColors colors)
    {
        float outerLength = TailLength + TailOverlap;
        float slope = TailWidth * 0.5f / outerLength;
        float halfAngle = Mathf.Atan(slope);
        float innerLength = TailLength - TailOutline / Mathf.Sin(halfAngle) + TailFillOverlap;

        TailPiece(tail, "Edge", colors.Edge, -TailOverlap, outerLength, TailWidth);
        TailPiece(tail, "Fill", colors.Fill, -TailFillOverlap, innerLength, innerLength * slope * 2f);
    }

    private static void TailPiece(RectTransform tail, string name, Color color, float start, float length, float width)
    {
        TriangleGraphic piece = MapUi.New<TriangleGraphic>(name, tail);
        piece.color = color;
        piece.raycastTarget = false;
        RectTransform rect = piece.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(start, 0f);
        rect.sizeDelta = new Vector2(length, width);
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
