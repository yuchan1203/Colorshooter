using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 목록형 팝업(통계, 퀘스트·업적, 환경설정, 업그레이드)의 공용 틀.
// 줄은 처음 열 때 BuildList로 만들고 아래에 더 있음 표시(ScrollMoreHint)를 붙인다. 열 때마다 RefreshList로 값을 다시 읽고
// 맨 위에서 시작한다. 보상을 받는 팝업이 함께 쓰는 하단 [모두 받기] 버튼도 여기서 만든다. 줄을 만드는 도우미(목록 줄 판, 왼쪽 맞춤 글자, 납작한 막대)도 여기 둔다.
public abstract class ListPopup : PopupBase
{
    // [모두 받기] 자리(패널 가운데 기준): 패널 테두리 안쪽 아래. 스크롤 목록은 버튼이 있을 때 ClaimAllListCut만큼 아래를 줄인다.
    // 패널 밖으로 나가지 않아 사라진 자리를 다시 눌러도 어두운 막이 눌려 팝업이 닫히지 않는다.
    private const float ClaimAllY = -610f;
    private const float ClaimAllListCut = 95f;
    private const float ClaimAllHideDuration = 0.16f;

    // 받은 뒤 목록이 자리를 잡는 시간: 받은 줄이 바뀐 모습을 잠깐 보여 준 다음 움직인다. 줄 재정렬과 목록 늘리기가 함께 쓴다.
    protected const float SettleDelay = 0.2f;
    protected const float SettleDuration = 0.3f;

    private static readonly Vector2 ClaimAllSize = new Vector2(630f, 135f);

    [SerializeField] protected TMP_Text _title;
    [SerializeField] protected ScrollRect _scroll;
    [SerializeField] protected RectTransform _content;

    private RectTransform _claimAllRoot;     // 사라지는 배율은 여기에 준다(버튼 배율은 JellyPress가 쓴다)
    private CanvasGroup _claimAllGroup;
    private RectTransform _claimAllButton;
    private Coroutine _claimAllHide;
    private float _listHeight;               // 버튼이 없을 때의 목록 높이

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

    // 하단 [모두 받기]를 만든다. 누르면 버튼 자리를 넘겨 onClick을 부른다. 받기 소리를 따로 내므로 클릭음은 붙이지 않는다.
    protected void BuildClaimAll(Action<RectTransform> onClick)
    {
        _claimAllRoot = MapUi.NewRect("ClaimAll", _panel);
        MapUi.Place(_claimAllRoot, new Vector2(0.5f, 0.5f), new Vector2(0f, ClaimAllY), ClaimAllSize);
        _claimAllGroup = _claimAllRoot.gameObject.AddComponent<CanvasGroup>();

        JellyBoxGraphic box = JellyStyle.Box(_claimAllRoot, "ClaimAllButton", UIRole.Primary);
        _claimAllButton = box.rectTransform;
        MapUi.Stretch(_claimAllButton);

        RectTransform body = MapUi.NewRect("Content", _claimAllButton);
        MapUi.Stretch(body);
        body.offsetMin = new Vector2(0f, box.PressDepth);
        TMP_Text label = JellyStyle.CreateText(body, "Label", "모두 받기", Font, UiText.Title, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, ClaimAllSize);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        JellyStyle.Label(label, UIRole.Primary);

        Button button = box.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => onClick(_claimAllButton));
        JellyStyle.MakeButton(button, body);
        _claimAllRoot.gameObject.SetActive(false);
        if (_scroll != null) _listHeight = ((RectTransform)_scroll.transform).sizeDelta.y;
    }

    // 받을 것이 있으면 [모두 받기]를 보인다. 팝업을 열 때는 바로(instant), 받은 뒤에는 짧게 쪼그라들며 사라진다.
    protected void ShowClaimAll(bool show, bool instant)
    {
        if (_claimAllRoot == null) return;

        if (!show && !instant && isActiveAndEnabled)
        {
            if (_claimAllHide == null && _claimAllRoot.gameObject.activeSelf) _claimAllHide = StartCoroutine(HideClaimAll());
            return;
        }

        if (_claimAllHide != null) StopCoroutine(_claimAllHide);
        _claimAllHide = null;
        ResetClaimAll(show);
        SetListHeight(show ? _listHeight - ClaimAllListCut : _listHeight);
    }

    private void ResetClaimAll(bool show)
    {
        _claimAllRoot.localScale = Vector3.one;
        _claimAllGroup.alpha = 1f;
        _claimAllGroup.blocksRaycasts = true;
        _claimAllRoot.gameObject.SetActive(show);
    }

    private void SetListHeight(float height)
    {
        if (_scroll == null) return;
        RectTransform list = (RectTransform)_scroll.transform;
        list.sizeDelta = new Vector2(list.sizeDelta.x, height);

        // 끝까지 내린 채로 늘어나도 아래에 빈 곳이 드러나지 않게 내용을 함께 내린다.
        float max = Mathf.Max(0f, _content.rect.height - list.rect.height);
        if (_content.anchoredPosition.y > max) _content.anchoredPosition = new Vector2(_content.anchoredPosition.x, max);
    }

    private IEnumerator HideClaimAll()
    {
        _claimAllGroup.blocksRaycasts = false;
        for (float t = 0f; t < ClaimAllHideDuration; t += Time.unscaledDeltaTime)
        {
            float p = t / ClaimAllHideDuration;
            Vector2 s = JellyMotion.Close(p);
            _claimAllRoot.localScale = new Vector3(s.x, s.y, 1f);
            _claimAllGroup.alpha = JellyMotion.CloseAlpha(p);
            yield return null;
        }

        ResetClaimAll(false);
        if (_scroll != null)
        {
            // 줄이 재정렬되는 것과 같은 때에 버튼이 있던 자리까지 목록을 늘린다.
            yield return new WaitForSecondsRealtime(SettleDelay - ClaimAllHideDuration);
            for (float t = 0f; t < SettleDuration; t += Time.unscaledDeltaTime)
            {
                SetListHeight(_listHeight - ClaimAllListCut * (1f - Mathf.SmoothStep(0f, 1f, t / SettleDuration)));
                yield return null;
            }
            SetListHeight(_listHeight);
        }
        _claimAllHide = null;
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
