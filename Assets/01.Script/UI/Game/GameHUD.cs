using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 게임 화면 HUD. 상단 HUD(스테이지 카드, 일시정지 버튼, 하트, 점수, DEV 창, 효과 칩, 토스트)는 적 스프라이트 위에 보이도록
// 정렬 순서가 높은 별도 Canvas(TopHud, 150)에 코드로 만들고, 기기 안전 영역 안에 둔다. 카드 판은 반투명한 어두운 판이고,
// 카드는 항상 같은 투명도(CardGroupAlpha)라 적이 뒤를 지나가도 깜빡이지 않는다.
// 오른쪽 아래에는 R/G/B 발사 버튼(FireButtonColumn)을 게임 영역 위에 띄우고, 카메라는 게임 영역이 안전 영역에 맞도록 PlayfieldCamera가 맞춘다.
// 스테이지 인트로(StageIntro)와 일시정지 팝업은 그 위 Canvas(Overlay, 180)에 둔다. 결과 팝업(200)과 목표 알림(210)은 씬에 따로 있다.
public class GameHUD : MonoBehaviour
{
    public const int TopHudSortingOrder = 150;
    public const int OverlaySortingOrder = 180;

    private const float Margin = 24f;
    private const float CardGap = 14f;
    private const float PauseButtonSize = 116f;
    private const float RightCardWidth = 300f;
    private const float HealthCardHeight = 100f;
    private const float ScoreCardHeight = 76f;
    private const float ScoreLabelGap = 20f;
    private const float CardGroupAlpha = 0.85f;
    private const float ToastTop = 420f;
    private const float PillRadius = 1000f;
    private const float HintMaxWidth = 900f;
    private static readonly Vector4 HintMargin = new Vector4(30f, 12f, 30f, 12f);   // 모서리 반지름을 짧은 변의 절반으로 잘라 알약이 된다

    [SerializeField] private HealthComponent _playerHealth;
    [SerializeField] private PlayerEffects _playerEffects;
    [SerializeField] private TMP_Text _hintText;
    [SerializeField] private TMP_Text _centerText;
    [SerializeField] private TMP_Text _toastText;
    [SerializeField] private float _toastDuration = 2f;

    private TMP_FontAsset _font;
    private RectTransform _safeArea;
    private TMP_Text _stageLabel;
    private TMP_Text _stageName;
    private Button _pauseButton;
    private HudScore _score;
    private RectTransform _devCard;
    private RectTransform _healthCard;
    private RectTransform _scoreCard;
    private TMP_Text _devPaceText;
    private PausePanel _pausePanel;
    private StageIntro _intro;
    private RectTransform _stageCard;
    private JellyBoxGraphic _hintBacking;
    private float _toastTimer;

    public event Action PauseRequested;

    // 개발자 모드의 즉시 클리어 버튼. 보이기·누름 연결은 StageDevTools가 한다.
    public Button DevClearButton { get; private set; }
    public PausePanel PausePanel => _pausePanel;

    // 막 공개 연출(GameDesign 5.2)을 루트 캔버스 위에 만든다. 끝나면 스스로 지워진다.
    public ActRevealView CreateActReveal(CampaignConfig campaign, int act)
    {
        Canvas rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
        return ActRevealView.Create(rootCanvas.transform, campaign, _font, act);
    }
    public StageIntro Intro => _intro;
    public FirstEncounter FirstEncounter => _firstEncounter;
    public ControlGuide ControlGuide => _controlGuide;

    private FirstEncounter _firstEncounter;
    private ControlGuide _controlGuide;

    // 적이 카드 뒤를 지나가도 투명도가 바뀌지 않게 카드마다 고정 값을 준다(카드 판 알파 HudUi.CardAlpha에 곱해진다).
    private static void FixAlpha(RectTransform card)
    {
        CanvasGroup group = card.GetComponent<CanvasGroup>();
        if (group == null) group = card.gameObject.AddComponent<CanvasGroup>();
        group.alpha = CardGroupAlpha;
    }

    private void Awake()
    {
        Canvas rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
        _font = _hintText != null ? _hintText.font : TMP_Settings.defaultFontAsset;

        RectTransform topHud = NewCanvas("TopHud", rootCanvas.transform, TopHudSortingOrder);
        // 조이스틱은 화면 어디에나 생기므로 안전 영역 밖, HUD 카드보다 아래(첫 자식)에 둔다.
        MapUi.New<JoystickView>("Joystick", topHud).Build(rootCanvas.worldCamera != null ? rootCanvas.worldCamera : Camera.main);
        _safeArea = MapUi.NewRect("SafeArea", topHud);
        MapUi.Stretch(_safeArea);
        _safeArea.gameObject.AddComponent<SafeArea>();

        _stageCard = BuildStageCard();
        FixAlpha(_stageCard);
        FixAlpha(BuildPauseButton());
        FixAlpha(_healthCard = BuildHealthCard());
        FixAlpha(_scoreCard = BuildScoreCard());
        FixAlpha(BuildDevCard());
        FixAlpha(BuildEffectChips());
        MoveToast();
        FireButtonColumn strip = BuildFireButtons(rootCanvas);

        RectTransform overlay = NewCanvas("Overlay", rootCanvas.transform, OverlaySortingOrder);
        if (_centerText != null)
        {
            _centerText.transform.SetParent(overlay, false);
            _centerText.fontSize = UiText.Title;
            JellyStyle.Backing(_centerText, UIRole.Dark, new Vector4(60f, 60f, 60f, 60f)).Large = true;
        }
        _intro = MapUi.New<StageIntro>("StageIntro", overlay);
        _intro.Build(_font, _stageCard);
        Camera camera = rootCanvas.worldCamera != null ? rootCanvas.worldCamera : Camera.main;
        _firstEncounter = MapUi.New<FirstEncounter>("FirstEncounter", overlay);
        _firstEncounter.Build(_font, camera);
        _controlGuide = MapUi.New<ControlGuide>("ControlGuide", overlay);
        _controlGuide.Build(camera, strip);
        _pausePanel = MapUi.New<PausePanel>("PausePanel", overlay);
        _pausePanel.Build(_font);

    }

    // 발사 버튼을 오른쪽 아래에 띄우고, 게임 영역이 안전 영역에 맞도록 카메라를 맞춘다.
    // 안내 문구는 버튼 줄 위 끝 높이의 가운데에 두어 조이스틱(왼쪽)·버튼(오른쪽)과 겹치지 않게 한다.
    private FireButtonColumn BuildFireButtons(Canvas rootCanvas)
    {
        FireButtonColumn buttons = MapUi.New<FireButtonColumn>("FireButtons", _safeArea);
        buttons.transform.SetAsFirstSibling();
        buttons.Build(_font);

        Camera camera = rootCanvas.worldCamera != null ? rootCanvas.worldCamera : Camera.main;
        if (camera != null) PlayfieldCamera.Attach(camera);

        if (_hintText == null) return buttons;
        RectTransform rect = _hintText.rectTransform;
        rect.SetParent(_safeArea, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, FireButtonColumn.Top + 18f);
        _hintText.fontSize = UiText.Small;
        _hintText.alignment = TextAlignmentOptions.Center;
        _hintBacking = JellyStyle.Backing(_hintText, UIRole.Dark, HintMargin);
        _hintBacking.color = new Color(1f, 1f, 1f, HudUi.CardAlpha);
        return buttons;
    }

    private static RectTransform NewCanvas(string name, Transform parent, int order)
    {
        RectTransform rect = MapUi.NewRect(name, parent);
        MapUi.Stretch(rect);
        Canvas canvas = rect.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = order;
        rect.gameObject.AddComponent<GraphicRaycaster>();
        return rect;
    }

    // 왼쪽(left) 또는 오른쪽 위 모서리에서 아래로 top만큼 내려온 자리에 반투명 어두운 카드 판을 만든다.
    private RectTransform NewCard(string name, bool left, float x, float top, Vector2 size)
    {
        RectTransform rect = HudUi.Card(_safeArea, name).rectTransform;
        Vector2 corner = new Vector2(left ? 0f : 1f, 1f);
        rect.anchorMin = rect.anchorMax = rect.pivot = corner;
        rect.anchoredPosition = new Vector2(left ? x : -x, -top);
        rect.sizeDelta = size;
        return rect;
    }

    private RectTransform BuildStageCard()
    {
        RectTransform card = NewCard("StageCard", true, Margin, Margin, new Vector2(HudUi.StageCardWidth, HudUi.StageCardHeight));
        HudUi.BuildStageCardText(card, _font, out _stageLabel, out _stageName);
        return card;
    }

    private RectTransform BuildPauseButton()
    {
        float x = Margin + HudUi.StageCardWidth + CardGap;
        float top = Margin + (HudUi.StageCardHeight - PauseButtonSize) * 0.5f;
        RectTransform rect = NewCard("PauseButton", true, x, top, new Vector2(PauseButtonSize, PauseButtonSize));
        JellyBoxGraphic box = rect.GetComponent<JellyBoxGraphic>();
        box.raycastTarget = true;
        _pauseButton = rect.gameObject.AddComponent<Button>();
        _pauseButton.onClick.AddListener(() => PauseRequested?.Invoke());

        // 아이콘은 두께를 뺀 몸 가운데에 두고, 눌리면 몸과 함께 내려간다.
        IconGraphic icon = MapUi.New<IconGraphic>("Icon", rect);
        icon.IconShape = IconGraphic.Shape.Pause;
        icon.raycastTarget = false;
        MapUi.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, box.Depth * 0.5f), new Vector2(56f, 56f));
        JellyStyle.MakeButton(_pauseButton, icon.rectTransform);
        return rect;
    }

    private RectTransform BuildHealthCard()
    {
        RectTransform card = NewCard("HealthCard", false, Margin, Margin, new Vector2(RightCardWidth, HealthCardHeight));
        HudHealth health = card.gameObject.AddComponent<HudHealth>();
        health.Build(_playerHealth, card, card.GetComponent<JellyBoxGraphic>().Depth);
        return card;
    }

    private RectTransform BuildScoreCard()
    {
        float top = Margin + HealthCardHeight + CardGap * 0.75f;
        RectTransform card = NewCard("ScoreCard", false, Margin, top, new Vector2(RightCardWidth, ScoreCardHeight));
        JellyBoxGraphic box = card.GetComponent<JellyBoxGraphic>();
        box.Highlight = false; // 반사광이 왼쪽 머리글(SCORE)을 덮는다
        float body = ScoreCardHeight - box.Depth;

        TMP_Text label = HudUi.NewText(card, "ScoreLabel", _font, UiText.Small, HudUi.LabelColor, TextAlignmentOptions.Left);
        label.text = "SCORE";
        HudUi.Inset(label, 24f, 0f, 24f, body);

        TMP_Text value = HudUi.NewWhiteText(card, "ScoreValue", _font, UiText.Body, TextAlignmentOptions.Right);
        // 숫자 칸은 SCORE 글자가 끝나는 곳 오른쪽부터다. 고정 값이면 글꼴이 바뀔 때 겹친다. 튀는 연출이 왼쪽으로 커지는 몫까지 간격에 둔다.
        label.ForceMeshUpdate();
        HudUi.Inset(value, 24f + label.preferredWidth + ScoreLabelGap, 0f, 24f, body, 1f);

        _score = card.gameObject.AddComponent<HudScore>();
        _score.Bind(value);
        return card;
    }

    // 개발자 모드에서만 보이는 창: 즉시 클리어 버튼과 진행 속도 표시. 둘 다 꺼지면 창도 숨긴다.
    private RectTransform BuildDevCard()
    {
        float top = Margin + HealthCardHeight + ScoreCardHeight + CardGap * 1.5f;
        _devCard = NewCard("DevCard", false, Margin, top, new Vector2(RightCardWidth + 40f, 0f));
        int depth = Mathf.RoundToInt(_devCard.GetComponent<JellyBoxGraphic>().Depth);
        VerticalLayoutGroup layout = _devCard.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 16, 16 + depth);
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = _devCard.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        JellyBoxGraphic buttonBox = JellyStyle.Box(_devCard, "DevClearButton", UIRole.Menu);
        buttonBox.gameObject.AddComponent<LayoutElement>().preferredHeight = 72f;
        DevClearButton = buttonBox.gameObject.AddComponent<Button>();
        TMP_Text buttonLabel = HudUi.NewText(buttonBox.rectTransform, "Label", _font, UiText.Small, Color.white, TextAlignmentOptions.Center);
        MapUi.Stretch(buttonLabel.rectTransform);
        buttonLabel.rectTransform.offsetMin = new Vector2(0f, buttonBox.Depth);
        buttonLabel.text = "[DEV] 클리어";
        JellyStyle.Label(buttonLabel, UIRole.Menu);
        JellyStyle.MakeButton(DevClearButton, buttonLabel.rectTransform);
        DevClearButton.gameObject.SetActive(false);

        _devPaceText = HudUi.NewWhiteText(_devCard, "DevPaceText", _font, UiText.Small, TextAlignmentOptions.Center);
        _devPaceText.textWrappingMode = TextWrappingModes.Normal;
        _devPaceText.gameObject.SetActive(false);

        _devCard.gameObject.SetActive(false);
        return _devCard;
    }

    private RectTransform BuildEffectChips()
    {
        RectTransform root = MapUi.NewRect("EffectChips", _safeArea);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = new Vector2(Margin, -(Margin + HudUi.StageCardHeight + CardGap));
        HudEffectChips chips = root.gameObject.AddComponent<HudEffectChips>();
        chips.Build(_playerEffects, _font);
        return root;
    }

    // 토스트는 상단 HUD 아래 가운데. 적에게 가려지지 않게 상단 HUD Canvas로 옮긴다.
    // 왼쪽 효과 칩 두 줄과 오른쪽 DEV 창보다 아래에 두어 겹치지 않게 한다.
    private void MoveToast()
    {
        if (_toastText == null) return;

        RectTransform rect = _toastText.rectTransform;
        rect.SetParent(_safeArea, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -ToastTop);
        rect.sizeDelta = new Vector2(900f, 96f);
        _toastText.alignment = TextAlignmentOptions.Center;
        _toastText.fontSize = UiText.Small;
        JellyStyle.Backing(_toastText, UIRole.Menu, new Vector4(30f, 0f, 30f, 0f)).Radius = PillRadius;
    }

    private void OnEnable()
    {
        if (_playerEffects != null) _playerEffects.Message += ShowToast;
        BossEnemy.ShellBroken += HandleBossShellBroken;
    }

    private void OnDisable()
    {
        if (_playerEffects != null) _playerEffects.Message -= ShowToast;
        BossEnemy.ShellBroken -= HandleBossShellBroken;
    }

    private void HandleBossShellBroken(int shellsLeft)
    {
        // 껍질이 깨질 때마다 다음 단계로 넘어간다(GameDesign 6.1.1).
        BossEnemy boss = BossEnemy.Current;
        int phase = boss != null ? boss.ShellCount - shellsLeft + 1 : 0;
        ShowToast(phase > 1 ? $"껍질 파괴! {phase}단계" : $"껍질 파괴! 남은 껍질 {shellsLeft}");
    }

    private void Update()
    {
        StackRightCards();
        UpdateToast();
    }

    // 체력 카드는 하트가 많으면 줄이 늘어 길어지므로(HudHealth), 점수 카드와 DEV 창을 늘 그 바로 아래에 둔다.
    private void StackRightCards()
    {
        if (_healthCard == null || _scoreCard == null) return;

        float top = Margin + _healthCard.sizeDelta.y + CardGap * 0.75f;
        _scoreCard.anchoredPosition = new Vector2(_scoreCard.anchoredPosition.x, -top);
        if (_devCard != null)
            _devCard.anchoredPosition = new Vector2(_devCard.anchoredPosition.x, -(top + ScoreCardHeight + CardGap * 0.75f));
    }

    // 개발 창은 버튼이나 속도 표시 중 하나라도 보이면 보인다.
    public void RefreshDevCard()
    {
        bool show = (DevClearButton != null && DevClearButton.gameObject.activeSelf)
                    || (_devPaceText != null && _devPaceText.gameObject.activeSelf);
        if (_devCard.gameObject.activeSelf != show) _devCard.gameObject.SetActive(show);
    }

    public void SetDevClearVisible(bool visible)
    {
        if (DevClearButton == null) return;
        DevClearButton.gameObject.SetActive(visible);
        RefreshDevCard();
    }

    // 빈 값이면 숨긴다.
    public void SetDevPace(string text)
    {
        if (_devPaceText == null) return;

        bool show = !string.IsNullOrEmpty(text);
        if (_devPaceText.gameObject.activeSelf != show)
        {
            _devPaceText.gameObject.SetActive(show);
            RefreshDevCard();
        }
        if (show) _devPaceText.text = text;
    }

    public void SetPauseButtonVisible(bool visible)
    {
        if (_pauseButton != null) _pauseButton.gameObject.SetActive(visible);
    }

    private void UpdateToast()
    {
        if (_toastText == null || _toastTimer <= 0f) return;

        _toastTimer -= Time.unscaledDeltaTime;
        if (_toastTimer <= 0f) _toastText.text = string.Empty;
    }

    public void ShowToast(string text)
    {
        if (_toastText == null) return;
        _toastText.text = text;
        _toastTimer = _toastDuration;
    }

    public void SetScore(int score)
    {
        if (_score != null) _score.SetScore(score);
    }

    public void SetStage(int number, string stageName)
    {
        if (_stageLabel != null) _stageLabel.text = $"STAGE {number}";
        if (_stageName != null) _stageName.text = stageName;
    }

    // 안내 판은 글자에 맞춰 줄어든다(폭은 HintMaxWidth까지, 넘치면 줄을 바꾼다).
    public void SetHint(string text)
    {
        if (_hintText == null) return;
        _hintText.text = text;
        if (string.IsNullOrEmpty(text) || _hintBacking == null) return;

        float sideMargin = HintMargin.x + HintMargin.z;
        float width = Mathf.Min(HintMaxWidth, _hintText.GetPreferredValues(text).x + sideMargin);
        float height = _hintText.GetPreferredValues(text, width - sideMargin, 0f).y + HintMargin.y + HintMargin.w + _hintBacking.Depth;
        Vector2 size = new Vector2(width, height);
        _hintText.rectTransform.sizeDelta = size;
        _hintBacking.rectTransform.sizeDelta = size;
    }

    public void ShowCenter(string text)
    {
        if (_centerText == null) return;
        _centerText.text = text;
        _centerText.gameObject.SetActive(true);
    }
}
