using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 환경설정 팝업. 항목은 처음 열 때 정의 목록(CreateItems)으로 만들어 묶음 제목 아래 한 줄에 하나씩 쌓는다. 새 설정은 정의 한 줄로 더한다.
// 묶음: 사운드 → 화면 → 개발자(에디터·디버그 빌드 전용) → 진행(초기화) → 버전.
// 패널 높이는 열 때 내용에 맞추고(최대 1440) 내용이 더 길면 끌기·휠로 스크롤한다.
// 열려 있는 동안에는 패널 크기를 바꾸지 않는다. 누르던 줄이 손가락 아래에서 움직이지 않게 하기 위해서다.
public class SettingsPopup : PopupBase
{
    private const float PanelMaxHeight = 1440f;      // 통계·퀘스트 팝업과 같은 높이
    private const float ViewportTopInset = 110f;     // 패널 위 가장자리 ~ 목록 (제목 띠 자리)
    private const float ViewportBottomInset = 90f;

    private const float HeaderHeight = 64f;
    private const float VolumeRowHeight = 150f;
    private const float SwitchRowHeight = 120f;
    private const float SwitchNoteRowHeight = 150f;
    private const float RowGap = 8f;
    private const float SectionGap = 24f;
    private const float IndentWidth = 40f;
    private const float RowPadding = 28f;
    private const float SwitchWidth = 128f;
    private const float SwitchHeight = 72f;
    private const float SliderHeight = 80f;
    private const float TrackHeight = 24f;
    private const float HandleSize = 70f;
    private const float ResetButtonHeight = 130f;
    private const float VersionHeight = 70f;

    // 초기화 안내 말풍선: 버튼 바로 위에 떠서 위 줄을 잠시 가린다(손가락이 버튼과 그 아래를 가리므로 위에 둔다).
    // 버튼에 바로 붙이고 폭도 버튼과 같게 해서 `진행` 제목을 다 덮는다. 바탕은 UI 키트의 안내 문구 막대(불투명)다.
    private const float BubbleHeight = 120f;
    private const float BubblePixelsPerUnit = 1.7f;
    private const float ConfirmBarInset = 60f;
    private const float ConfirmBarHeight = 10f;

    private const float ResetConfirmWindow = 3f;
    private const float ResetDoneDuration = 2f;
    private const float BubbleFadeTime = 0.15f;
    private const string ResetHintText = "계정 정보가 모두 초기화됩니다.\n한 번 더 눌러 초기화하세요.";
    private const string ResetDoneText = "초기화했습니다";

    private static readonly Color SectionColor = new Color(1f, 0.9f, 0.35f);   // 통계 팝업과 같다
    private static readonly Color RowColor = new Color(0.02f, 0.12f, 0.35f, 0.35f);
    private static readonly Color LabelColor = new Color(0.88f, 0.94f, 1f);
    private static readonly Color NoteColor = new Color(0.68f, 0.76f, 0.95f);
    private static readonly Color WarningColor = new Color(1f, 0.74f, 0.68f);
    private static readonly Color BubbleFallbackColor = new Color(0.04f, 0.1f, 0.28f);   // 테마가 없을 때만
    private static readonly Color TrackColor = new Color(0.05f, 0.1f, 0.3f);
    private static readonly Color FillColor = new Color(0.3f, 0.95f, 0.45f);
    private static readonly Color VersionColor = new Color(0.75f, 0.8f, 0.95f);

    [SerializeField] private TMP_Text _title;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectTransform _content;
    [SerializeField] private Sprite _sliderHandle;

    private enum ItemKind
    {
        Header,
        Volume,
        Switch,
        Reset,
        Version
    }

    private sealed class Item
    {
        public ItemKind Kind;
        public string Label;
        public string Note;           // 묶음 제목: 오른쪽 작은 글자, 스위치: 이름 아래 설명
        public bool Indent;
        public bool PreviewSfx;       // 볼륨: 손을 떼면 새 볼륨으로 클릭음을 들려준다
        public Func<bool> Visible;    // 없으면 늘 보인다
        public Func<float> GetVolume;
        public Action<float> SetVolume;
        public Func<bool> GetOn;
        public Action<bool> SetOn;

        public RectTransform Rect;
        public float Height;
        public ScrollAwareSlider Slider;
        public TMP_Text Value;
        public ToggleSwitch Switch;
    }

    private List<Item> _items;
    private bool _built;
    private TMP_FontAsset _font;
    private UITheme _theme;

    private CanvasGroup _bubble;
    private TMP_Text _bubbleText;
    private RectTransform _confirmBar;
    private float _resetArmedUntil = -1f;
    private float _resetDoneUntil = -1f;

    // 진행이 바뀌었을 때(초기화, 개발자 모드, 개발용 해금) 메인 화면이 표시를 갱신하도록 알린다.
    public event Action ProgressChanged;

    private List<Item> CreateItems() => new List<Item>
    {
        Header("사운드"),
        Volume("배경음악", () => GameSettings.BgmVolume, v => GameSettings.BgmVolume = v),
        Volume("효과음", () => GameSettings.SfxVolume, v => GameSettings.SfxVolume = v, previewSfx: true),

        Header("화면"),
        Switch("화면 흔들림", () => GameSettings.ScreenShake, v => GameSettings.ScreenShake = v),

        // 개발용 항목은 여기에만 둔다. 하위 항목은 개발자 모드가 켜져 있을 때만 보이고, 저장된 값은 그대로 남는다.
        Header("개발자", "에디터·디버그 빌드 전용", DevAvailable),
        Switch("개발자 모드", () => GameSettings.DevMode, OnDevModeChanged, visible: DevAvailable),
        Switch("스테이지 전체 해금", () => CampaignProgress.DevUnlockAll, OnDevUnlockChanged, indent: true, visible: DevOn),
        Switch("즉시 클리어 버튼", () => GameSettings.DevClearButton, v => GameSettings.DevClearButton = v,
            "게임 화면 오른쪽 위에 [DEV] 클리어 표시", indent: true, visible: DevOn),
        Switch("진행 속도 표시", () => GameSettings.DevPaceDisplay, v => GameSettings.DevPaceDisplay = v,
            "게임 화면에 [DEV] 속도·지표 표시", indent: true, visible: DevOn),

        Header("진행"),
        new Item { Kind = ItemKind.Reset },
        new Item { Kind = ItemKind.Version },
    };

    private static Item Header(string label, string note = null, Func<bool> visible = null) =>
        new Item { Kind = ItemKind.Header, Label = label, Note = note, Visible = visible };

    private static Item Volume(string label, Func<float> get, Action<float> set, bool previewSfx = false) =>
        new Item { Kind = ItemKind.Volume, Label = label, GetVolume = get, SetVolume = set, PreviewSfx = previewSfx };

    private static Item Switch(string label, Func<bool> get, Action<bool> set, string note = null, bool indent = false,
        Func<bool> visible = null) =>
        new Item { Kind = ItemKind.Switch, Label = label, GetOn = get, SetOn = set, Note = note, Indent = indent, Visible = visible };

    private static bool DevAvailable() => GameSettings.IsDevModeAvailable;
    private static bool DevOn() => GameSettings.DevMode;

    protected override void OnOpened()
    {
        if (!_built) Build();
        if (_content == null) return;

        RefreshVolumes();
        RefreshSwitches();
        ResetBubble();
        Layout();
        FitPanel();
        UpdateScrollable();

        // 열 때마다 맨 위에서 시작한다.
        if (_scroll != null) _scroll.StopMovement();
        _content.anchoredPosition = Vector2.zero;
    }

    protected override void OnClosed()
    {
        ResetBubble();
        GameSettings.Save();
    }

    private void Update()
    {
        if (_bubble == null) return;

        float now = Time.unscaledTime;
        if (_resetArmedUntil > 0f)
        {
            float remaining = _resetArmedUntil - now;
            if (remaining <= 0f) DisarmReset();
            else SetConfirmBar(remaining / ResetConfirmWindow);
        }
        else if (_resetDoneUntil > 0f && now >= _resetDoneUntil)
        {
            _resetDoneUntil = -1f;
        }

        bool show = _resetArmedUntil > 0f || _resetDoneUntil > 0f;
        _bubble.alpha = Mathf.MoveTowards(_bubble.alpha, show ? 1f : 0f, Time.unscaledDeltaTime / BubbleFadeTime);
        _bubble.blocksRaycasts = _bubble.alpha > 0f;
        float pop = Mathf.Lerp(0.92f, 1f, _bubble.alpha);
        _bubble.transform.localScale = new Vector3(pop, pop, 1f);
    }

    // ── 만들기 ─────────────────────────────────────────────

    private void Build()
    {
        _built = true;
        _items = CreateItems();
        if (_title != null) _title.text = "환경설정";
        if (_content == null) return;

        _font = _title != null ? _title.font : null;
        _theme = UIThemeStyle.Theme;

        foreach (Item item in _items)
        {
            switch (item.Kind)
            {
                case ItemKind.Header: BuildHeader(item); break;
                case ItemKind.Volume: BuildVolume(item); break;
                case ItemKind.Switch: BuildSwitch(item); break;
                case ItemKind.Reset: BuildReset(item); break;
                case ItemKind.Version: BuildVersion(item); break;
            }
        }

        if (_scroll != null) ScrollMoreHint.Attach(_scroll);
    }

    private void BuildHeader(Item item)
    {
        RectTransform row = CreateRow(item, "Section_" + item.Label, HeaderHeight, false);

        // 통계 팝업 묶음 제목과 같은 모양(노란 46pt, 왼쪽 여백 16)
        TMP_Text title = RowText(row, "Title", item.Label, 46f, SectionColor, TextAlignmentOptions.Left, 0f, HeaderHeight);
        title.rectTransform.offsetMin = new Vector2(16f, title.rectTransform.offsetMin.y);

        if (item.Note == null) return;
        TMP_Text note = RowText(row, "Note", item.Note, 28f, NoteColor, TextAlignmentOptions.Right, -4f, HeaderHeight);
        note.rectTransform.offsetMax = new Vector2(-16f, note.rectTransform.offsetMax.y);
    }

    private void BuildVolume(Item item)
    {
        RectTransform row = CreateRow(item, "Volume_" + item.Label, VolumeRowHeight, true);
        RowText(row, "Label", item.Label, 40f, LabelColor, TextAlignmentOptions.Left, 36f, 56f);
        item.Value = RowText(row, "Value", string.Empty, 40f, Color.white, TextAlignmentOptions.Right, 36f, 56f);

        item.Slider = CreateSlider(row);
        item.Slider.onValueChanged.AddListener(step => OnVolumeChanged(item, step));
        item.Slider.Released += GameSettings.Save;
        if (item.PreviewSfx) item.Slider.Released += UiAudio.Click;
    }

    // 5% 단위 볼륨 슬라이더(0~20칸). 줄 아래쪽에 놓고, 투명한 바탕 전체(높이 80)가 누르는 영역이다.
    private ScrollAwareSlider CreateSlider(RectTransform row)
    {
        RectTransform root = NewRect("Slider", row);
        root.anchorMin = new Vector2(0f, 0.5f);
        root.anchorMax = new Vector2(1f, 0.5f);
        root.offsetMin = new Vector2(RowPadding, -32f - SliderHeight * 0.5f);
        root.offsetMax = new Vector2(-RowPadding, -32f + SliderHeight * 0.5f);
        root.gameObject.AddComponent<Image>().color = Color.clear;

        Bar(StretchX(NewRect("Background", root), 0f, TrackHeight), TrackColor);

        // 슬라이더는 채움의 앵커만 움직인다. 왼쪽을 손잡이 반지름만큼 늘려 막대 왼쪽 끝부터 채워 보이게 한다.
        RectTransform fillArea = StretchX(NewRect("Fill Area", root), HandleSize * 0.5f, TrackHeight);
        RectTransform fill = NewRect("Fill", fillArea);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = new Vector2(-HandleSize * 0.5f, 0f);
        fill.offsetMax = Vector2.zero;
        Bar(fill, FillColor);

        RectTransform handleArea = StretchX(NewRect("Handle Slide Area", root), HandleSize * 0.5f, HandleSize);
        RectTransform handleRect = NewRect("Handle", handleArea);
        handleRect.sizeDelta = new Vector2(HandleSize, 0f);
        Image handle = handleRect.gameObject.AddComponent<Image>();
        handle.sprite = _sliderHandle;
        handle.preserveAspect = true;
        handle.raycastTarget = false;

        ScrollAwareSlider slider = root.gameObject.AddComponent<ScrollAwareSlider>();
        slider.fillRect = fill;
        slider.handleRect = handleRect;
        slider.targetGraphic = handle;
        slider.direction = Slider.Direction.LeftToRight;
        slider.minValue = 0f;
        slider.maxValue = GameSettings.VolumeSteps;
        slider.wholeNumbers = true;
        slider.navigation = new Navigation { mode = Navigation.Mode.None };
        return slider;
    }

    private void BuildSwitch(Item item)
    {
        bool hasNote = item.Note != null;
        RectTransform row = CreateRow(item, "Switch_" + item.Label, hasNote ? SwitchNoteRowHeight : SwitchRowHeight, true);

        float reserve = SwitchWidth + 24f;
        RowText(row, "Label", item.Label, 40f, LabelColor, TextAlignmentOptions.Left, hasNote ? 20f : 0f, 56f, reserve);
        if (hasNote) RowText(row, "Note", item.Note, 28f, NoteColor, TextAlignmentOptions.Left, -28f, 40f, reserve);

        RectTransform graphicRect = NewRect("Switch", row);
        graphicRect.anchorMin = graphicRect.anchorMax = new Vector2(1f, 0.5f);
        graphicRect.pivot = new Vector2(1f, 0.5f);
        graphicRect.anchoredPosition = new Vector2(-RowPadding, 0f);
        graphicRect.sizeDelta = new Vector2(SwitchWidth, SwitchHeight);
        SwitchGraphic graphic = graphicRect.gameObject.AddComponent<SwitchGraphic>();
        graphic.raycastTarget = false;

        // 줄 전체가 누르는 영역이다(이름 글자를 눌러도 바뀐다).
        Image background = row.GetComponent<Image>();
        background.raycastTarget = true;
        ToggleSwitch toggle = row.gameObject.AddComponent<ToggleSwitch>();
        toggle.targetGraphic = background;
        toggle.transition = Selectable.Transition.None;
        toggle.Graphic = graphic;
        toggle.ValueChanged += on => OnSwitchChanged(item, on);
        item.Switch = toggle;
    }

    private void BuildReset(Item item)
    {
        RectTransform row = CreateRow(item, "Reset", ResetButtonHeight, false);

        RectTransform buttonRect = NewRect("ResetButton", row);
        buttonRect.anchorMin = Vector2.zero;
        buttonRect.anchorMax = Vector2.one;
        buttonRect.offsetMin = Vector2.zero;
        buttonRect.offsetMax = Vector2.zero;
        Image buttonImage = buttonRect.gameObject.AddComponent<Image>();
        Button button = buttonRect.gameObject.AddComponent<Button>();
        button.targetGraphic = buttonImage;
        button.onClick.AddListener(OnResetClicked);
        Fill(UIThemeStyle.CreateText(buttonRect, "Label", "초기화", _font, 52f, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero).rectTransform);
        UIThemeStyle.StyleButton(button, _theme != null ? _theme.ButtonRed : null);

        // 첫 누름 뒤 3초 동안 줄어드는 막대(버튼 안쪽 아래)
        _confirmBar = NewRect("ConfirmBar", buttonRect);
        _confirmBar.anchorMin = _confirmBar.anchorMax = Vector2.zero;
        _confirmBar.pivot = Vector2.zero;
        _confirmBar.anchoredPosition = new Vector2(ConfirmBarInset, 22f);
        _confirmBar.sizeDelta = new Vector2(0f, ConfirmBarHeight);
        Bar(_confirmBar, new Color(1f, 1f, 1f, 0.85f));
        _confirmBar.gameObject.SetActive(false);

        // 말풍선은 이 줄의 자식이라 앞선 줄들보다 나중에 그려져 위에 뜬다. 보이는 동안에는 아래 줄을 누르지 못하게 막는다.
        RectTransform bubbleRect = NewRect("Bubble", row);
        bubbleRect.anchorMin = new Vector2(0f, 1f);
        bubbleRect.anchorMax = new Vector2(1f, 1f);
        bubbleRect.pivot = new Vector2(0.5f, 0f);
        bubbleRect.offsetMin = Vector2.zero;
        bubbleRect.offsetMax = new Vector2(0f, BubbleHeight);
        Image bubbleImage = bubbleRect.gameObject.AddComponent<Image>();
        bubbleImage.color = BubbleFallbackColor;
        if (_theme != null) UIThemeStyle.SetSliced(bubbleImage, _theme.BarDark, Color.white, BubblePixelsPerUnit);
        _bubbleText = UIThemeStyle.CreateText(bubbleRect, "Text", string.Empty, _font, 34f, WarningColor,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Fill(_bubbleText.rectTransform);
        _bubbleText.textWrappingMode = TextWrappingModes.Normal;
        _bubble = bubbleRect.gameObject.AddComponent<CanvasGroup>();
        _bubble.alpha = 0f;
        _bubble.blocksRaycasts = false;
    }

    private void BuildVersion(Item item)
    {
        RectTransform row = CreateRow(item, "Version", VersionHeight, false);
        RowText(row, "Text", "v" + Application.version, 32f, VersionColor, TextAlignmentOptions.Center, 0f, VersionHeight);
    }

    // 내용 폭에 맞춰 늘어나는 줄. 세로 위치는 Layout이 정한다. plate면 통계 팝업과 같은 줄 바탕을 깐다.
    private RectTransform CreateRow(Item item, string name, float height, bool plate)
    {
        RectTransform rect = NewRect(name, _content);
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(item.Indent ? IndentWidth : 0f, -height);
        rect.offsetMax = Vector2.zero;

        if (plate)
        {
            Image background = rect.gameObject.AddComponent<Image>();
            background.raycastTarget = false;
            background.color = RowColor;
            if (_theme != null) UIThemeStyle.SetSliced(background, _theme.BarLight, RowColor, 2.5f);
        }

        item.Rect = rect;
        item.Height = height;
        return rect;
    }

    // 줄 폭에 맞춰 늘어나는 한 줄 글자. centerY는 줄 가운데 기준, rightReserve는 오른쪽에 비워 둘 폭(스위치 자리).
    private TMP_Text RowText(RectTransform row, string name, string content, float size, Color color,
        TextAlignmentOptions alignment, float centerY, float height, float rightReserve = 0f)
    {
        TMP_Text text = UIThemeStyle.CreateText(row, name, content, _font, size, color,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.offsetMin = new Vector2(RowPadding, centerY - height * 0.5f);
        rect.offsetMax = new Vector2(-RowPadding - rightReserve, centerY + height * 0.5f);
        text.alignment = alignment;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        return text;
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        RectTransform rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    // 부모 폭에 맞춰 늘어나고(양옆 inset만큼 안쪽) 세로 가운데에 height 높이로 놓는다.
    private static RectTransform StretchX(RectTransform rect, float inset, float height)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.offsetMin = new Vector2(inset, -height * 0.5f);
        rect.offsetMax = new Vector2(-inset, height * 0.5f);
        return rect;
    }

    private static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // 끝이 둥근 막대(볼륨 막대, 초기화 확인 막대)
    private void Bar(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.raycastTarget = false;
        image.color = color;
        if (_theme != null) UIThemeStyle.SetSliced(image, _theme.BarLight, color, 5.5f);
    }

    // ── 배치 ─────────────────────────────────────────────

    // 보이는 항목만 위에서부터 쌓고 내용 높이를 맞춘다.
    private void Layout()
    {
        if (_content == null) return;

        float y = 0f;
        bool first = true;
        foreach (Item item in _items)
        {
            bool visible = item.Visible == null || item.Visible();
            item.Rect.gameObject.SetActive(visible);
            if (!visible) continue;

            if (item.Kind == ItemKind.Header && !first) y -= SectionGap;
            first = false;

            item.Rect.offsetMax = new Vector2(0f, y);
            item.Rect.offsetMin = new Vector2(item.Rect.offsetMin.x, y - item.Height);
            y -= item.Height + (item.Kind == ItemKind.Header ? 0f : RowGap);
        }

        _content.sizeDelta = new Vector2(_content.sizeDelta.x, -y);
        UpdateScrollable();
    }

    // 패널 높이를 내용에 맞춘다(최대 1440). 목록 영역은 패널 위아래에 붙어 있어 함께 늘어난다.
    private void FitPanel()
    {
        if (_panel == null) return;
        float height = Mathf.Min(PanelMaxHeight, _content.sizeDelta.y + ViewportTopInset + ViewportBottomInset);
        _panel.sizeDelta = new Vector2(_panel.sizeDelta.x, height);
    }

    // 내용이 보이는 영역보다 짧으면 스크롤을 꺼서 끌어도 목록이 출렁이지 않게 한다.
    private void UpdateScrollable()
    {
        if (_scroll == null) return;

        RectTransform view = _scroll.viewport != null ? _scroll.viewport : (RectTransform)_scroll.transform;
        bool scrollable = _content.sizeDelta.y > view.rect.height + 0.5f;
        _scroll.vertical = scrollable;
        if (scrollable) return;

        _scroll.StopMovement();
        _content.anchoredPosition = Vector2.zero;
    }

    // ── 값 ─────────────────────────────────────────────

    // 저장된 볼륨을 5% 단위로 맞춰 넣는다.
    private void RefreshVolumes()
    {
        foreach (Item item in _items)
        {
            if (item.Kind != ItemKind.Volume || item.Slider == null) continue;

            int step = Mathf.RoundToInt(item.GetVolume() * GameSettings.VolumeSteps);
            item.SetVolume((float)step / GameSettings.VolumeSteps);
            item.Slider.SetValueWithoutNotify(step);
            item.Value.text = Percent(item.GetVolume());
        }
    }

    // 스위치를 저장된 값에 맞춘다. 값이 같은 스위치(방금 누른 것)의 연출은 건드리지 않는다.
    private void RefreshSwitches()
    {
        foreach (Item item in _items)
        {
            if (item.Kind == ItemKind.Switch && item.Switch != null) item.Switch.SetIsOn(item.GetOn(), false);
        }
    }

    private void OnVolumeChanged(Item item, float step)
    {
        float volume = step / GameSettings.VolumeSteps;
        item.SetVolume(volume);
        item.Value.text = Percent(volume);
    }

    private static string Percent(float volume) => Mathf.RoundToInt(volume * 100f) + "%";

    // 개발자 모드처럼 다른 줄을 보이거나 숨기는 항목이 있으므로 값과 배치를 다시 맞춘다.
    private void OnSwitchChanged(Item item, bool on)
    {
        item.SetOn(on);
        RefreshSwitches();
        Layout();
    }

    // 개발자 모드를 끄면 전체 해금도 효과가 사라지므로 진행 표시를 갱신한다.
    private void OnDevModeChanged(bool on)
    {
        GameSettings.DevMode = on;
        ProgressChanged?.Invoke();
    }

    private void OnDevUnlockChanged(bool on)
    {
        CampaignProgress.DevUnlockAll = on;
        ProgressChanged?.Invoke();
    }

    // ── 진행 초기화 (3초 안에 두 번 눌러 확인) ─────────────────────────────────────────────

    private void OnResetClicked()
    {
        if (_resetArmedUntil < 0f)
        {
            _resetArmedUntil = Time.unscaledTime + ResetConfirmWindow;
            _resetDoneUntil = -1f;
            ShowBubble(ResetHintText, WarningColor);
            _confirmBar.gameObject.SetActive(true);
            SetConfirmBar(1f);
            UiAudio.Play(SfxId.UiWarn);
            return;
        }

        DisarmReset();
        CampaignProgress.ResetAll();
        UiAudio.Play(SfxId.UiReset);
        ProgressChanged?.Invoke();
        _resetDoneUntil = Time.unscaledTime + ResetDoneDuration;
        ShowBubble(ResetDoneText, LabelColor);
    }

    private void ShowBubble(string text, Color color)
    {
        _bubbleText.text = text;
        _bubbleText.color = color;
    }

    private void SetConfirmBar(float ratio)
    {
        float width = ((RectTransform)_confirmBar.parent).rect.width - ConfirmBarInset * 2f;
        _confirmBar.sizeDelta = new Vector2(Mathf.Max(0f, width * ratio), ConfirmBarHeight);
    }

    private void DisarmReset()
    {
        _resetArmedUntil = -1f;
        if (_confirmBar != null) _confirmBar.gameObject.SetActive(false);
    }

    // 팝업을 열고 닫을 때 처음 상태(말풍선 없음)로 돌린다.
    private void ResetBubble()
    {
        DisarmReset();
        _resetDoneUntil = -1f;
        if (_bubble == null) return;
        _bubble.alpha = 0f;
        _bubble.blocksRaycasts = false;
    }
}
