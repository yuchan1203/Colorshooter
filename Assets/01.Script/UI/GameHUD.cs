using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 게임 화면 HUD. 상단 HUD(스테이지 카드, 일시정지 버튼, 하트, 점수, DEV 창, 효과 칩, 토스트)는 적 스프라이트 위에 보이도록
// 정렬 순서가 높은 별도 Canvas(TopHud, 150)에 코드로 만들고, 기기 안전 영역 안에 둔다. 카드 판은 반투명이고,
// 적·적 탄이 카드 뒤에 있으면 그 카드가 더 흐려진다(HudOcclusion).
// 화면 아래에는 R/G/B 조작 띠(ControlStrip)를 두고, 카메라는 게임 영역이 띠 위에 맞도록 PlayfieldCamera가 맞춘다.
// 스테이지 인트로(StageIntro)와 일시정지 팝업은 그 위 Canvas(Overlay, 180)에 둔다. 결과 팝업(200)과 목표 알림(210)은 씬에 따로 있다.
public class GameHUD : MonoBehaviour
{
    public const int TopHudSortingOrder = 150;
    public const int OverlaySortingOrder = 180;

    private const float Margin = 24f;
    private const float CardGap = 14f;
    private const float StageCardWidth = 380f;
    private const float StageCardHeight = 140f;
    private const float PauseButtonSize = 116f;
    private const float RightCardWidth = 300f;
    private const float HealthCardHeight = 100f;
    private const float ScoreCardHeight = 76f;
    private const float CardAlpha = 0.72f;
    private const float ToastTop = 420f;

    private static readonly Color LabelColor = new Color(0.62f, 0.85f, 1f);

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
    private TMP_Text _devPaceText;
    private PausePanel _pausePanel;
    private StageIntro _intro;
    private RectTransform _stageCard;
    private float _toastTimer;

    public event Action PauseRequested;

    // 개발자 모드의 즉시 클리어 버튼. 보이기·누름 연결은 StageManager가 한다.
    public Button DevClearButton { get; private set; }
    public PausePanel PausePanel => _pausePanel;
    public StageIntro Intro => _intro;
    public FirstEncounter FirstEncounter => _firstEncounter;
    public ControlGuide ControlGuide => _controlGuide;

    private FirstEncounter _firstEncounter;
    private ControlGuide _controlGuide;

    private void Awake()
    {
        Canvas rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
        _font = _hintText != null ? _hintText.font : TMP_Settings.defaultFontAsset;

        RectTransform topHud = NewCanvas("TopHud", rootCanvas.transform, TopHudSortingOrder);
        _safeArea = MapUi.NewRect("SafeArea", topHud);
        MapUi.Stretch(_safeArea);
        _safeArea.gameObject.AddComponent<SafeArea>();

        HudOcclusion occlusion = topHud.gameObject.AddComponent<HudOcclusion>();
        occlusion.Init(rootCanvas.worldCamera);

        _stageCard = BuildStageCard();
        occlusion.Add(_stageCard);
        occlusion.Add(BuildPauseButton());
        occlusion.Add(BuildHealthCard());
        occlusion.Add(BuildScoreCard());
        occlusion.Add(BuildDevCard());
        occlusion.Add(BuildEffectChips());
        MoveToast();
        ControlStrip strip = BuildControlStrip(rootCanvas);

        RectTransform overlay = NewCanvas("Overlay", rootCanvas.transform, OverlaySortingOrder);
        if (_centerText != null)
        {
            _centerText.transform.SetParent(overlay, false);
            UIThemeStyle.AddBacking(_centerText, UIThemeStyle.Theme != null ? UIThemeStyle.Theme.PanelLarge : null,
                new Color(1f, 1f, 1f, 0.97f), 1f, new Vector4(60f, 60f, 60f, 60f));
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

    // 조작 띠를 화면 아래에 두고, 게임 영역이 띠 위에 꼭 맞도록 카메라를 맞춘다. 안내 문구는 띠 바로 위로 옮긴다.
    private ControlStrip BuildControlStrip(Canvas rootCanvas)
    {
        ControlStrip strip = MapUi.New<ControlStrip>("ControlStrip", _safeArea);
        strip.transform.SetAsFirstSibling();
        strip.Build(_font);

        CanvasScaler scaler = rootCanvas.GetComponent<CanvasScaler>();
        Camera camera = rootCanvas.worldCamera != null ? rootCanvas.worldCamera : Camera.main;
        if (camera != null)
        {
            PlayfieldCamera.Attach(camera, () => Screen.safeArea.yMin + ControlStrip.Height * ScaleFactor(scaler, rootCanvas));
        }

        if (_hintText == null) return strip;
        RectTransform rect = _hintText.rectTransform;
        rect.SetParent(_safeArea, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, ControlStrip.Height + 18f);
        UITheme theme = UIThemeStyle.Theme;
        if (theme != null)
        {
            UIThemeStyle.AddBacking(_hintText, theme.BarDark, new Color(1f, 1f, 1f, 0.85f), 1.5f, new Vector4(30f, 12f, 30f, 12f));
        }
        return strip;
    }

    // CanvasScaler(화면 크기에 맞춤)가 정할 배율을 계산한다. 첫 프레임 전에도 띠의 픽셀 높이를 알 수 있다.
    private static float ScaleFactor(CanvasScaler scaler, Canvas canvas)
    {
        if (scaler == null || scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize) return canvas.scaleFactor;

        Vector2 reference = scaler.referenceResolution;
        float logWidth = Mathf.Log(Screen.width / reference.x, 2f);
        float logHeight = Mathf.Log(Screen.height / reference.y, 2f);
        return Mathf.Pow(2f, Mathf.Lerp(logWidth, logHeight, scaler.matchWidthOrHeight));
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

    // 왼쪽(left) 또는 오른쪽 위 모서리에서 아래로 top만큼 내려온 자리에 반투명 카드 판을 만든다.
    private RectTransform NewCard(string name, bool left, float x, float top, Vector2 size)
    {
        Image image = MapUi.NewImage(name, _safeArea, UIThemeStyle.Theme != null ? UIThemeStyle.Theme.Chip : null,
            new Color(1f, 1f, 1f, CardAlpha));
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = 2f;
        RectTransform rect = image.rectTransform;
        Vector2 corner = new Vector2(left ? 0f : 1f, 1f);
        rect.anchorMin = rect.anchorMax = rect.pivot = corner;
        rect.anchoredPosition = new Vector2(left ? x : -x, -top);
        rect.sizeDelta = size;
        return rect;
    }

    private TMP_Text NewText(Transform parent, string name, float size, Color color, TextAlignmentOptions alignment)
    {
        TMP_Text text = UIThemeStyle.CreateText(parent, name, string.Empty, _font, size, color,
            Vector2.zero, Vector2.zero, Vector2.zero);
        text.alignment = alignment;
        text.fontStyle = FontStyles.Bold;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    // 카드 위 끝에서 top만큼 내려온 높이 height 띠에 좌우 여백을 두고 놓는다. 피벗은 튀는 연출의 중심이다.
    private static void Inset(TMP_Text text, float left, float top, float right, float height, float pivotX = 0.5f)
    {
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(pivotX, 0.5f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private RectTransform BuildStageCard()
    {
        RectTransform card = NewCard("StageCard", true, Margin, Margin, new Vector2(StageCardWidth, StageCardHeight));
        _stageLabel = NewText(card, "StageLabel", 30f, LabelColor, TextAlignmentOptions.Left);
        Inset(_stageLabel, 30f, 18f, 24f, 40f);
        _stageName = NewText(card, "StageName", 52f, Color.white, TextAlignmentOptions.Left);
        Inset(_stageName, 30f, 58f, 24f, 66f);
        _stageName.enableAutoSizing = true;
        _stageName.fontSizeMin = 32f;
        _stageName.fontSizeMax = 52f;
        return card;
    }

    private RectTransform BuildPauseButton()
    {
        float x = Margin + StageCardWidth + CardGap;
        float top = Margin + (StageCardHeight - PauseButtonSize) * 0.5f;
        RectTransform rect = NewCard("PauseButton", true, x, top, new Vector2(PauseButtonSize, PauseButtonSize));
        rect.GetComponent<Image>().raycastTarget = true;
        _pauseButton = rect.gameObject.AddComponent<Button>();
        _pauseButton.onClick.AddListener(() => PauseRequested?.Invoke());

        IconGraphic icon = MapUi.New<IconGraphic>("Icon", rect);
        icon.IconShape = IconGraphic.Shape.Pause;
        icon.raycastTarget = false;
        MapUi.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f));
        return rect;
    }

    private RectTransform BuildHealthCard()
    {
        RectTransform card = NewCard("HealthCard", false, Margin, Margin, new Vector2(RightCardWidth, HealthCardHeight));
        HudHealth health = card.gameObject.AddComponent<HudHealth>();
        health.MinWidth = RightCardWidth;
        health.Build(_playerHealth, card);
        return card;
    }

    private RectTransform BuildScoreCard()
    {
        float top = Margin + HealthCardHeight + CardGap * 0.75f;
        RectTransform card = NewCard("ScoreCard", false, Margin, top, new Vector2(RightCardWidth, ScoreCardHeight));

        TMP_Text label = NewText(card, "ScoreLabel", 26f, LabelColor, TextAlignmentOptions.Left);
        label.text = "SCORE";
        Inset(label, 24f, 0f, 24f, ScoreCardHeight);

        TMP_Text value = NewText(card, "ScoreValue", 44f, Color.white, TextAlignmentOptions.Right);
        Inset(value, 110f, 0f, 24f, ScoreCardHeight, 1f);

        _score = card.gameObject.AddComponent<HudScore>();
        _score.Bind(value);
        return card;
    }

    // 개발자 모드에서만 보이는 창: 즉시 클리어 버튼과 진행 속도 표시. 둘 다 꺼지면 창도 숨긴다.
    private RectTransform BuildDevCard()
    {
        float top = Margin + HealthCardHeight + ScoreCardHeight + CardGap * 1.5f;
        _devCard = NewCard("DevCard", false, Margin, top, new Vector2(RightCardWidth + 40f, 0f));
        VerticalLayoutGroup layout = _devCard.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(18, 18, 16, 16);
        layout.spacing = 8f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        ContentSizeFitter fitter = _devCard.gameObject.AddComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        UITheme theme = UIThemeStyle.Theme;
        Image buttonImage = MapUi.NewImage("DevClearButton", _devCard, null, Color.white, raycast: true);
        buttonImage.gameObject.AddComponent<LayoutElement>().preferredHeight = 72f;
        DevClearButton = buttonImage.gameObject.AddComponent<Button>();
        TMP_Text buttonLabel = NewText(buttonImage.rectTransform, "Label", 32f, Color.white, TextAlignmentOptions.Center);
        MapUi.Stretch(buttonLabel.rectTransform);
        buttonLabel.text = "[DEV] 클리어";
        UIThemeStyle.StyleButton(DevClearButton, theme != null ? theme.ButtonNavy : null);
        DevClearButton.gameObject.SetActive(false);

        _devPaceText = NewText(_devCard, "DevPaceText", 26f, Color.white, TextAlignmentOptions.Center);
        _devPaceText.textWrappingMode = TextWrappingModes.Normal;
        _devPaceText.gameObject.SetActive(false);

        _devCard.gameObject.SetActive(false);
        return _devCard;
    }

    private RectTransform BuildEffectChips()
    {
        RectTransform root = MapUi.NewRect("EffectChips", _safeArea);
        root.anchorMin = root.anchorMax = root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = new Vector2(Margin, -(Margin + StageCardHeight + CardGap));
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
        UITheme theme = UIThemeStyle.Theme;
        if (theme != null) UIThemeStyle.AddBacking(_toastText, theme.PillPurple, Color.white, 1.5f, new Vector4(30f, 0f, 30f, 0f));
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
        ShowToast($"껍질 파괴! 남은 껍질 {shellsLeft}");
    }

    private void Update()
    {
        UpdateToast();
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

    public void SetHint(string text)
    {
        if (_hintText != null) _hintText.text = text;
    }

    public void ShowCenter(string text)
    {
        if (_centerText == null) return;
        _centerText.text = text;
        _centerText.gameObject.SetActive(true);
    }

    public void HideCenter()
    {
        if (_centerText != null) _centerText.gameObject.SetActive(false);
    }
}
