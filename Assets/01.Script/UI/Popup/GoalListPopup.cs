using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 퀘스트·업적 목록 팝업. 같은 클래스를 _kind만 바꿔 두 팝업에 쓴다.
// 줄은 처음 열 때 코드로 만들고, 열 때마다 받기 가능 → 진행 중 → 받음 순으로 다시 늘어놓는다.
// 받기를 눌러도 바로 다시 정렬하지 않는다. 누른 줄이 눈앞에서 사라지지 않게 하기 위해서다.
// 같은 묶음(GoalDefinition.Group)의 목표는 한 줄을 같이 쓰고, 아직 받지 않은 가장 앞 단계를 보여 준다.
// 단계를 받으면 그 줄이 제자리에서 다음 단계로 바뀐다.
public class GoalListPopup : ListPopup
{
    private const float RowHeight = 150f;
    private const float RowGap = 10f;
    private const float ClaimAllHeight = 90f;
    private const float ClaimAllGap = 20f;
    private const string HiddenText = "???";
    private static readonly Vector2 ButtonSize = new Vector2(200f, 72f);
    private const float ButtonLeft = 548f;
    private const float ButtonCenterY = -30f;
    // 받기 슬라임: 상태 판보다 좁고 높아야 납작한 웅덩이가 아니라 슬라임으로 보인다. 그림자 자리는 줄 판 두께 띠에 걸친다.
    private static readonly Vector2 ClaimSize = new Vector2(160f, 90f);
    private const float ClaimBottomY = -76f;   // 줄 가운데 기준 rect 아래 끝(lift 전)
    private const float ClaimEyeDrop = 0.18f;  // 배에 글자를 얹으려고 눈을 위로 올린다

    [SerializeField] private GoalKind _kind;
    [SerializeField] private Button _claimAllButton;

    private class RowView
    {
        public readonly List<GoalDefinition> Steps = new List<GoalDefinition>();
        public GoalDefinition Goal;   // 지금 보여 주는 단계
        public RectTransform Rect;
        public TMP_Text Title;
        public TMP_Text Description;
        public RectTransform BarFill;
        public TMP_Text Progress;
        public TMP_Text Reward;
        public GameObject ClaimButton;   // 받기 가능: 주 행동 색 슬라임 [받기]
        public GameObject StateBox;      // 진행 중·받음: 빈 칸 색 판(누를 수 없음)
        public TMP_Text StateLabel;
    }

    private readonly List<RowView> _rows = new List<RowView>();
    private RectTransform _viewport;
    private float _viewportTop;
    private float _viewportHeight;

    public GoalKind Kind => _kind;

    protected override string TitleText => _kind == GoalKind.Quest ? "퀘스트" : "업적";

    private void Awake()
    {
        if (_claimAllButton != null) _claimAllButton.onClick.AddListener(ClaimAll);
    }

    private void OnEnable()
    {
        GoalTracker.Changed += Refresh;
    }

    private void OnDisable()
    {
        GoalTracker.Changed -= Refresh;
    }

    protected override void RefreshList()
    {
        Arrange();
        Refresh();
    }

    protected override void BuildList()
    {
        if (_scroll != null)
        {
            _viewport = (RectTransform)_scroll.transform;
            _viewportTop = _viewport.anchoredPosition.y;
            _viewportHeight = _viewport.sizeDelta.y;
        }

        TMP_FontAsset font = Font;

        Dictionary<string, RowView> groups = new Dictionary<string, RowView>();
        foreach (GoalDefinition goal in GoalCatalog.All)
        {
            if (goal.Kind != _kind) continue;
            if (goal.Group != null && groups.TryGetValue(goal.Group, out RowView groupRow))
            {
                groupRow.Steps.Add(goal);
                continue;
            }

            RowView row = BuildRow(goal, font);
            _rows.Add(row);
            if (goal.Group != null) groups.Add(goal.Group, row);
        }

        SetContentHeight(_rows.Count * (RowHeight + RowGap));
    }

    // 목록 줄 판(흰 바탕, 연한 윤곽) 위 왼쪽에 이름·조건·진행도, 오른쪽에 보상과 상태 버튼.
    // 글자와 막대는 두께를 뺀 몸 가운데를 기준으로 둔다(lift).
    private RowView BuildRow(GoalDefinition goal, TMP_FontAsset font)
    {
        UIPalette palette = GameAssets.UIPalette;
        UIRoleColors paper = palette.Get(UIRole.Paper);
        Color noteColor = GameAssets.UIPalette.NoteText;

        RowView row = new RowView { Goal = goal };
        row.Steps.Add(goal);

        row.Rect = NewRow("Row_" + goal.Id, RowHeight, out JellyBoxGraphic background);
        float lift = background.Depth * 0.5f;

        // 왼쪽: 이름, 조건, 진행도
        row.Title = LeftText(row.Rect, "Title", font, UiText.Body, paper.Text, new Vector2(24f, 38f + lift), new Vector2(500f, 50f));
        row.Description = LeftText(row.Rect, "Description", font, UiText.Small, noteColor, new Vector2(24f, -4f + lift), new Vector2(500f, 40f));
        // 긴 조건 설명은 한 줄에 들어가도록 글자를 줄인다.
        row.Description.enableAutoSizing = true;
        row.Description.fontSizeMin = 22f;
        row.Description.fontSizeMax = UiText.Small;

        RectTransform barBack = Bar(row.Rect, "BarBack", UIRole.Dark, new Vector2(24f, -46f + lift), new Vector2(330f, 22f));
        row.BarFill = Bar(barBack, "BarFill", UIRole.Primary, Vector2.zero, new Vector2(0f, 22f));
        row.BarFill.anchoredPosition = Vector2.zero;
        row.Progress = LeftText(row.Rect, "Progress", font, UiText.Small, noteColor, new Vector2(366f, -46f + lift), new Vector2(160f, 34f));
        row.Progress.enableAutoSizing = true;
        row.Progress.fontSizeMin = 22f;
        row.Progress.fontSizeMax = UiText.Small;

        // 오른쪽: 보상(동전 + 금액)과 상태 버튼
        RectTransform coinRect = PlaceLeft(MapUi.NewRect("Coin", row.Rect), new Vector2(ButtonLeft, 38f + lift), new Vector2(44f, 44f));
        IconGraphic coin = coinRect.gameObject.AddComponent<IconGraphic>();
        coin.IconShape = IconGraphic.Shape.Coin;
        coin.color = palette.Get(UIRole.Reward).Edge;
        coin.raycastTarget = false;
        row.Reward = LeftText(row.Rect, "Reward", font, UiText.Small, palette.Get(UIRole.Reward).Text,
            new Vector2(ButtonLeft + 50f, 38f + lift), new Vector2(160f, 50f));

        row.ClaimButton = BuildClaimButton(row, font, lift);
        BuildStateBox(row, font, palette, lift);
        return row;
    }

    // 받기 가능한 줄의 [받기]: 주 행동 색 슬라임
    private static GameObject BuildClaimButton(RowView row, TMP_FontAsset font, float lift)
    {
        SlimeView slime = SlimeUi.CreateButton(row.Rect, "ClaimButton", ClaimSize, ClaimEyeDrop, "받기", font, UiText.Small,
            out Button button);
        RectTransform rect = slime.Root;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(ButtonLeft + ButtonSize.x * 0.5f, ClaimBottomY + lift);
        button.onClick.AddListener(() => Claim(row.Goal.Id));
        return rect.gameObject;
    }

    // 진행 중·받음: 빈 칸 색 판에 흰 글자. 버튼이 아니라 누를 수 없다.
    private static void BuildStateBox(RowView row, TMP_FontAsset font, UIPalette palette, float lift)
    {
        RectTransform rect = PlaceLeft(MapUi.NewRect("StateBox", row.Rect), new Vector2(ButtonLeft, ButtonCenterY + lift), ButtonSize);
        JellyBoxGraphic box = rect.gameObject.AddComponent<JellyBoxGraphic>();
        box.SetColors(palette.EmptyFill, palette.EmptyEdge);
        box.raycastTarget = false;

        TMP_Text label = JellyStyle.CreateText(rect, "Label", string.Empty, font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
        label.margin = new Vector4(0f, 0f, 0f, box.PressDepth);
        row.StateBox = rect.gameObject;
        row.StateLabel = label;
    }

    // 받기 버튼은 클릭음 대신 동전 소리만 낸다. 메인 화면 골드 칩이 함께 올라가지만 그 숫자에는 소리를 따로 내지 않는다.
    private static void Claim(string id)
    {
        if (GoalTracker.Claim(id)) UiAudio.Play(SfxId.UiClaim);
    }

    private void ClaimAll()
    {
        if (GoalTracker.ClaimAll(_kind) > 0) UiAudio.Play(SfxId.UiClaimAll);
    }

    // 받기 가능 → 진행 중 → 받음 순. 같은 상태 안에서는 카탈로그 순서.
    private void Arrange()
    {
        List<RowView> ordered = new List<RowView>(_rows);
        ordered.Sort((a, b) =>
        {
            int ra = Rank(GoalTracker.GetState(CurrentStep(a).Id));
            int rb = Rank(GoalTracker.GetState(CurrentStep(b).Id));
            return ra != rb ? ra.CompareTo(rb) : _rows.IndexOf(a).CompareTo(_rows.IndexOf(b));
        });

        for (int i = 0; i < ordered.Count; i++)
        {
            ordered[i].Rect.anchoredPosition = new Vector2(0f, -i * (RowHeight + RowGap));
        }
    }

    // 아직 받지 않은 가장 앞 단계. 모두 받았으면 마지막 단계.
    private static GoalDefinition CurrentStep(RowView row)
    {
        foreach (GoalDefinition step in row.Steps)
        {
            if (GoalTracker.GetState(step.Id) != GoalState.Claimed) return step;
        }
        return row.Steps[row.Steps.Count - 1];
    }

    private static int Rank(GoalState state) => state switch
    {
        GoalState.Achieved => 0,
        GoalState.InProgress => 1,
        _ => 2
    };

    private void Refresh()
    {
        if (!IsBuilt) return;

        foreach (RowView row in _rows) RefreshRow(row);

        // 받을 것이 2개 이상일 때만 [모두 받기]를 보이고, 그만큼 목록을 아래로 내린다.
        bool showClaimAll = GoalTracker.CountClaimable(_kind) >= 2;
        if (_claimAllButton != null) _claimAllButton.gameObject.SetActive(showClaimAll);
        if (_viewport != null)
        {
            float shift = showClaimAll ? ClaimAllHeight + ClaimAllGap : 0f;
            _viewport.anchoredPosition = new Vector2(_viewport.anchoredPosition.x, _viewportTop - shift);
            _viewport.sizeDelta = new Vector2(_viewport.sizeDelta.x, _viewportHeight - shift);
        }
    }

    private static void RefreshRow(RowView row)
    {
        GoalDefinition goal = row.Goal = CurrentStep(row);
        row.Reward.text = goal.Reward.ToString("N0");
        GoalState state = GoalTracker.GetState(goal.Id);
        bool hidden = goal.IsHidden && state == GoalState.InProgress;

        row.Title.text = hidden ? HiddenText : goal.Title;
        row.Description.text = hidden ? HiddenText : goal.Description;

        (int current, int target) = GoalTracker.GetProgress(goal);
        float ratio = hidden ? 0f : (float)current / target;
        float barWidth = ((RectTransform)row.BarFill.parent).sizeDelta.x;
        row.BarFill.sizeDelta = new Vector2(barWidth * ratio, row.BarFill.sizeDelta.y);
        row.Progress.text = hidden ? string.Empty : $"{current:N0} / {target:N0}";

        // 받기 가능한 줄은 줄 색이 아니라 버튼 모양(슬라임)으로 구분한다.
        bool claimable = state == GoalState.Achieved;
        row.ClaimButton.SetActive(claimable);
        row.StateBox.SetActive(!claimable);
        row.StateLabel.text = state == GoalState.Claimed ? "완료" : "진행 중";
    }

    // 진행도 막대의 홈(어두운 판)과 채움(주 행동)
    private static RectTransform Bar(RectTransform parent, string name, UIRole role, Vector2 leftPosition, Vector2 size)
    {
        RectTransform rect = PlaceLeft(MapUi.NewRect(name, parent), leftPosition, size);
        FlatBar(rect, role);
        return rect;
    }
}
