using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 퀘스트·업적 목록 팝업. 같은 클래스를 _kind만 바꿔 두 팝업에 쓴다.
// 줄은 처음 열 때 코드로 만들고, 열 때마다 받기 가능 → 진행 중 → 받음 순으로 다시 늘어놓는다.
// 받기를 눌러도 바로 다시 정렬하지 않는다. 누른 줄이 눈앞에서 사라지지 않게 하기 위해서다.
// 같은 묶음(GoalDefinition.Group)의 목표는 한 줄을 같이 쓰고, 아직 받지 않은 가장 앞 단계를 보여 준다.
// 단계를 받으면 그 줄이 제자리에서 다음 단계로 바뀐다.
public class GoalListPopup : PopupBase
{
    private const float RowHeight = 150f;
    private const float RowGap = 10f;
    private const float ClaimAllHeight = 90f;
    private const float ClaimAllGap = 20f;
    private const string HiddenText = "???";

    private static readonly Color RowColor = new Color(0.02f, 0.12f, 0.35f, 0.35f);
    // 받기 가능한 줄은 받기 버튼과 같은 초록 계열로 눈에 띄게 한다.
    private static readonly Color RowClaimableColor = new Color(0.05f, 0.55f, 0.25f, 0.6f);
    private static readonly Color DescriptionColor = new Color(0.82f, 0.9f, 1f);
    private static readonly Color BarBackColor = new Color(0f, 0.05f, 0.2f, 0.6f);
    private static readonly Color BarFillColor = new Color(0.35f, 0.9f, 0.45f);
    private static readonly Color RewardColor = new Color(1f, 0.85f, 0.3f);
    private static readonly Color DoneColor = new Color(0.75f, 0.8f, 0.9f);

    [SerializeField] private GoalKind _kind;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectTransform _content;
    [SerializeField] private Button _claimAllButton;
    [SerializeField] private Sprite _coinSprite;

    private class RowView
    {
        public readonly List<GoalDefinition> Steps = new List<GoalDefinition>();
        public GoalDefinition Goal;   // 지금 보여 주는 단계
        public RectTransform Rect;
        public Image Background;
        public TMP_Text Title;
        public TMP_Text Description;
        public RectTransform BarFill;
        public TMP_Text Progress;
        public TMP_Text Reward;
        public Button Button;
        public Image ButtonImage;
        public TMP_Text ButtonLabel;
    }

    private readonly List<RowView> _rows = new List<RowView>();
    private bool _built;
    private RectTransform _viewport;
    private float _viewportTop;
    private float _viewportHeight;

    public GoalKind Kind => _kind;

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

    protected override void OnOpened()
    {
        if (!_built) Build();
        Arrange();
        Refresh();

        if (_scroll != null)
        {
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1f;
        }
    }

    private void Build()
    {
        _built = true;
        if (_title != null) _title.text = _kind == GoalKind.Quest ? "퀘스트" : "업적";
        if (_scroll != null)
        {
            _viewport = (RectTransform)_scroll.transform;
            _viewportTop = _viewport.anchoredPosition.y;
            _viewportHeight = _viewport.sizeDelta.y;
        }
        if (_content == null) return;

        TMP_FontAsset font = _title != null ? _title.font : null;
        UITheme theme = UIThemeStyle.Theme;

        Dictionary<string, RowView> groups = new Dictionary<string, RowView>();
        foreach (GoalDefinition goal in GoalCatalog.All)
        {
            if (goal.Kind != _kind) continue;
            if (goal.Group != null && groups.TryGetValue(goal.Group, out RowView groupRow))
            {
                groupRow.Steps.Add(goal);
                continue;
            }

            RowView row = BuildRow(goal, font, theme);
            _rows.Add(row);
            if (goal.Group != null) groups.Add(goal.Group, row);
        }

        _content.sizeDelta = new Vector2(_content.sizeDelta.x, _rows.Count * (RowHeight + RowGap));
        if (_claimAllButton != null) UIThemeStyle.StyleButton(_claimAllButton, theme != null ? theme.ButtonGreen : null);
        if (_scroll != null) ScrollMoreHint.Attach(_scroll);
    }

    private RowView BuildRow(GoalDefinition goal, TMP_FontAsset font, UITheme theme)
    {
        RowView row = new RowView { Goal = goal };
        row.Steps.Add(goal);

        GameObject rowObject = new GameObject("Row_" + goal.Id, typeof(RectTransform), typeof(Image));
        row.Rect = (RectTransform)rowObject.transform;
        row.Rect.SetParent(_content, false);
        row.Rect.anchorMin = new Vector2(0f, 1f);
        row.Rect.anchorMax = new Vector2(1f, 1f);
        row.Rect.pivot = new Vector2(0.5f, 1f);
        row.Rect.sizeDelta = new Vector2(0f, RowHeight);

        row.Background = rowObject.GetComponent<Image>();
        row.Background.raycastTarget = false;
        row.Background.color = RowColor;
        if (theme != null) UIThemeStyle.SetSliced(row.Background, theme.BarLight, RowColor, 2f);

        // 왼쪽: 이름, 조건, 진행도
        row.Title = Text(row.Rect, "Title", font, 40f, Color.white, new Vector2(24f, 38f), new Vector2(470f, 50f));
        row.Description = Text(row.Rect, "Description", font, 28f, DescriptionColor, new Vector2(24f, -4f), new Vector2(500f, 40f));
        // 긴 조건 설명은 한 줄에 들어가도록 글자를 줄인다.
        row.Description.enableAutoSizing = true;
        row.Description.fontSizeMin = 22f;
        row.Description.fontSizeMax = 28f;

        RectTransform barBack = Box(row.Rect, "BarBack", BarBackColor, new Vector2(24f, -46f), new Vector2(330f, 22f));
        row.BarFill = Box(barBack, "BarFill", BarFillColor, Vector2.zero, new Vector2(0f, 22f));
        row.BarFill.anchorMin = row.BarFill.anchorMax = new Vector2(0f, 0.5f);
        row.BarFill.pivot = new Vector2(0f, 0.5f);
        row.BarFill.anchoredPosition = Vector2.zero;
        row.Progress = Text(row.Rect, "Progress", font, 26f, DescriptionColor, new Vector2(366f, -46f), new Vector2(150f, 34f));

        // 오른쪽: 보상과 상태 버튼
        if (_coinSprite != null)
        {
            Image coin = Box(row.Rect, "Coin", Color.white, new Vector2(548f, 38f), new Vector2(44f, 44f)).GetComponent<Image>();
            coin.sprite = _coinSprite;
            coin.preserveAspect = true;
        }
        row.Reward = Text(row.Rect, "Reward", font, 36f, RewardColor, new Vector2(598f, 38f), new Vector2(160f, 50f));

        GameObject buttonObject = new GameObject("Button", typeof(RectTransform), typeof(Image), typeof(Button));
        RectTransform buttonRect = (RectTransform)buttonObject.transform;
        buttonRect.SetParent(row.Rect, false);
        buttonRect.anchorMin = buttonRect.anchorMax = new Vector2(0f, 0.5f);
        buttonRect.pivot = new Vector2(0f, 0.5f);
        buttonRect.anchoredPosition = new Vector2(548f, -30f);
        buttonRect.sizeDelta = new Vector2(200f, 72f);
        row.ButtonImage = buttonObject.GetComponent<Image>();
        row.Button = buttonObject.GetComponent<Button>();
        row.Button.targetGraphic = row.ButtonImage;
        row.Button.onClick.AddListener(() => Claim(row.Goal.Id));
        row.ButtonLabel = UIThemeStyle.CreateText(buttonRect, "Label", string.Empty, font, 32f, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(200f, 72f));

        return row;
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
        if (!_built) return;

        UITheme theme = UIThemeStyle.Theme;
        foreach (RowView row in _rows) RefreshRow(row, theme);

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

    private static void RefreshRow(RowView row, UITheme theme)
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

        row.Background.color = state == GoalState.Achieved ? RowClaimableColor : RowColor;

        Sprite sprite = null;
        if (theme != null) sprite = state == GoalState.Achieved ? theme.ButtonGreen : theme.ButtonNavy;
        if (sprite != null) UIThemeStyle.SetSliced(row.ButtonImage, sprite, Color.white, 1f);
        row.ButtonImage.color = state == GoalState.Achieved ? Color.white : new Color(1f, 1f, 1f, 0.55f);
        row.Button.interactable = state == GoalState.Achieved;
        row.ButtonLabel.text = state switch
        {
            GoalState.Achieved => "받기",
            GoalState.Claimed => "완료",
            _ => "진행 중"
        };
        row.ButtonLabel.color = state == GoalState.InProgress ? DoneColor : Color.white;
    }

    private static TMP_Text Text(RectTransform parent, string name, TMP_FontAsset font, float size, Color color,
        Vector2 leftPosition, Vector2 boxSize)
    {
        TMP_Text text = UIThemeStyle.CreateText(parent, name, string.Empty, font, size, color,
            new Vector2(0f, 0.5f), leftPosition, boxSize);
        text.rectTransform.pivot = new Vector2(0f, 0.5f);
        text.rectTransform.anchoredPosition = leftPosition;
        text.alignment = TextAlignmentOptions.Left;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        return text;
    }

    private static RectTransform Box(RectTransform parent, string name, Color color, Vector2 leftPosition, Vector2 size)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = leftPosition;
        rect.sizeDelta = size;
        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }
}
