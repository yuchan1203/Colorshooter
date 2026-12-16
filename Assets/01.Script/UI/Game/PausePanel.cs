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
    private const float PanelWidth = 860f;   // 버튼 왼쪽 키캡 자리까지 들어가게 버튼 폭(560)보다 넉넉하다
    private const float PanelHeight = 680f;  // 마지막 버튼 아래에 여백만 남긴다
    // 제목 리본이 패널 위로 75 튀어나와 있으므로, 리본까지 합친 덩어리가 화면 가운데에 오도록 패널을 이만큼 내린다.
    private const float PanelBaseY = -37f;
    private const float KeyCapWidth = 88f;
    private const float KeyCapHeight = 64f;  // 두께를 뺀 몸 높이
    private const float KeyCapGap = 20f;     // 키캡과 버튼 사이

    public event Action ResumeRequested;
    public event Action RetryRequested;
    public event Action HomeRequested;

    private CanvasGroup _group;
    private RectTransform _panel;
    private readonly List<GameObject> _keyCaps = new List<GameObject>();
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
        MapUi.Place(_panel, new Vector2(0.5f, 0.5f), new Vector2(0f, PanelBaseY), new Vector2(PanelWidth, PanelHeight));

        JellyBoxGraphic ribbon = MapUi.New<JellyBoxGraphic>("TitleRibbon", _panel);
        ribbon.Role = UIRole.Menu;
        ribbon.Large = true;
        ribbon.raycastTarget = false;
        MapUi.Place(ribbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(660f, RibbonHeight));
        TMP_Text title = JellyStyle.CreateText(ribbon.rectTransform, "Title", "일시정지", font, UiText.Display, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, ribbon.Depth * 0.5f), new Vector2(600f, RibbonHeight - ribbon.Depth));
        title.fontStyle = FontStyles.Bold;
        JellyStyle.Label(title, UIRole.Menu);

        // 단축키는 버튼 왼쪽에 키캡 그림으로 보인다(인게임 발사 버튼 옆 J/K/L과 같은 어두운 판 + 흰 글자).
        AddButton("ResumeButton", "계속하기", UIRole.Primary, font, -210f, false, "ESC", () => ResumeRequested?.Invoke());
        AddButton("RetryButton", "다시 도전", UIRole.Menu, font, -380f, true, "R", () => RetryRequested?.Invoke());
        AddButton("HomeButton", "스테이지 선택", UIRole.Back, font, -550f, true, "Q", () => HomeRequested?.Invoke());

        gameObject.SetActive(false);
    }

    // 버튼과 같은 높이(위 끝 기준 y)의 왼쪽에 키캡을 둔다. 키캡도 버튼처럼 두께만큼 위에 떠 있어 몸 높이가 맞는다.
    private void AddKeyCap(string key, TMP_FontAsset font, float y)
    {
        JellyBoxGraphic cap = MapUi.New<JellyBoxGraphic>($"Key{key}", _panel);
        cap.Role = UIRole.Dark;
        cap.raycastTarget = false;
        float x = -ButtonWidth * 0.5f - KeyCapGap - KeyCapWidth * 0.5f;
        MapUi.Place(cap.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(KeyCapWidth, KeyCapHeight + cap.Depth));
        TMP_Text label = JellyStyle.CreateText(cap.rectTransform, "Label", key, font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, cap.Depth * 0.5f + 2f), new Vector2(KeyCapWidth - 8f, 56f));
        label.fontStyle = FontStyles.Bold;
        JellyStyle.Label(label, UIRole.Dark);
        _keyCaps.Add(cap.gameObject);
    }

    // 계속하기는 재개 소리가 따로 나므로 클릭음을 붙이지 않는다.
    private void AddButton(string name, string label, UIRole role, TMP_FontAsset font, float y, bool click, string key, Action onClick)
    {
        AddKeyCap(key, font, y);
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
        _panel.anchoredPosition = new Vector2(0f, PanelBaseY + shift);
        _cards.anchoredPosition = new Vector2(0f, PanelBaseY + shift - _panel.sizeDelta.y * 0.5f - 56f);
    }

    public void Show()
    {
        IsOpen = true;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        bool keyboard = Keyboard.current != null;
        foreach (GameObject cap in _keyCaps) cap.SetActive(keyboard);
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
