using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 목록형 팝업(통계, 퀘스트·업적, 환경설정, 업그레이드)의 공용 틀.
// 줄은 처음 열 때 BuildList로 만들고 아래에 더 있음 표시(ScrollMoreHint)를 붙인다. 열 때마다 RefreshList로 값을 다시 읽고
// 맨 위에서 시작한다. 줄을 만드는 도우미(목록 줄 판, 왼쪽 맞춤 글자, 납작한 막대)도 여기 둔다.
public abstract class ListPopup : PopupBase
{
    [SerializeField] protected TMP_Text _title;
    [SerializeField] protected ScrollRect _scroll;
    [SerializeField] protected RectTransform _content;

    protected bool IsBuilt { get; private set; }
    protected TMP_FontAsset Font => _title != null ? _title.font : null;

    // 제목 리본 글자
    protected abstract string TitleText { get; }

    // 줄을 만든다. _content가 있을 때 처음 열 때 한 번 부른다.
    protected abstract void BuildList();

    // 열 때마다 값을 다시 읽고 줄을 늘어놓는다.
    protected virtual void RefreshList() { }

    protected sealed override void OnOpened()
    {
        if (!IsBuilt) Build();
        if (_content == null) return;

        RefreshList();
        ScrollToTop();
    }

    // 열 때마다 맨 위에서 시작한다.
    protected virtual void ScrollToTop()
    {
        if (_scroll == null) return;
        _scroll.StopMovement();
        _scroll.verticalNormalizedPosition = 1f;
    }

    private void Build()
    {
        IsBuilt = true;
        if (_title != null)
        {
            _title.text = TitleText;
            JellyStyle.Label(_title, UIRole.Menu);
        }
        if (_content == null) return;

        BuildList();
        if (_scroll != null) ScrollMoreHint.Attach(_scroll);
    }

    // 스크롤 범위가 줄 전체를 덮도록 내용 높이를 맞춘다(내용은 위쪽 기준으로 붙어 있다).
    protected void SetContentHeight(float height)
    {
        _content.sizeDelta = new Vector2(_content.sizeDelta.x, height);
    }

    // 내용 폭에 맞춰 늘어나는 높이 height의 줄(위 끝 기준). 목록 줄 판을 깐다. 세로 자리는 부르는 쪽이 정한다.
    protected RectTransform NewRow(string name, float height, out JellyBoxGraphic plate)
    {
        RectTransform rect = MapUi.NewRect(name, _content);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(0f, height);
        plate = AddRowPlate(rect);
        return rect;
    }

    // 목록 줄 판: 흰 바탕에 연한 윤곽(GameDesign 7.3 글 판 안의 목록 줄). 누름은 받지 않는다.
    protected static JellyBoxGraphic AddRowPlate(RectTransform rect)
    {
        JellyBoxGraphic plate = rect.gameObject.AddComponent<JellyBoxGraphic>();
        plate.SetColors(GameAssets.UIPalette.RowFill, GameAssets.UIPalette.RowEdge);
        plate.raycastTarget = false;
        return plate;
    }

    // 부모 왼쪽 가운데 기준으로 왼쪽 끝을 leftPosition에 둔 한 줄 글자(넘치면 말줄임)
    protected static TMP_Text LeftText(RectTransform parent, string name, TMP_FontAsset font, float size, Color color,
        Vector2 leftPosition, Vector2 boxSize)
    {
        TMP_Text text = JellyStyle.CreateText(parent, name, string.Empty, font, size, color,
            new Vector2(0f, 0.5f), leftPosition, boxSize);
        text.rectTransform.pivot = new Vector2(0f, 0.5f);
        text.rectTransform.anchoredPosition = leftPosition;
        text.alignment = TextAlignmentOptions.Left;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        return text;
    }

    // 부모 왼쪽 가운데 기준으로 왼쪽 끝을 leftPosition에 둔다.
    protected static RectTransform PlaceLeft(RectTransform rect, Vector2 leftPosition, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = leftPosition;
        rect.sizeDelta = size;
        return rect;
    }

    // 끝이 둥근 납작한 막대(진행도·볼륨 막대의 홈과 채움). 두께 없이 그린다.
    protected static JellyBoxGraphic FlatBar(RectTransform rect, UIRole role)
    {
        JellyBoxGraphic bar = rect.gameObject.AddComponent<JellyBoxGraphic>();
        bar.Role = role;
        bar.Flat = true;
        bar.Radius = 999f;
        bar.raycastTarget = false;
        return bar;
    }
}
