using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 막 공개 연출(GameDesign 5.2): 막 보스를 처음 깬 판의 결과 팝업 위에서 구름에 가려져 있던 다음 막이 드러난다.
// 스테이지 선택 지도의 부품(풍경 StageMapScenery, 길 StageMapRoad, 노드 StageMapNode, 구름 덮개 StageMapCover)을
// GameScene의 높은 Canvas 위에 다시 만든 읽기 전용 지도다. 열릴 때 만들고 끝나면 지운다.
// 순서: 지도가 나타남 → 구름이 좌우로 갈라짐 → 카메라가 새 막을 따라 올라가며 노드가 차례로 튀어나옴 → 잠깐 머문 뒤 사라짐.
// 모든 시간은 실제 시간이다. Skip()은 끝 상태로 바로 가서 사라지게 한다(건너뛰기 버튼·Esc는 결과 팝업 쪽이 부른다).
public sealed class ActRevealView : MonoBehaviour
{
    public const int SortingOrder = 205;    // 결과 팝업(200) 위, 목표 알림(210) 아래

    private const float FadeInTime = 0.3f;
    private const float PartStart = 0.4f;       // 구름이 갈라지기 시작
    private const float PartTime = 0.8f;
    private const float PanStart = 0.7f;        // 카메라가 올라가기 시작
    private const float PanTime = 2.0f;
    private const float PopTime = 0.45f;
    private const float PopGap = 0.12f;         // 노드가 튀어나오는 최소 간격
    private const float HoldTime = 0.5f;        // 카메라가 멈춘 뒤 머무는 시간
    private const float FadeOutTime = 0.3f;
    private const float PartDistance = 1500f;
    private const float SkipWidth = 260f;
    private const float SkipHeight = 104f;
    private const float SkipMargin = 40f;
    private const float PopLookAhead = 0.85f;   // 화면 아래에서 이만큼(비율) 안에 들어온 노드부터 튀어난다
    private const float RoadMargin = 1200f;
    private const int PreviousNodes = 2;        // 구름 아래에 보이는 이전 막의 노드 수
    private const float StartBossHeight = 0.3f; // 시작 때 이전 막 보스 노드가 화면 아래에서 올라온 비율

    private sealed class Piece
    {
        public RectTransform Rect;
        public Image Image;
        public Vector2 Position;
        public float Alpha;
        public float Side;
    }

    private sealed class Pop
    {
        public StageMapNode Node;
        public float Time;
    }

    private StageMapLayout _layout;
    private RectTransform _viewport;
    private RectTransform _content;
    private RectTransform _cover;
    private CanvasGroup _group;
    private readonly List<Piece> _pieces = new List<Piece>();
    private readonly List<Pop> _pops = new List<Pop>();
    private readonly List<StageMapNode> _nodes = new List<StageMapNode>();

    private int _act;
    private float _time;
    private bool _prepared;
    private bool _done;
    private float _doneTime;
    private int _nextPop;
    private bool _partSounded;
    private float _viewHeight;
    private float _cameraStart;     // 화면 아래 끝에 보이는 지도 높이(Content 아래 끝 기준)
    private float _cameraEnd;

    public bool IsPlaying { get; private set; }

    // 결과 팝업 밖(개발용 다시 보기)에서 쓸 때 Esc를 이 뷰가 직접 읽는다. 결과 화면에서는 StageManager가 키를 맡으므로 끈다.
    public bool SkipOnEscape { get; set; }

    // 연출이 끝나(사라진 뒤) 지워지기 직전에 한 번 부른다.
    public event Action Finished;

    // 연출 시간(사라지는 시간 제외). 시험용.
    public static float Duration => PanStart + PanTime + HoldTime;

    // canvasRoot 아래에 높은 Canvas로 만든다. act는 새로 공개되는 막의 번호(0부터)다.
    public static ActRevealView Create(Transform canvasRoot, CampaignConfig campaign, TMP_FontAsset font, int act)
    {
        RectTransform rect = MapUi.NewRect("ActReveal", canvasRoot);
        MapUi.Stretch(rect);
        Canvas canvas = rect.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = SortingOrder;
        rect.gameObject.AddComponent<GraphicRaycaster>();

        ActRevealView view = rect.gameObject.AddComponent<ActRevealView>();
        view.Build(campaign, font, act);
        return view;
    }

    private void Build(CampaignConfig campaign, TMP_FontAsset font, int act)
    {
        _act = act;
        _group = gameObject.AddComponent<CanvasGroup>();
        _group.alpha = 0f;

        // 아래 결과 팝업이 눌리지 않게 화면을 막는다.
        Image blocker = MapUi.NewImage("Blocker", transform, null, new Color(0f, 0f, 0f, 0f), true);
        MapUi.Stretch(blocker.rectTransform);

        _layout = StageMapLayout.Default(CampaignProgress.TotalStages);
        _viewport = MapUi.NewRect("Viewport", transform);
        MapUi.Stretch(_viewport);
        _viewport.gameObject.AddComponent<RectMask2D>();

        _content = MapUi.NewRect("Content", _viewport);
        _content.anchorMin = new Vector2(0f, 1f);
        _content.anchorMax = new Vector2(1f, 1f);
        _content.pivot = new Vector2(0.5f, 1f);
        _content.sizeDelta = new Vector2(0f, _layout.ContentHeight);

        int first = Mathf.Max(0, CampaignProgress.FirstStageOfAct(act) - PreviousNodes);
        int last = Mathf.Min(CampaignProgress.TotalStages - 1, CampaignProgress.FirstStageOfAct(act + 1) - 1);

        RectTransform scenery = MapUi.NewRect("Scenery", _content);
        MapUi.Stretch(scenery);
        scenery.gameObject.AddComponent<Canvas>();
        StageMapScenery.BuildUnderPath(scenery, _layout);
        // 길은 화면 끝까지 이어져야 해서 이 막의 첫·끝 노드 밖으로 화면 한 장만큼 더 그린다(끝이 보이면 뚝 끊겨 보인다).
        new StageMapRoad(scenery, _layout, StageMapLayout.DefaultPathWidth, StageMapLayout.DefaultPathFadeLength,
            _layout.NodeY(first) - RoadMargin, _layout.NodeY(last) + RoadMargin).UpdateDone();

        int focus = StageMapProgress.FocusIndex(campaign);
        for (int i = first; i <= last; i++)
        {
            StageConfig stage = campaign != null ? campaign.GetStage(i) : null;
            bool boss = stage != null ? stage.Kind == StageKind.Boss : CampaignProgress.IsBossNumber(i + 1);
            StageMapNode node = StageMapNode.Create(_content, _layout, i, boss, font, _ => { });
            StageMapProgress.Apply(node, campaign, focus);
            node.SetTwinkling(true);
            if (i >= CampaignProgress.FirstStageOfAct(act))
            {
                node.Root.localScale = Vector3.zero;
                _nodes.Add(node);
            }
        }

        // 이 막이 공개된 뒤의 덮개(act+1개 공개): 새 막 끝에서 다음 막을 가린다. 갈라지지 않고 제자리에 있다(마지막 막이면 없다).
        RectTransform after = StageMapCover.Build(_content, _layout, act + 1);
        if (after != null) after.name = "ActCoverAfter";

        // 구름 덮개는 이 막이 공개되기 전 상태(act개 공개)로 만든다. 갈라지며 새 막을 드러낸다.
        _cover = StageMapCover.Build(_content, _layout, act);
        if (_cover != null)
        {
            foreach (Image image in _cover.GetComponentsInChildren<Image>())
            {
                RectTransform rect = image.rectTransform;
                float x = rect.anchoredPosition.x;
                _pieces.Add(new Piece { Rect = rect, Image = image, Position = rect.anchoredPosition, Alpha = image.color.a, Side = x < 0f ? -1f : 1f });
            }
        }

        // 건너뛰기 버튼: 오른쪽 아래 안전 영역. Esc는 StageManager가 StageEnding.SkipReveal로 보낸다.
        RectTransform safe = MapUi.NewRect("SafeArea", transform);
        MapUi.Stretch(safe);
        safe.gameObject.AddComponent<SafeArea>();
        SlimeView skip = SlimeUi.CreateButton(safe, "SkipButton", new Vector2(SkipWidth, SkipHeight), 0.18f, "건너뛰기",
            font, UiText.Body, out Button skipButton);
        skip.Root.anchorMin = skip.Root.anchorMax = new Vector2(1f, 0f);
        skip.Root.pivot = new Vector2(1f, 0f);
        skip.Root.anchoredPosition = new Vector2(-SkipMargin, SkipMargin);
        skipButton.onClick.AddListener(Skip);
        IsPlaying = true;
    }

    // 화면 크기를 알아야 카메라 높이와 노드가 튀어나올 때를 정할 수 있어 첫 프레임에 한다.
    private bool Prepare()
    {
        float height = _viewport.rect.height;
        if (height <= 1f) return false;

        _viewHeight = height;
        float maxBottom = Mathf.Max(0f, _layout.ContentHeight - height);
        int bossBefore = CampaignProgress.FirstStageOfAct(_act) - 1;
        int lastNode = CampaignProgress.FirstStageOfAct(_act + 1) - 1;
        _cameraStart = Mathf.Clamp(_layout.NodeY(bossBefore) - height * StartBossHeight, 0f, maxBottom);
        // 끝 카메라: 새 막 끝의 구름 띠가 화면 위 끝에 오게 한다(실제 스테이지 지도의 맨 위와 같은 모습). 마지막 막이면 노드 위 여백을 둔다.
        float endTop = _layout.HasCover(_act + 1) ? _layout.VisibleHeight(_act + 1) : _layout.NodeY(lastNode) + _layout.NodeSize * 2.2f + height * 0.3f;
        _cameraEnd = Mathf.Clamp(endTop - height, _cameraStart, maxBottom);

        // 노드는 카메라가 올라오다 화면 아래쪽에 닿을 때 차례로 튀어나온다. 구름이 어느 정도 갈라진 뒤부터다.
        float earliest = PartStart + PartTime * 0.5f;
        float previous = earliest - PopGap;
        foreach (StageMapNode node in _nodes)
        {
            float t = earliest;
            float reach = _layout.NodeY(node.Index);
            while (t < PanStart + PanTime && CameraBottom(t) + _viewHeight * PopLookAhead < reach) t += 0.02f;
            t = Mathf.Max(t, previous + PopGap);
            _pops.Add(new Pop { Node = node, Time = t });
            previous = t;
        }
        _prepared = true;
        return true;
    }

    private float CameraBottom(float t)
    {
        float p = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - PanStart) / PanTime));
        return Mathf.Lerp(_cameraStart, _cameraEnd, p);
    }

    // 건너뛰기: 끝 상태로 가서 바로 사라진다.
    public void Skip()
    {
        if (!IsPlaying || _done) return;
        if (!_prepared && !Prepare()) { _time = Duration; return; }
        _time = Mathf.Max(_time, Duration);
        _nextPop = _pops.Count;
    }

    private void Update()
    {
        if (!IsPlaying) return;
        if (SkipOnEscape && UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) Skip();
        if (!_prepared && !Prepare()) return;

        _time += Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        float t = _time;

        if (!_partSounded && t >= PartStart)
        {
            _partSounded = true;
            UiAudio.Play(SfxId.UiPopupOpen);
        }
        while (_nextPop < _pops.Count && t >= _pops[_nextPop].Time)
        {
            UiAudio.Play(SfxId.UiStar, 0.9f + 0.05f * _nextPop);
            _nextPop++;
        }

        ApplyAt(t);

        if (!_done && t >= Duration)
        {
            _done = true;
            _doneTime = t;
        }
        if (_done)
        {
            float fade = (t - _doneTime) / FadeOutTime;
            _group.alpha = 1f - Mathf.Clamp01(fade);
            if (fade >= 1f) Finish();
        }
        else
        {
            _group.alpha = Mathf.Clamp01(t / FadeInTime);
        }
    }

    // 시간 t의 모습을 그린다(상태 없이 시간만으로 정해지므로 건너뛰어도 끝 모습이 같다).
    private void ApplyAt(float t)
    {
        float bottom = CameraBottom(t);
        _content.anchoredPosition = new Vector2(0f, _layout.ContentHeight - _viewHeight - bottom);

        float part = Mathf.Clamp01((t - PartStart) / PartTime);
        float ease = Mathf.SmoothStep(0f, 1f, part);
        float fade = 1f - Mathf.Clamp01((part - 0.3f) / 0.7f);
        foreach (Piece piece in _pieces)
        {
            piece.Rect.anchoredPosition = piece.Position + new Vector2(piece.Side * ease * PartDistance, ease * 80f);
            Color color = piece.Image.color;
            color.a = piece.Alpha * fade;
            piece.Image.color = color;
        }
        if (_cover != null && _cover.gameObject.activeSelf != (part < 1f)) _cover.gameObject.SetActive(part < 1f);

        foreach (Pop pop in _pops)
        {
            float p = Mathf.Clamp01((t - pop.Time) / PopTime);
            float scale = t < pop.Time ? 0f : JellyMotion.Pop(p);
            pop.Node.Root.localScale = Vector3.one * scale;
        }
    }

    private void Finish()
    {
        IsPlaying = false;
        Finished?.Invoke();
        Destroy(gameObject);
    }
}
