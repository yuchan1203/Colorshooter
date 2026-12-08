using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// 화면 아래 조작 띠: R/G/B 발사 버튼 3개. 키보드가 있으면 버튼 아래에 J/K/L 키캡을 보인다.
// 키보드로 눌러도 버튼이 눌린 모양이 되고, 두 색 이상을 누르면 눌린 버튼 사이 위쪽에 섞인 색 구슬이 뜬다.
// 띠는 게임 영역 밖(PlayfieldCamera가 카메라를 띠 위로 맞춘다)이라 적이나 플레이어를 가리지 않는다.
public class ControlStrip : MonoBehaviour
{
    public const float Height = 330f;

    private const float ButtonSize = 250f;
    private const float ButtonSpacing = 310f;
    private const float ButtonYWithKeys = 200f;
    private const float ButtonYNoKeys = 170f;
    private const float KeyCapY = 46f;
    private const float PressedScale = 0.9f;
    private const float AnimSpeed = 18f;

    private static readonly Color StripColor = new Color(0.05f, 0.08f, 0.18f, 1f);
    private static readonly Color EdgeColor = new Color(0.32f, 0.72f, 0.95f, 0.55f);
    private static readonly ColorType[] Colors = { ColorType.Red, ColorType.Green, ColorType.Blue };
    private static readonly string[] Letters = { "R", "G", "B" };
    private static readonly string[] Keys = { "J", "K", "L" };

    private class Slot
    {
        public RectTransform Root;
        public ShapeGraphic Body;
        public RingGraphic Ring;
        public RectTransform KeyCap;
        public Image KeyCapImage;
        public Color BaseColor;
        public float Press;
    }

    private readonly Slot[] _slots = new Slot[3];
    private ShapeGraphic _mix;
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
        Image back = MapUi.NewImage("Back", root, null, StripColor, raycast: true);
        RectTransform backRect = back.rectTransform;
        backRect.anchorMin = Vector2.zero;
        backRect.anchorMax = Vector2.one;
        backRect.offsetMin = new Vector2(-200f, -600f);
        backRect.offsetMax = new Vector2(200f, 0f);

        Image edge = MapUi.NewImage("Edge", root, null, EdgeColor);
        MapUi.PlaceBand(edge, 1f, -4f, 0f);

        UITheme theme = UIThemeStyle.Theme;
        for (int i = 0; i < 3; i++) _slots[i] = BuildSlot(root, i, font, theme);

        _mix = MapUi.New<ShapeGraphic>("MixPreview", root);
        _mix.raycastTarget = false;
        _mixRect = _mix.rectTransform;
        MapUi.Place(_mixRect, new Vector2(0.5f, 0f), new Vector2(0f, Height - 12f), new Vector2(120f, 120f));
        _mix.canvasRenderer.SetAlpha(0f);

        _keysShown = !ShowKeys();
        RefreshKeyCaps();
    }

    private Slot BuildSlot(RectTransform root, int index, TMP_FontAsset font, UITheme theme)
    {
        float x = (index - 1) * ButtonSpacing;
        RectTransform slotRoot = MapUi.NewRect($"Button{Letters[index]}", root);
        MapUi.Place(slotRoot, new Vector2(0.5f, 0f), new Vector2(x, ButtonYWithKeys), new Vector2(ButtonSize, ButtonSize));

        ShapeGraphic body = MapUi.New<ShapeGraphic>("Body", slotRoot);
        MapUi.Stretch(body.rectTransform);
        body.ShapeType = ShapeGraphic.Shape.Circle;
        body.raycastTarget = true;
        Color baseColor = Colors[index].ToColor();
        body.color = baseColor;
        body.gameObject.AddComponent<FireButton>().Init(Colors[index]);

        RingGraphic ring = MapUi.New<RingGraphic>("Ring", slotRoot);
        ring.raycastTarget = false;
        ring.Thickness = 8f;
        ring.color = Color.white;
        MapUi.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(204f, 204f));
        ring.canvasRenderer.SetAlpha(0f);

        TMP_Text letter = UIThemeStyle.CreateText(slotRoot, "Letter", Letters[index], font, 76f, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(160f, 120f));
        letter.fontStyle = FontStyles.Bold;
        letter.outlineWidth = 0.22f;
        letter.outlineColor = new Color32(10, 16, 40, 200);

        Image keyCap = MapUi.NewImage($"Key{Keys[index]}", root, theme != null ? theme.Chip : null, Color.white);
        keyCap.type = Image.Type.Sliced;
        keyCap.pixelsPerUnitMultiplier = 2f;
        MapUi.Place(keyCap.rectTransform, new Vector2(0.5f, 0f), new Vector2(x, KeyCapY), new Vector2(88f, 60f));
        TMP_Text key = UIThemeStyle.CreateText(keyCap.rectTransform, "Label", Keys[index], font, 34f, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), new Vector2(80f, 56f));
        key.fontStyle = FontStyles.Bold;

        return new Slot
        {
            Root = slotRoot, Body = body, Ring = ring, KeyCap = keyCap.rectTransform, KeyCapImage = keyCap,
            BaseColor = baseColor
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

            float scale = Mathf.Lerp(1f, PressedScale, slot.Press);
            slot.Body.rectTransform.localScale = new Vector3(scale, scale, 1f);
            slot.Body.color = Color.Lerp(Color.Lerp(slot.BaseColor, Color.black, 0.18f),
                Color.Lerp(slot.BaseColor, Color.white, 0.25f), slot.Press);
            slot.Ring.canvasRenderer.SetAlpha(slot.Press * 0.9f);
            slot.KeyCapImage.color = Color.Lerp(Color.white, Color.Lerp(slot.BaseColor, Color.white, 0.5f), slot.Press);

            if (pressed)
            {
                count++;
                sumX += slot.Root.anchoredPosition.x;
            }
        }

        // 두 색 이상이면 섞인 색 구슬을 눌린 버튼들의 가운데 위에 띄운다.
        bool mixed = count >= 2;
        if (mixed)
        {
            _mix.color = held.ToColor();
            _mixRect.anchoredPosition = new Vector2(sumX / count, _mixRect.anchoredPosition.y);
        }
        _mixAlpha = Mathf.Lerp(_mixAlpha, mixed ? 1f : 0f, step);
        _mix.canvasRenderer.SetAlpha(_mixAlpha);
        float mixScale = Mathf.Lerp(0.6f, 1f, _mixAlpha);
        _mixRect.localScale = new Vector3(mixScale, mixScale, 1f);
    }
}
