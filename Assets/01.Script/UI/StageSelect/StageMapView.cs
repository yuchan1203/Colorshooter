using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 스테이지 선택 지도. 코드로 생성하며, 에디터에서도 보이지만 씬에는 저장되지 않는다(DontSaveInEditor).
// 모양을 바꾸려면 SerializeField 값을 조정하고 컴포넌트 메뉴의 "Rebuild Map"을 누른다.
// 이 클래스는 지도 틀(스크롤), 길, 노드 탭과 정보 카드(StageInfoCard)를 맡는다.
// 좌표는 StageMapLayout, 배경 풍경은 StageMapScenery, 노드 하나의 그림은 StageMapNode가 맡는다.
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class StageMapView : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private CampaignConfig _campaign;
    [SerializeField] private TMP_FontAsset _font;

    [Header("Layout")]
    [SerializeField] private float _nodeSpacing = 260f;
    [SerializeField] private float _curveAmplitude = 300f;
    [SerializeField] private float _bottomMargin = 300f;
    [SerializeField] private float _topMargin = 420f;
    [SerializeField] private float _nodeSize = 150f;
    [SerializeField] private float _pathWidth = 100f;
    [Tooltip("깬 길이 안 깬 길로 그라데이션되는 길이(px). 도전할 노드를 가운데로 둔다")]
    [SerializeField] private float _pathFadeLength = 312f;

    private const string RootName = "MapRoot";

    // 길은 테두리 → 바탕 → 깬 구간(금색) 세 겹이다. 깬 구간은 1번부터 도전할 스테이지까지만 칠한다.
    private const float PathOutlineExtra = 28f;
    private const float PathDoneInset = 22f;

    // 화면 밖 노드의 별은 움직이지 않는다. 가장자리에서 멈춘 별이 보이지 않게 조금 넉넉히 본다.
    private const float TwinkleMargin = 200f;

    // 카드를 열고 닫는 탭은 클릭음을 아주 작게 낸다. 잠긴 노드는 거부음만 낸다.
    private const float CardTapVolume = 0.5f;

    private readonly List<StageMapNode> _nodes = new List<StageMapNode>();
    private readonly List<Vector2> _pathPoints = new List<Vector2>();
    private StageMapLayout _layout;
    private ScrollRect _scroll;
    private RectTransform _viewport;
    private RectTransform _content;
    private PathGraphic _pathOutline;
    private PathGraphic _pathBase;
    private PathGraphic _pathDone;
    private StageInfoCard _card;
    private RectTransform _cover;      // 공개되지 않은 막을 가리는 구름(모두 공개되면 null)
    private int _revealedActs;
    private float _visibleHeight;      // 스크롤되는 지도의 높이(구름 띠 위에서 끝난다)
    private StageMapNode _shaking;
    private bool _pendingFocus;

    private int StageCount => CampaignProgress.TotalStages;

    private bool IsBossStage(int index)
    {
        StageConfig stage = _campaign != null ? _campaign.GetStage(index) : null;
        // 준비 중인 칸은 데이터가 없으므로 번호로 정한다(5의 배수, GameDesign 5.4).
        return stage != null ? stage.Kind == StageKind.Boss : CampaignProgress.IsBossNumber(index + 1);
    }

    private void OnEnable()
    {
        UIPalette.Changed += ApplyPathColors;
        Build();
    }

    private void OnDisable()
    {
        UIPalette.Changed -= ApplyPathColors;
        ClearMap();
    }

    // 인스펙터에서 길 색·그라데이션 길이를 바꾸면 지도를 다시 만들지 않고 길만 다시 칠한다.
    private void OnValidate()
    {
        if (Application.isPlaying) ApplyPathColors();
    }

    private void ApplyPathColors()
    {
        if (_pathOutline == null) return;
        UIPalette palette = GameAssets.UIPalette;
        _pathOutline.color = palette.PathOutline;
        _pathBase.color = palette.PathBase;
        UpdateDonePath();
    }

    [ContextMenu("Rebuild Map")]
    private void Rebuild()
    {
        Build();
    }

    public void Refresh()
    {
        if (_nodes.Count == 0) return;

        int focus = GetFocusIndex();
        foreach (StageMapNode node in _nodes) ApplyState(node, focus);
        UpdateDonePath();
        if (_card != null && _card.IsOpen) OpenCard(_card.StageIndex, false);
    }

    private void Update()
    {
        if (!Application.isPlaying || _nodes.Count == 0) return;

        if (_pendingFocus)
        {
            _pendingFocus = false;
            Canvas.ForceUpdateCanvases();
            int focus = GetFocusIndex();
            FocusOn(focus);
            // 들어오면 도전할 스테이지의 카드를 열어 둔다. 이어서 할 스테이지는 시작 버튼 한 번으로 들어간다.
            OpenCard(focus, true);
        }

        if (_shaking != null && !_shaking.UpdateShake()) _shaking = null;
        UpdateTwinkles();
    }

    // 그리는 순서: 배경 풍경 → 길 → 길 양 끝을 덮는 부두·구름 → 노드 → 정보 카드
    // 풍경과 길은 움직이지 않으므로 하위 Canvas(Scenery)에 따로 둔다. 노드가 매 프레임 숨쉬고 별이 반짝여도
    // 풍경 200여 개를 다시 묶지 않는다.
    private void Build()
    {
        ClearMap();
        if (!isActiveAndEnabled) return;

        _layout = new StageMapLayout(StageCount, _nodeSpacing, _curveAmplitude, _bottomMargin, _topMargin, _nodeSize);

        // 공개됐지만 연출을 못 본 막은 연출 없이 열고 본 것으로 친다(연출은 결과 팝업에서 한다, 5.2).
        if (Application.isPlaying) CampaignProgress.SettleUnseenActs();
        _revealedActs = CampaignProgress.RevealedActs;
        _visibleHeight = _layout.VisibleHeight(_revealedActs);

        BuildScroll();
        RectTransform scenery = MapUi.NewRect("Scenery", _content);
        MapUi.Stretch(scenery);
        scenery.gameObject.AddComponent<Canvas>();
        StageMapScenery.BuildUnderPath(scenery, _layout);
        BuildPath(scenery);
        StageMapScenery.BuildOverPath(scenery, _layout);
        for (int i = 0; i < StageCount; i++)
        {
            StageMapNode node = StageMapNode.Create(_content, _layout, i, IsBossStage(i), _font, OnNodeClicked);
            if (!CampaignProgress.IsActRevealed(CampaignProgress.ActOfStage(i))) node.Root.gameObject.SetActive(false);
            _nodes.Add(node);
        }
        _cover = StageMapCover.Build(_content, _layout, _revealedActs);

        // 노드보다 나중에 만들어 노드 위에 그린다.
        _card = StageInfoCard.Create(_content, _font);
        _card.StartRequested += StartStage;

        Refresh();
        _pendingFocus = true;
    }

    // MapRoot(빈 곳 탭을 받는 투명 바탕 + ScrollRect) → Viewport(가림) → Content(지도 전체, 위 끝 기준)
    private void BuildScroll()
    {
        RectTransform root = MapUi.NewRect(RootName, transform);
        MapUi.Stretch(root);
        Image hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        _scroll = root.gameObject.AddComponent<ScrollRect>();

        _viewport = MapUi.NewRect("Viewport", root);
        MapUi.Stretch(_viewport);
        _viewport.gameObject.AddComponent<RectMask2D>();

        _content = MapUi.NewRect("Content", _viewport);
        _content.anchorMin = new Vector2(0f, 1f);
        _content.anchorMax = new Vector2(1f, 1f);
        _content.pivot = new Vector2(0.5f, 1f);
        _content.anchoredPosition = Vector2.zero;
        _content.sizeDelta = new Vector2(0f, _visibleHeight);

        _scroll.viewport = _viewport;
        _scroll.content = _content;
        _scroll.horizontal = false;
        _scroll.vertical = true;
        _scroll.movementType = ScrollRect.MovementType.Elastic;
        _scroll.elasticity = 0.08f;
        _scroll.decelerationRate = 0.135f;
        _scroll.scrollSensitivity = 60f;
    }

    private void ClearMap()
    {
        _nodes.Clear();
        _pathPoints.Clear();
        _pathDone = null;
        _card = null;
        _cover = null;
        _shaking = null;

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.name != RootName) continue;

            // CanvasRenderer가 살아 있을 때 RectMask2D/그래픽이 해제되도록 먼저 비활성화한다.
            // (바로 파괴하면 MissingComponentException이 난다)
            child.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(child.gameObject);
            else DestroyImmediate(child.gameObject);
        }
    }

    private void BuildPath(RectTransform parent)
    {
        _pathPoints.AddRange(_layout.RoadPoints());

        UIPalette palette = GameAssets.UIPalette;
        _pathOutline = MapUi.NewPath("PathOutline", parent, _pathPoints, _pathWidth + PathOutlineExtra, palette.PathOutline);
        _pathBase = MapUi.NewPath("PathBase", parent, _pathPoints, _pathWidth, palette.PathBase);
        _pathDone = MapUi.NewPath("PathDone", parent, _pathPoints, _pathWidth - PathDoneInset, palette.PathDone);
    }

    private void UpdateDonePath()
    {
        if (_pathDone == null) return;

        // 깬 길은 도전할 노드까지 이어지고, 그 노드를 가운데로 한 구간에서 안 깬 길 색으로 그라데이션된다.
        int reached = Mathf.Min(CampaignProgress.ClearedCount, StageCount - 1);
        float limit = _layout.NodeY(reached);
        float half = _pathFadeLength * 0.5f;
        List<Vector2> done = new List<Vector2>();
        float length = 0f, fadeFrom = 0f;
        for (int i = 0; i < _pathPoints.Count; i++)
        {
            Vector2 point = _pathPoints[i];
            if (point.y > limit + half) break;
            if (i > 0) length += Vector2.Distance(_pathPoints[i - 1], point);
            if (point.y < limit - half) fadeFrom = length;
            done.Add(point);
        }

        _pathDone.SetPath(done, _pathWidth - PathDoneInset, GameAssets.UIPalette.PathDone);
        _pathDone.SetFade(fadeFrom, length);
    }

    // 현재 도전할 스테이지: 아직 깨지 않은 첫 스테이지 (준비 중이면 마지막 제작 스테이지)
    private int GetFocusIndex()
    {
        int focus = Mathf.Min(CampaignProgress.ClearedCount, StageCount - 1);
        while (focus > 0 && (_campaign == null || _campaign.GetStage(focus) == null)) focus--;
        return focus;
    }

    private void ApplyState(StageMapNode node, int focusIndex)
    {
        StageConfig stage = _campaign != null ? _campaign.GetStage(node.Index) : null;
        bool ready = stage != null;
        bool unlocked = ready && CampaignProgress.IsUnlocked(node.Index);
        bool cleared = unlocked && CampaignProgress.IsCleared(node.Index);
        int stars = cleared ? CampaignProgress.GetStars(node.Index) : 0;
        node.Apply(ready, unlocked, cleared, stars, node.Index == focusIndex);
    }

    private void FocusOn(int index)
    {
        float viewportHeight = _viewport.rect.height;
        float scrollable = _visibleHeight - viewportHeight;
        if (scrollable <= 0f)
        {
            _scroll.verticalNormalizedPosition = 0f;
            return;
        }

        float y = _layout.NodeY(Mathf.Clamp(index, 0, StageCount - 1));
        _scroll.verticalNormalizedPosition = Mathf.Clamp01((y - viewportHeight * 0.45f) / scrollable);
    }

    // 노드를 탭하면 옆에 정보 카드를 연다. 같은 노드를 다시 탭하면 닫고, 다른 노드를 탭하면 카드가 그 노드로 옮겨 간다.
    // 게임은 카드의 시작 버튼으로만 시작한다. 노드에서 시작한 끌기는 지도 스크롤이 되어 여기까지 오지 않는다.
    private void OnNodeClicked(int index)
    {
        if (!Application.isPlaying || _card == null) return;

        if (_card.IsOpen && _card.StageIndex == index)
        {
            _card.Hide(true);
            UiAudio.Play(SfxId.UiClick, 1f, CardTapVolume);
            return;
        }

        OpenCard(index, true);
        if (CanStart(index))
        {
            UiAudio.Play(SfxId.UiClick, 1f, CardTapVolume);
            return;
        }

        // 잠긴 노드는 좌우로 흔들린다. 한 번에 한 노드만 흔든다.
        _shaking?.StopShake();
        _shaking = _nodes[index];
        _shaking.StartShake();
        UiAudio.Play(SfxId.UiLocked);
    }

    // 지도 빈 곳을 탭하면 카드를 닫는다. 끌기는 클릭이 되지 않고, 카드 바탕을 누른 것은 무시한다.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (_card == null || !_card.IsOpen || eventData.dragging) return;
        bool onCover = _cover != null && eventData.rawPointerPress != null && eventData.rawPointerPress.transform.IsChildOf(_cover);
        if (_scroll == null || (eventData.rawPointerPress != _scroll.gameObject && !onCover)) return;

        _card.Hide(true);
    }

    private void OpenCard(int index, bool animate)
    {
        if (_card == null || index < 0 || index >= _nodes.Count) return;

        StageMapNode node = _nodes[index];
        DescribeStage(index, out string title, out string detail, out bool canStart);
        StageConfig stage = _campaign != null ? _campaign.GetStage(index) : null;
        _card.Show(index, title, detail, canStart, IntroCards.KeysFor(stage), node.Position, node.Radius, CardOnRight(node),
            _content.rect.width, animate);
    }

    private void DescribeStage(int index, out string title, out string detail, out bool canStart)
    {
        StageConfig stage = _campaign != null ? _campaign.GetStage(index) : null;
        canStart = CanStart(index);
        if (stage == null)
        {
            title = "준비 중";
            detail = "아직 만들고 있는 스테이지예요";
            return;
        }

        title = stage.StageName;
        if (!canStart)
        {
            // N번은 N-1번을 클리어하면 열린다. index는 0부터라 바로 앞 스테이지 번호와 같다.
            detail = $"잠김 · {index}번을 클리어하면 열려요";
            return;
        }

        int best = CampaignProgress.GetBestScore(index);
        detail = best > 0 ? $"최고 {best:N0}" : "기록 없음";
    }

    private bool CanStart(int index)
    {
        return _campaign != null && _campaign.GetStage(index) != null && CampaignProgress.IsUnlocked(index);
    }

    // 노드가 지도 왼쪽에 있으면 오른쪽에, 오른쪽에 있으면 왼쪽에 카드를 놓는다.
    // 가운데 노드는 다음 스테이지의 반대쪽에 놓아 이어지는 길을 가리지 않는다.
    private bool CardOnRight(StageMapNode node)
    {
        if (node.Position.x < -1f) return true;
        if (node.Position.x > 1f) return false;

        float next = node.Index + 1 < StageCount
            ? _layout.PathX(_layout.NodeY(node.Index + 1))
            : -_layout.PathX(_layout.NodeY(node.Index - 1));
        return next < 0f;
    }

    private void StartStage(int index)
    {
        if (!Application.isPlaying || !CanStart(index)) return;

        CampaignProgress.SelectedStageIndex = index;
        SceneManager.LoadScene(CampaignProgress.GameSceneName);
    }

    // 화면에 보이는 노드의 얻은 별만 반짝인다.
    private void UpdateTwinkles()
    {
        Rect view = _viewport.rect;
        foreach (StageMapNode node in _nodes)
        {
            float y = _viewport.InverseTransformPoint(node.Root.position).y;
            node.SetTwinkling(y > view.yMin - TwinkleMargin && y < view.yMax + TwinkleMargin);
        }
    }
}
