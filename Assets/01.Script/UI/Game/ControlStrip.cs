using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 화면 아래 조작 띠: R/G/B 발사 버튼 3개. 키보드가 있으면 버튼 아래에 J/K/L 키캡을 보인다.
// 버튼은 게임 색 바탕에 같은 색 짙은 톤 윤곽의 원, 키캡은 작은 어두운 판이다(GameDesign 7.3).
// 키보드로 눌러도 버튼이 눌린 모양이 되고(두께만큼 들어가기만 하고 출렁이지 않는다: 꾹 누름·연타·여러 손가락 입력이라),
// 두 색 이상을 누르면 눌린 버튼 사이 위쪽에 섞인 색 원이 뜬다.
// 띠는 게임 영역 밖(PlayfieldCamera가 카메라를 띠 위로 맞춘다)이라 적이나 플레이어를 가리지 않는다.
public class ControlStrip : MonoBehaviour
{
    public const float Height = 330f;

    private const float ButtonSize = 250f;
    private const float ButtonSpacing = 310f;
    private const float ButtonYWithKeys = 200f;
    private const float ButtonYNoKeys = 170f;
    private const float KeyCapY = 46f;
    private const float AnimSpeed = 18f;
    private const float EdgeThickness = 6f;
    private const float MixSize = 110f;

    private static readonly ColorType[] Colors = { ColorType.Red, ColorType.Green, ColorType.Blue };
    private static readonly string[] Letters = { "R", "G", "B" };
    private static readonly string[] Keys = { "J", "K", "L" };

    private class Slot
    {
        public RectTransform Root;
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
    private JellyBoxGraphic _mix;
    private ColorType _mixShown;
    private RectTransform _mixRect;
    private float _mixAlpha;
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
        root.anchorMin = new Vector2(0f, 0f);
        root.anchorMax = new Vector2(1f, 0f);
        root.pivot = new Vector2(0.5f, 0f);
        root.anchoredPosition = Vector2.zero;
        root.sizeDelta = new Vector2(0f, Height);

        // 바탕은 안전 영역 아래(홈 표시줄 자리)까지 덮는다. 누름을 받아 띠 위의 손가락이 이동 끌기로 새지 않게 한다.
        UIRoleColors dark = GameAssets.UIPalette.Get(UIRole.Dark);
        Image back = MapUi.NewImage("Back", root, null, dark.Fill, raycast: true);
        RectTransform backRect = back.rectTransform;
        backRect.anchorMin = Vector2.zero;
        backRect.anchorMax = Vector2.one;
        backRect.offsetMin = new Vector2(-200f, -600f);
        backRect.offsetMax = new Vector2(200f, 0f);

        Image edge = MapUi.NewImage("Edge", root, null, dark.Edge);
        MapUi.PlaceBand(edge, 1f, -EdgeThickness, 0f);

        for (int i = 0; i < 3; i++) _slots[i] = BuildSlot(root, i, font);

        // 섞인 색 원: 몸이 원이 되도록 두께만큼 세로로 늘린다.
        _mix = MapUi.New<JellyBoxGraphic>("MixPreview", root);
        _mix.Radius = MixSize;
        _mix.raycastTarget = false;
        _mixRect = _mix.rectTransform;
        MapUi.Place(_mixRect, new Vector2(0.5f, 0f), new Vector2(0f, Height - 12f), new Vector2(MixSize, MixSize + _mix.Depth));
        _mix.canvasRenderer.SetAlpha(0f);

        _keysShown = !ShowKeys();
        RefreshKeyCaps();
    }

    // 버튼은 몸이 원인 판이다. 두께까지 합친 높이를 예전 원 크기(ButtonSize)에 맞춰 아래 키캡과 겹치지 않게 하고,
    // 글자는 두께를 뺀 원 가운데에 둔다.
    private Slot BuildSlot(RectTransform root, int index, TMP_FontAsset font)
    {
        float x = (index - 1) * ButtonSpacing;
        RectTransform slotRoot = MapUi.NewRect($"Button{Letters[index]}", root);
        MapUi.Place(slotRoot, new Vector2(0.5f, 0f), new Vector2(x, ButtonYWithKeys), new Vector2(ButtonSize, ButtonSize));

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

        // 키캡: 작은 어두운 판. 키를 누르면 버튼처럼 두께만큼 들어간다.
        JellyBoxGraphic keyCap = MapUi.New<JellyBoxGraphic>($"Key{Keys[index]}", root);
        keyCap.Role = UIRole.Dark;
        keyCap.raycastTarget = false;
        MapUi.Place(keyCap.rectTransform, new Vector2(0.5f, 0f), new Vector2(x, KeyCapY), new Vector2(88f, 60f + keyCap.Depth));
        TMP_Text key = JellyStyle.CreateText(keyCap.rectTransform, "Label", Keys[index], font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, keyCap.Depth * 0.5f + 2f), new Vector2(80f, 56f));
        key.fontStyle = FontStyles.Bold;
        JellyStyle.Label(key, UIRole.Dark);

        return new Slot
        {
            Root = slotRoot, Body = body, Letter = letter.rectTransform, LetterY = letter.rectTransform.anchoredPosition.y,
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
        foreach (Slot slot in _slots)
        {
            slot.KeyCap.gameObject.SetActive(show);
            Vector2 position = slot.Root.anchoredPosition;
            slot.Root.anchoredPosition = new Vector2(position.x, show ? ButtonYWithKeys : ButtonYNoKeys);
        }
    }

    private void Update()
    {
        RefreshKeyCaps();

        // 일시정지 중에도 눌린 모양은 보이도록 실제 시간으로 돈다.
        float step = 1f - Mathf.Exp(-AnimSpeed * Time.unscaledDeltaTime);
        ColorType held = FireInput.Held;
        int count = 0;
        float sumX = 0f;

        for (int i = 0; i < _slots.Length; i++)
        {
            Slot slot = _slots[i];
            bool pressed = (held & Colors[i]) != ColorType.None;
            slot.Press = Mathf.Lerp(slot.Press, pressed ? 1f : 0f, step);

            // 눌린 만큼 몸과 글자가 두께만큼 들어간다. 다 들어가거나 다 나오면 메시를 다시 만들지 않는다.
            float press = slot.Press < 0.001f ? 0f : slot.Press > 0.999f ? 1f : slot.Press;
            slot.Body.Pressed = press;
            slot.Letter.anchoredPosition = new Vector2(0f, slot.LetterY - slot.Body.PressDepth * press);
            slot.KeyCapBox.Pressed = press;
            slot.KeyLabel.anchoredPosition = new Vector2(0f, slot.KeyLabelY - slot.KeyCapBox.PressDepth * press);

            if (pressed)
            {
                count++;
                sumX += slot.Root.anchoredPosition.x;
            }
        }

        // 혼합탄을 쓸 때 두 색 이상이면 섞인 색 구슬을 눌린 버튼들의 가운데 위에 띄운다.
        bool mixed = GameRules.MixedShots && count >= 2;
        if (mixed)
        {
            if (held != _mixShown)
            {
                _mixShown = held;
                Color mix = held.ToColor();
                _mix.SetColors(mix, UIPalette.ToneEdge(mix));
            }
            _mixRect.anchoredPosition = new Vector2(sumX / count, _mixRect.anchoredPosition.y);
        }
        _mixAlpha = Mathf.Lerp(_mixAlpha, mixed ? 1f : 0f, step);
        _mix.canvasRenderer.SetAlpha(_mixAlpha);
        float mixScale = Mathf.Lerp(0.6f, 1f, _mixAlpha);
        _mixRect.localScale = new Vector3(mixScale, mixScale, 1f);
    }
}
