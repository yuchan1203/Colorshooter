using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 환경설정 팝업. 항목은 처음 열 때 정의 목록(CreateItems)으로 만들어 묶음 제목 아래 한 줄에 하나씩 쌓는다. 새 설정은 정의 한 줄로 더한다.
// 묶음: 사운드 → 화면 → 개발자(에디터·디버그 빌드 전용) → 진행(초기화, 두 번 눌러 확인은 ResetConfirmButton) → 버전.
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
    private const float TrackHeight = 28f;
    private const float HandleSize = 60f;
    private const float SliderCenterY = -20f;   // 줄 가운데 기준. 손잡이 두께가 줄 판 아래 가장자리에 걸리지 않을 만큼 올린다
    private const float ResetButtonHeight = 130f;
    private const float ActionButtonWidth = 150f;
    private const float ActionButtonHeight = 72f;
    private const float VersionHeight = 70f;

    private const float NoteFade = 0.35f;   // 설명·버전 글자: 글 판 글자색을 바탕 쪽으로 섞는 정도

    [SerializeField] private TMP_Text _title;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectTransform _content;

    private enum ItemKind
    {
        Header,
        Volume,
        Switch,
        Reset,
        Version,
        Action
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
        public string ButtonLabel;    // 동작 줄: 오른쪽 버튼 글자
        public Action OnPressed;

        public RectTransform Rect;
        public float Height;
        public ScrollAwareSlider Slider;
        public TMP_Text Value;
        public ToggleSwitch Switch;
    }

    private List<Item> _items;
    private bool _built;
    private TMP_FontAsset _font;
    private ResetConfirmButton _resetButton;
    private Color _sectionColor;
    private Color _labelColor;
    private Color _noteColor;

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
        ActionRow("프롤로그 다시 보기", "보기", PrologueDirector.Replay),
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

    private static Item ActionRow(string label, string buttonLabel, Action onPressed) =>
        new Item { Kind = ItemKind.Action, Label = label, ButtonLabel = buttonLabel, OnPressed = onPressed };

    private static bool DevAvailable() => GameSettings.IsDevModeAvailable;
    private static bool DevOn() => GameSettings.DevMode;

    protected override void OnOpened()
    {
        if (!_built) Build();
        if (_content == null) return;

        RefreshVolumes();
        RefreshSwitches();
        if (_resetButton != null) _resetButton.Cancel();
        Layout();
        FitPanel();
        UpdateScrollable();

        // 열 때마다 맨 위에서 시작한다.
        if (_scroll != null) _scroll.StopMovement();
        _content.anchoredPosition = Vector2.zero;
    }

    protected override void OnClosed()
    {
        if (_resetButton != null) _resetButton.Cancel();
        GameSettings.Save();
    }

    // ── 만들기 ─────────────────────────────────────────────

    private void Build()
    {
        _built = true;
        _items = CreateItems();
        if (_title != null)
        {
            _title.text = "환경설정";
            JellyStyle.Label(_title, UIRole.Menu);
        }
        if (_content == null) return;

        _font = _title != null ? _title.font : null;
        UIRoleColors paper = GameAssets.UIPalette.Get(UIRole.Paper);
        _sectionColor = GameAssets.UIPalette.Get(UIRole.Menu).Edge;   // 통계 팝업 묶음 제목과 같다
        _labelColor = paper.Text;
        _noteColor = Color.Lerp(paper.Text, paper.Fill, NoteFade);

        foreach (Item item in _items)
        {
            switch (item.Kind)
            {
                case ItemKind.Header: BuildHeader(item); break;
                case ItemKind.Volume: BuildVolume(item); break;
                case ItemKind.Switch: BuildSwitch(item); break;
                case ItemKind.Reset: BuildReset(item); break;
                case ItemKind.Version: BuildVersion(item); break;
                case ItemKind.Action: BuildAction(item); break;
            }
        }

        if (_scroll != null) ScrollMoreHint.Attach(_scroll);
    }

    private void BuildHeader(Item item)
    {
        RectTransform row = CreateRow(item, "Section_" + item.Label, HeaderHeight, false);

        // 통계 팝업 묶음 제목과 같은 모양(메뉴 윤곽색 본문 크기, 왼쪽 여백 16)
        TMP_Text title = RowText(row, "Title", item.Label, UiText.Body, _sectionColor, TextAlignmentOptions.Left, 0f, HeaderHeight);
        title.rectTransform.offsetMin = new Vector2(16f, title.rectTransform.offsetMin.y);

        if (item.Note == null) return;
        TMP_Text note = RowText(row, "Note", item.Note, UiText.Small, _noteColor, TextAlignmentOptions.Right, -4f, HeaderHeight);
        note.rectTransform.offsetMax = new Vector2(-16f, note.rectTransform.offsetMax.y);
    }

    private void BuildVolume(Item item)
    {
        RectTransform row = CreateRow(item, "Volume_" + item.Label, VolumeRowHeight, true);
        RowText(row, "Label", item.Label, UiText.Body, _labelColor, TextAlignmentOptions.Left, 36f, 56f);
        item.Value = RowText(row, "Value", string.Empty, UiText.Body, _labelColor, TextAlignmentOptions.Right, 36f, 56f);

        item.Slider = CreateSlider(row);
        item.Slider.onValueChanged.AddListener(step => OnVolumeChanged(item, step));
        item.Slider.Released += GameSettings.Save;
        if (item.PreviewSfx) item.Slider.Released += UiAudio.Click;
    }

    // 5% 단위 볼륨 슬라이더(0~20칸). 줄 아래쪽에 놓고, 투명한 바탕 전체(높이 80)가 누르는 영역이다.
    // 홈은 어두운 판, 채움은 주 행동 색(둘 다 두께 없이 납작하게), 손잡이는 메뉴 색 톤 윤곽 원이다.
    private ScrollAwareSlider CreateSlider(RectTransform row)
    {
        RectTransform root = NewRect("Slider", row);
        root.anchorMin = new Vector2(0f, 0.5f);
        root.anchorMax = new Vector2(1f, 0.5f);
        root.offsetMin = new Vector2(RowPadding, SliderCenterY - SliderHeight * 0.5f);
        root.offsetMax = new Vector2(-RowPadding, SliderCenterY + SliderHeight * 0.5f);
        root.gameObject.AddComponent<Image>().color = Color.clear;

        Bar(StretchX(NewRect("Background", root), 0f, TrackHeight), UIRole.Dark);

        // 슬라이더는 채움의 앵커만 움직인다. 왼쪽을 손잡이 반지름만큼 늘려 막대 왼쪽 끝부터 채워 보이게 한다.
        RectTransform fillArea = StretchX(NewRect("Fill Area", root), HandleSize * 0.5f, TrackHeight);
        RectTransform fill = NewRect("Fill", fillArea);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(0f, 1f);
        fill.offsetMin = new Vector2(-HandleSize * 0.5f, 0f);
        fill.offsetMax = Vector2.zero;
        Bar(fill, UIRole.Primary);

        // 손잡이: 몸(두께를 뺀 자리)이 막대 가운데에 오도록 아래로 두께만큼 늘린다. 슬라이더는 앵커만 바꾼다.
        RectTransform handleArea = StretchX(NewRect("Handle Slide Area", root), HandleSize * 0.5f, HandleSize);
        RectTransform handleRect = NewRect("Handle", handleArea);
        JellyBoxGraphic handle = handleRect.gameObject.AddComponent<JellyBoxGraphic>();
        handle.Role = UIRole.Menu;
        handle.Radius = 999f;
        handle.raycastTarget = false;
        float depth = handle.Depth;
        handleRect.sizeDelta = new Vector2(HandleSize, depth);
        handleRect.anchoredPosition = new Vector2(0f, -depth * 0.5f);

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
        RowText(row, "Label", item.Label, UiText.Body, _labelColor, TextAlignmentOptions.Left, hasNote ? 20f : 0f, 56f, reserve);
        if (hasNote) RowText(row, "Note", item.Note, UiText.Small, _noteColor, TextAlignmentOptions.Left, -28f, 40f, reserve);

        RectTransform graphicRect = NewRect("Switch", row);
        graphicRect.anchorMin = graphicRect.anchorMax = new Vector2(1f, 0.5f);
        graphicRect.pivot = new Vector2(1f, 0.5f);
        graphicRect.anchoredPosition = new Vector2(-RowPadding, RowLift(row));
        graphicRect.sizeDelta = new Vector2(SwitchWidth, SwitchHeight);
        SwitchGraphic graphic = graphicRect.gameObject.AddComponent<SwitchGraphic>();
        graphic.raycastTarget = false;

        // 줄 전체가 누르는 영역이다(이름 글자를 눌러도 바뀐다).
        JellyBoxGraphic background = row.GetComponent<JellyBoxGraphic>();
        background.raycastTarget = true;
        ToggleSwitch toggle = row.gameObject.AddComponent<ToggleSwitch>();
        toggle.targetGraphic = background;
        toggle.transition = Selectable.Transition.None;
        toggle.Graphic = graphic;
        toggle.ValueChanged += on => OnSwitchChanged(item, on);
        item.Switch = toggle;
    }

    // 이름과 오른쪽 메뉴 색 버튼 한 줄(프롤로그 다시 보기). 버튼만 누를 수 있다.
    private void BuildAction(Item item)
    {
        RectTransform row = CreateRow(item, "Action_" + item.Label, SwitchRowHeight, true);
        RowText(row, "Label", item.Label, UiText.Body, _labelColor, TextAlignmentOptions.Left, 0f, 56f, ActionButtonWidth + 24f);

        JellyBoxGraphic box = JellyStyle.Box(row, "Button", UIRole.Menu);
        RectTransform rect = box.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(ActionButtonWidth, ActionButtonHeight + box.Depth);
        rect.anchoredPosition = new Vector2(-RowPadding, RowLift(row) - box.Depth * 0.5f);

        TMP_Text label = JellyStyle.CreateText(rect, "Label", item.ButtonLabel, _font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, box.Depth * 0.5f), new Vector2(ActionButtonWidth, ActionButtonHeight));
        JellyStyle.Label(label, UIRole.Menu);

        Button button = box.gameObject.AddComponent<Button>();
        JellyStyle.MakeButton(button, label.rectTransform);
        UiAudio.AddClick(button);
        button.onClick.AddListener(() => item.OnPressed?.Invoke());
    }

    private void BuildReset(Item item)
    {
        RectTransform row = CreateRow(item, "Reset", ResetButtonHeight, false);
        _resetButton = ResetConfirmButton.Create(row, _font);
        _resetButton.Confirmed += OnResetConfirmed;
    }

    private void BuildVersion(Item item)
    {
        RectTransform row = CreateRow(item, "Version", VersionHeight, false);
        RowText(row, "Text", "v" + Application.version, UiText.Small, _noteColor, TextAlignmentOptions.Center, 0f, VersionHeight);
    }

    // 내용 폭에 맞춰 늘어나는 줄. 세로 위치는 Layout이 정한다. plate면 통계 팝업과 같은 목록 줄 판(흰 바탕, 연한 윤곽)을 깐다.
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
            JellyBoxGraphic background = rect.gameObject.AddComponent<JellyBoxGraphic>();
            background.SetColors(GameAssets.UIPalette.RowFill, GameAssets.UIPalette.RowEdge);
            background.raycastTarget = false;
        }

        item.Rect = rect;
        item.Height = height;
        return rect;
    }

    // 줄 폭에 맞춰 늘어나는 한 줄 글자. centerY는 줄 판의 몸(두께를 뺀 자리) 가운데 기준, rightReserve는 오른쪽에 비워 둘 폭(스위치 자리).
    private TMP_Text RowText(RectTransform row, string name, string content, float size, Color color,
        TextAlignmentOptions alignment, float centerY, float height, float rightReserve = 0f)
    {
        centerY += RowLift(row);
        TMP_Text text = JellyStyle.CreateText(row, name, content, _font, size, color,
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

    // 줄 판이 있으면 몸 가운데가 줄 가운데보다 두께의 절반만큼 위에 있다.
    private static float RowLift(RectTransform row)
    {
        JellyBoxGraphic plate = row.GetComponent<JellyBoxGraphic>();
        return plate != null ? plate.Depth * 0.5f : 0f;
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

    // 끝이 둥근 납작한 막대(볼륨 막대의 홈과 채움)
    private static void Bar(RectTransform rect, UIRole role)
    {
        JellyBoxGraphic bar = rect.gameObject.AddComponent<JellyBoxGraphic>();
        bar.Role = role;
        bar.Flat = true;
        bar.Radius = 999f;
        bar.raycastTarget = false;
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

    // 진행 초기화: 초기화 버튼을 3초 안에 두 번 눌러 확인했을 때
    private void OnResetConfirmed()
    {
        CampaignProgress.ResetAll();
        ProgressChanged?.Invoke();
    }
}
