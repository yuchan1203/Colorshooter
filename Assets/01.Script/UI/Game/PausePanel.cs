using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 게임 화면 일시정지 팝업(계속, 다시 도전, 스테이지 선택). GameHUD가 코드로 만든다.
// 일시정지 중에는 timeScale이 0이므로 연출은 실제 시간으로 돈다. 열고 닫는 소리는 StagePause가 일시정지·재개 소리로 낸다.
public class PausePanel : MonoBehaviour
{
    private const float RibbonHeight = 170f;
    private const float ButtonWidth = 560f;
    private const float ButtonHeight = 140f;
    private const float HintFade = 0.35f;    // 단축키 안내 글자는 글 판 글자색을 바탕 쪽으로 이만큼 섞는다
    private const float PanelHeight = 860f;
    private const float KeyHintY = 85f;      // 패널 아래 끝에서 단축키 안내 줄 가운데까지
    private const float KeyHintMaxWidth = 720f;
    private const float KeyCapHeight = 68f;
    private const float KeyCapWide = 104f;   // Esc
    private const float KeyCapNarrow = 68f;  // 한 글자 키
    private const float KeyLabelGap = 14f;   // 키캡과 동작 이름 사이
    private const float KeyGroupGap = 30f;   // 키 묶음 사이

    public event Action ResumeRequested;
    public event Action RetryRequested;
    public event Action HomeRequested;

    private CanvasGroup _group;
    private RectTransform _panel;
    private RectTransform _keyHint;
    private Coroutine _anim;

    public bool IsOpen { get; private set; }

    private RectTransform _cards;
    private TMP_FontAsset _font;
    private const float CardScale = 0.8f;
    private const float CardGap = 16f;
    private const float CardRoom = 150f;    // 패널을 올리지 않고 패널 아래에 들어가는 카드 높이

    // 판은 글 판, 제목 리본은 메뉴 색, 버튼은 계속하기(주 행동)·다시 도전(메뉴)·스테이지 선택(돌아가기) 판이다(GameDesign 7.3).
    public void Build(TMP_FontAsset font)
    {
        _font = font;
        UIPalette palette = GameAssets.UIPalette;
        UIRoleColors paper = palette.Get(UIRole.Paper);
        RectTransform root = (RectTransform)transform;
        MapUi.Stretch(root);
        _group = gameObject.AddComponent<CanvasGroup>();

        // 바탕을 누르면 계속한다(메인 화면 팝업과 같은 습관).
        Image dim = MapUi.NewImage("Dim", root, null, palette.Dim, raycast: true);
        MapUi.Stretch(dim.rectTransform);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => ResumeRequested?.Invoke());

        JellyBoxGraphic panel = MapUi.New<JellyBoxGraphic>("Panel", root);
        panel.Role = UIRole.Paper;
        panel.Large = true;
        _panel = panel.rectTransform;
        MapUi.Place(_panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, PanelHeight));

        JellyBoxGraphic ribbon = MapUi.New<JellyBoxGraphic>("TitleRibbon", _panel);
        ribbon.Role = UIRole.Menu;
        ribbon.Large = true;
        ribbon.raycastTarget = false;
        MapUi.Place(ribbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(660f, RibbonHeight));
        TMP_Text title = JellyStyle.CreateText(ribbon.rectTransform, "Title", "일시정지", font, UiText.Display, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, ribbon.Depth * 0.5f), new Vector2(600f, RibbonHeight - ribbon.Depth));
        title.fontStyle = FontStyles.Bold;
        JellyStyle.Label(title, UIRole.Menu);

        AddButton("ResumeButton", "계속하기", UIRole.Primary, font, -210f, false, () => ResumeRequested?.Invoke());
        AddButton("RetryButton", "다시 도전", UIRole.Menu, font, -380f, true, () => RetryRequested?.Invoke());
        AddButton("HomeButton", "스테이지 선택", UIRole.Back, font, -550f, true, () => HomeRequested?.Invoke());

        BuildKeyHint(font, paper, panel.Depth);

        gameObject.SetActive(false);
    }

    // 단축키 안내: 인게임 발사 버튼 옆 J/K/L처럼 눌러야 할 키를 키캡(어두운 판 + 흰 글자)으로 보이고, 옆에 동작 이름을 적는다.
    // 키캡과 글자의 폭은 글자 길이에 맞춰 한 줄로 가운데 모은다. 줄이 패널 폭보다 길면 통째로 줄인다.
    private void BuildKeyHint(TMP_FontAsset font, UIRoleColors paper, float panelDepth)
    {
        _keyHint = MapUi.NewRect("KeyHint", _panel);
        MapUi.Place(_keyHint, new Vector2(0.5f, 0f), new Vector2(0f, KeyHintY + panelDepth * 0.5f), new Vector2(KeyHintMaxWidth, KeyCapHeight));

        Color labelColor = Color.Lerp(paper.Text, paper.Fill, HintFade);
        (string key, string action)[] entries = { ("Esc", "계속"), ("R", "다시 도전"), ("Q", "스테이지 선택") };
        float[] capWidths = new float[entries.Length];
        TMP_Text[] labels = new TMP_Text[entries.Length];
        float[] labelWidths = new float[entries.Length];

        float total = KeyGroupGap * (entries.Length - 1);
        for (int i = 0; i < entries.Length; i++)
        {
            labels[i] = JellyStyle.CreateText(_keyHint, $"Action{entries[i].key}", entries[i].action, font, UiText.Small, labelColor,
                new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(10f, KeyCapHeight));
            labels[i].textWrappingMode = TextWrappingModes.NoWrap;
            labelWidths[i] = labels[i].GetPreferredValues(entries[i].action).x;
            capWidths[i] = entries[i].key.Length > 1 ? KeyCapWide : KeyCapNarrow;
            total += capWidths[i] + KeyLabelGap + labelWidths[i];
        }

        float x = -total * 0.5f;
        for (int i = 0; i < entries.Length; i++)
        {
            CreateKeyCap(entries[i].key, font, x + capWidths[i] * 0.5f, capWidths[i]);
            x += capWidths[i] + KeyLabelGap;

            RectTransform label = labels[i].rectTransform;
            label.sizeDelta = new Vector2(labelWidths[i] + 4f, KeyCapHeight);
            label.anchoredPosition = new Vector2(x + labelWidths[i] * 0.5f, 0f);
            x += labelWidths[i] + KeyGroupGap;
        }

        if (total > KeyHintMaxWidth) _keyHint.localScale = Vector3.one * (KeyHintMaxWidth / total);
    }

    private void CreateKeyCap(string key, TMP_FontAsset font, float x, float width)
    {
        JellyBoxGraphic cap = MapUi.New<JellyBoxGraphic>($"Key{key}", _keyHint);
        cap.Role = UIRole.Dark;
        cap.raycastTarget = false;
        MapUi.Place(cap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(width, KeyCapHeight - 8f + cap.Depth));
        TMP_Text label = JellyStyle.CreateText(cap.rectTransform, "Label", key, font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, cap.Depth * 0.5f + 2f), new Vector2(width - 8f, 56f));
        label.fontStyle = FontStyles.Bold;
        JellyStyle.Label(label, UIRole.Dark);
    }

    // 계속하기는 재개 소리가 따로 나므로 클릭음을 붙이지 않는다.
    private void AddButton(string name, string label, UIRole role, TMP_FontAsset font, float y, bool click, Action onClick)
    {
        JellyBoxGraphic box = MapUi.New<JellyBoxGraphic>(name, _panel);
        box.Role = role;
        MapUi.Place(box.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(ButtonWidth, ButtonHeight));
        Button button = box.gameObject.AddComponent<Button>();
        TMP_Text text = JellyStyle.CreateText(box.rectTransform, "Label", label, font, UiText.Title, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, box.Depth * 0.5f + 2f), new Vector2(520f, ButtonHeight - box.Depth));
        text.fontStyle = FontStyles.Bold;
        JellyStyle.Label(text, role);
        JellyStyle.MakeButton(button, text.rectTransform);
        if (click) UiAudio.AddClick(button);
        button.onClick.AddListener(() => onClick());
    }

    // 이번 스테이지의 안내 카드를 패널 아래에 다시 보인다(움직이지 않는 첫 장면).
    // 카드가 있으면 패널을 그만큼 올려 카드가 조작 띠에 닿지 않게 한다.
    public void SetCards(IReadOnlyList<string> keys)
    {
        if (_cards == null)
        {
            _cards = MapUi.NewRect("Cards", (RectTransform)transform);
            _cards.anchorMin = _cards.anchorMax = new Vector2(0.5f, 0.5f);
        }
        for (int i = _cards.childCount - 1; i >= 0; i--) Destroy(_cards.GetChild(i).gameObject);

        float y = 0f;
        if (keys != null)
        {
            foreach (string key in keys)
            {
                IntroCards.Entry entry = IntroCards.Find(key);
                if (entry == null) continue;
                IntroCardView card = IntroCardView.Create(_cards, entry, _font, CardScale, false);
                RectTransform rect = (RectTransform)card.transform;
                rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
                rect.pivot = new Vector2(0.5f, 1f);
                rect.anchoredPosition = new Vector2(0f, y);
                y -= rect.sizeDelta.y + CardGap;
            }
        }
        float shift = Mathf.Max(0f, -y - CardRoom);
        _panel.anchoredPosition = new Vector2(0f, shift);
        _cards.anchoredPosition = new Vector2(0f, shift - _panel.sizeDelta.y * 0.5f - 56f);
    }

    public void Show()
    {
        IsOpen = true;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        _keyHint.gameObject.SetActive(Keyboard.current != null);
        Play(OpenRoutine());
    }

    public void Hide()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (gameObject.activeInHierarchy) Play(CloseRoutine());
    }

    private void Play(IEnumerator routine)
    {
        if (_anim != null) StopCoroutine(_anim);
        _anim = StartCoroutine(routine);
    }

    private IEnumerator OpenRoutine()
    {
        _group.blocksRaycasts = true;
        for (float t = 0f; t < JellyMotion.OpenDuration; t += Time.unscaledDeltaTime)
        {
            Vector2 s = JellyMotion.Open(t / JellyMotion.OpenDuration);
            _panel.localScale = new Vector3(s.x, s.y, 1f);
            _group.alpha = Mathf.Clamp01(t / 0.12f);
            yield return null;
        }
        _panel.localScale = Vector3.one;
        _group.alpha = 1f;
        _anim = null;
    }

    private IEnumerator CloseRoutine()
    {
        _group.blocksRaycasts = false;
        for (float t = 0f; t < JellyMotion.CloseDuration; t += Time.unscaledDeltaTime)
        {
            float p = t / JellyMotion.CloseDuration;
            Vector2 s = JellyMotion.Close(p);
            _panel.localScale = new Vector3(s.x, s.y, 1f);
            _group.alpha = JellyMotion.CloseAlpha(p);
            yield return null;
        }
        _anim = null;
        gameObject.SetActive(false);
    }
}
