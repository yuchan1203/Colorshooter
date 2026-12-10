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
    private static readonly Color DimColor = new Color(0.02f, 0.03f, 0.1f, 0.6f);
    private static readonly Color HintColor = new Color(0.1f, 0.22f, 0.45f);

    public event Action ResumeRequested;
    public event Action RetryRequested;
    public event Action HomeRequested;

    private CanvasGroup _group;
    private RectTransform _panel;
    private TMP_Text _keyHint;
    private Coroutine _anim;

    public bool IsOpen { get; private set; }

    private RectTransform _cards;
    private TMP_FontAsset _font;
    private const float CardScale = 0.8f;
    private const float CardGap = 16f;
    private const float CardRoom = 150f;    // 패널을 올리지 않고 패널 아래에 들어가는 카드 높이

    public void Build(TMP_FontAsset font)
    {
        _font = font;
        UITheme theme = UIThemeStyle.Theme;
        RectTransform root = (RectTransform)transform;
        MapUi.Stretch(root);
        _group = gameObject.AddComponent<CanvasGroup>();

        // 바탕을 누르면 계속한다(메인 화면 팝업과 같은 습관).
        Image dim = MapUi.NewImage("Dim", root, null, DimColor, raycast: true);
        MapUi.Stretch(dim.rectTransform);
        dim.gameObject.AddComponent<Button>().onClick.AddListener(() => ResumeRequested?.Invoke());

        Image panel = MapUi.NewImage("Panel", root, null, Color.white, raycast: true);
        UIThemeStyle.SetSliced(panel, theme != null ? theme.PanelLarge : null, Color.white, 1f);
        _panel = panel.rectTransform;
        MapUi.Place(_panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800f, 790f));

        Image ribbon = MapUi.NewImage("TitleRibbon", _panel, null, Color.white);
        UIThemeStyle.SetSliced(ribbon, theme != null ? theme.PillPurple : null, Color.white, 1f);
        MapUi.Place(ribbon.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(660f, 170f));
        TMP_Text title = UIThemeStyle.CreateText(ribbon.rectTransform, "Title", "일시정지", font, 86f, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(600f, 140f));
        title.fontStyle = FontStyles.Bold;

        AddButton("ResumeButton", "계속하기", theme != null ? theme.ButtonGreen : null, font, -210f, false,
            () => ResumeRequested?.Invoke());
        AddButton("RetryButton", "다시 도전", theme != null ? theme.ButtonOrange : null, font, -380f, true,
            () => RetryRequested?.Invoke());
        AddButton("HomeButton", "스테이지 선택", theme != null ? theme.ButtonNavy : null, font, -550f, true,
            () => HomeRequested?.Invoke());

        _keyHint = UIThemeStyle.CreateText(_panel, "KeyHint", "Esc 계속 · R 다시 도전 · Q 스테이지 선택", font, 32f,
            HintColor, new Vector2(0.5f, 0f), new Vector2(0f, 72f), new Vector2(720f, 50f));

        gameObject.SetActive(false);
    }

    // 계속하기는 재개 소리가 따로 나므로 클릭음을 붙이지 않는다.
    private void AddButton(string name, string label, Sprite sprite, TMP_FontAsset font, float y, bool click, Action onClick)
    {
        Image image = MapUi.NewImage(name, _panel, sprite, Color.white, raycast: true);
        MapUi.Place(image.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(560f, 140f));
        Button button = image.gameObject.AddComponent<Button>();
        TMP_Text text = UIThemeStyle.CreateText(image.rectTransform, "Label", label, font, 54f, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 4f), new Vector2(520f, 120f));
        text.fontStyle = FontStyles.Bold;
        UIThemeStyle.StyleButton(button, sprite);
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
