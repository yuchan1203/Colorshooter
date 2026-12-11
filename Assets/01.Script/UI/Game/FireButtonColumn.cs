using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

// 발사 버튼(GameDesign 4장): R/G/B 원형 버튼 3개를 화면 오른쪽 아래에 위부터 R·G·B 세로로 게임 영역 위에 띄운다.
// 평소엔 반투명하고 누르는 동안 진해진다. 키보드가 있으면 버튼 왼쪽에 J/K/L 키캡을 보인다.
// 버튼은 게임 색 바탕에 같은 색 짙은 톤 윤곽의 원, 키캡은 작은 어두운 판이다(GameDesign 7.3).
// 키보드로 눌러도 버튼이 눌린 모양이 된다(두께만큼 들어가기만 하고 출렁이지 않는다: 꾹 누름·연타·여러 손가락 입력이라).
// 누름 처리는 버튼마다 붙은 FireButton이 한다. 안전 영역(GameHUD의 SafeArea) 안에 두어 홈 표시줄 위에 온다.
public class FireButtonColumn : MonoBehaviour
{
    public const float ButtonSize = 210f;
    private const float Spacing = 236f;
    private const float RightMargin = 36f;
    private const float BottomMargin = 48f;
    private const float KeyCapGap = 16f;
    private const float IdleAlpha = 0.45f;
    private const float PressedAlpha = 0.85f;
    private const float AnimSpeed = 18f;

    // 안전 영역 아래에서 버튼 줄 위 끝까지의 높이(캔버스 단위). 안내 문구를 이 위에 둔다.
    public const float Top = BottomMargin + 2f * Spacing + ButtonSize;
    // 안전 영역 오른쪽에서 버튼 줄 왼쪽 끝까지의 폭(키캡 제외)
    public const float Width = RightMargin + ButtonSize;

    private static readonly ColorType[] Colors = { ColorType.Red, ColorType.Green, ColorType.Blue };
    private static readonly string[] Letters = { "R", "G", "B" };
    private static readonly string[] Keys = { "J", "K", "L" };

    private class Slot
    {
        public RectTransform Root;
        public CanvasGroup Group;
        public JellyBoxGraphic Body;
        public RectTransform Letter;
        public float LetterY;
        public RectTransform KeyCap;
        public JellyBoxGraphic KeyCapBox;
        public RectTransform KeyLabel;
        public float KeyLabelY;
        public float Press;
    }

    private readonly Slot[] _slots = new Slot[3];
    private bool _keysShown;

    // 색 버튼의 자리(조작 안내가 그 위에 고리를 띄운다). 원색이 아니면 null.
    public RectTransform ButtonRect(ColorType color)
    {
        for (int i = 0; i < 3; i++)
        {
            if (Colors[i] == color && _slots[i] != null) return _slots[i].Root;
        }
        return null;
    }

    public void Build(TMP_FontAsset font)
    {
        RectTransform root = (RectTransform)transform;
        MapUi.Stretch(root);

        for (int i = 0; i < 3; i++) _slots[i] = BuildSlot(root, i, font);

        _keysShown = !ShowKeys();
        RefreshKeyCaps();
    }

    // 버튼은 몸이 원인 판이다. 두께까지 합친 높이를 ButtonSize에 맞추고, 글자는 두께를 뺀 원 가운데에 둔다.
    private Slot BuildSlot(RectTransform root, int index, TMP_FontAsset font)
    {
        float y = BottomMargin + ButtonSize * 0.5f + (2 - index) * Spacing;
        RectTransform slotRoot = MapUi.NewRect($"Button{Letters[index]}", root);
        MapUi.Place(slotRoot, new Vector2(1f, 0f), new Vector2(-RightMargin - ButtonSize * 0.5f, y), new Vector2(ButtonSize, ButtonSize));
        CanvasGroup group = slotRoot.gameObject.AddComponent<CanvasGroup>();
        group.alpha = IdleAlpha;

        JellyBoxGraphic body = MapUi.New<JellyBoxGraphic>("Body", slotRoot);
        body.Large = true;
        body.Radius = ButtonSize;
        float depth = body.Depth;
        MapUi.Stretch(body.rectTransform);
        body.rectTransform.offsetMin = new Vector2(depth * 0.5f, 0f);
        body.rectTransform.offsetMax = new Vector2(-depth * 0.5f, 0f);
        Color baseColor = Colors[index].ToColor();
        Color edgeColor = UIPalette.ToneEdge(baseColor);
        body.SetColors(baseColor, edgeColor);
        body.raycastTarget = true;
        body.gameObject.AddComponent<FireButton>().Init(Colors[index]);

        TMP_Text letter = JellyStyle.CreateText(slotRoot, "Letter", Letters[index], font, UiText.Title, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, depth * 0.5f + 2f), new Vector2(160f, 120f));
        letter.fontStyle = FontStyles.Bold;
        JellyStyle.LabelOn(letter, edgeColor);

        // 키캡: 버튼 왼쪽의 작은 어두운 판. 키를 누르면 버튼처럼 두께만큼 들어간다.
        JellyBoxGraphic keyCap = MapUi.New<JellyBoxGraphic>($"Key{Keys[index]}", slotRoot);
        keyCap.Role = UIRole.Dark;
        keyCap.raycastTarget = false;
        MapUi.Place(keyCap.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-ButtonSize * 0.5f - KeyCapGap - 44f, 0f),
            new Vector2(88f, 60f + keyCap.Depth));
        TMP_Text key = JellyStyle.CreateText(keyCap.rectTransform, "Label", Keys[index], font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, keyCap.Depth * 0.5f + 2f), new Vector2(80f, 56f));
        key.fontStyle = FontStyles.Bold;
        JellyStyle.Label(key, UIRole.Dark);

        return new Slot
        {
            Root = slotRoot, Group = group, Body = body, Letter = letter.rectTransform, LetterY = letter.rectTransform.anchoredPosition.y,
            KeyCap = keyCap.rectTransform, KeyCapBox = keyCap, KeyLabel = key.rectTransform,
            KeyLabelY = key.rectTransform.anchoredPosition.y
        };
    }

    // 키보드가 꽂혀 있을 때만 키캡을 보인다(모바일에 블루투스 키보드를 연결해도 보인다).
    private static bool ShowKeys() => Keyboard.current != null;

    private void RefreshKeyCaps()
    {
        bool show = ShowKeys();
        if (show == _keysShown) return;

        _keysShown = show;
        foreach (Slot slot in _slots) slot.KeyCap.gameObject.SetActive(show);
    }

    private void Update()
    {
        RefreshKeyCaps();

        // 일시정지 중에도 눌린 모양은 보이도록 실제 시간으로 돈다.
        float step = 1f - Mathf.Exp(-AnimSpeed * Time.unscaledDeltaTime);
        ColorType held = FireInput.Held;

        for (int i = 0; i < _slots.Length; i++)
        {
            Slot slot = _slots[i];
            bool pressed = (held & Colors[i]) != ColorType.None;
            slot.Press = Mathf.Lerp(slot.Press, pressed ? 1f : 0f, step);

            // 눌린 만큼 몸과 글자가 두께만큼 들어가고 진해진다. 다 들어가거나 다 나오면 메시를 다시 만들지 않는다.
            float press = slot.Press < 0.001f ? 0f : slot.Press > 0.999f ? 1f : slot.Press;
            slot.Body.Pressed = press;
            slot.Letter.anchoredPosition = new Vector2(0f, slot.LetterY - slot.Body.PressDepth * press);
            slot.KeyCapBox.Pressed = press;
            slot.KeyLabel.anchoredPosition = new Vector2(0f, slot.KeyLabelY - slot.KeyCapBox.PressDepth * press);
            slot.Group.alpha = Mathf.Lerp(IdleAlpha, PressedAlpha, press);
        }
    }
}
