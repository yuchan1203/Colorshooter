using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 인트로(GameDesign 7): 번호 카드가 튀어 오르고 이름이 한 글자씩 나온 뒤, 새 요소(NEW)를 보이고,
// 카드가 왼쪽 위 HUD 스테이지 카드 자리로 날아가 HUD 카드가 된 다음 READY → GO!로 플레이를 시작한다.
// 같은 스테이지를 다시 하면 카드 없이 READY → GO!만 보인다(짧은 인트로).
// 게임 시간으로 흘러 일시정지하면 함께 멈춘다. GameHUD가 Overlay Canvas에 만들고 StageManager가 시작한다.
public class StageIntro : MonoBehaviour
{
    // 시간표(초). 새 요소가 있으면 카드가 날아가기 전에 NewHold만큼 더 보여 준다.
    private const float CardIn = 0.1f;
    private const float LettersIn = 0.3f;
    private const float LetterGap = 0.06f;
    private const float LetterPop = 0.25f;
    private const float NewIn = 0.6f;
    private const float FlyAt = 1.4f;
    private const float NewHold = 0.8f;
    private const float FlyTime = 0.25f;
    private const float ReadyAfterFly = 0.2f;
    private const float GoAfterFly = 0.6f;
    private const float ShortReadyAt = 0.1f;
    private const float ShortGoAt = 0.6f;
    private const float PopTime = 0.38f;
    private const float GoTime = 0.45f;

    // 카드는 HUD 스테이지 카드와 같은 판·글자 배치를 CardScale배로 키운 것이다.
    private const float CardWidth = 380f;
    private const float CardHeight = 140f;
    private const float CardScale = 2f;
    private const float CardY = 330f;
    private const float NewY = -60f;
    private const float WordY = 60f;
    private const float CellWidth = 270f;
    private const float IconSize = 150f;

    private static readonly Color LabelColor = new Color(0.62f, 0.85f, 1f);
    private static readonly Color GoColor = new Color(1f, 0.88f, 0.3f);

    private TMP_FontAsset _font;
    private RectTransform _root;
    private RectTransform _hudCard;
    private RectTransform _card;
    private CanvasGroup _cardGroup;
    private TMP_Text _label;
    private TMP_Text _name;
    private RectTransform _new;
    private CanvasGroup _newGroup;
    private TMP_Text _ready;
    private TMP_Text _go;

    private bool _running;
    private bool _short;
    private bool _hasNew;
    private float _time;
    private bool _jinglePlayed;
    private bool _flown;
    private bool _lettersDone;
    private Vector2 _flyFrom;
    private Vector2 _flyTo;
    private bool _flyTargetSet;

    // GO!가 나와 플레이를 시작할 때 true. GO! 연출은 그 뒤에도 잠깐 이어진다.
    public bool GoReached { get; private set; }

    private float FlyStart => FlyAt + (_hasNew ? NewHold : 0f);
    private float ReadyAt => _short ? ShortReadyAt : FlyStart + ReadyAfterFly;
    private float GoAt => _short ? ShortGoAt : FlyStart + GoAfterFly;

    public void Build(TMP_FontAsset font, RectTransform hudCard)
    {
        _font = font;
        _hudCard = hudCard;
        _root = (RectTransform)transform;
        MapUi.Stretch(_root);

        UITheme theme = UIThemeStyle.Theme;
        Image card = MapUi.NewImage("Card", _root, theme != null ? theme.Chip : null, new Color(1f, 1f, 1f, 0.92f));
        card.type = Image.Type.Sliced;
        card.pixelsPerUnitMultiplier = 2f;
        _card = card.rectTransform;
        MapUi.Place(_card, new Vector2(0.5f, 0.5f), new Vector2(0f, CardY), new Vector2(CardWidth, CardHeight));
        _cardGroup = card.gameObject.AddComponent<CanvasGroup>();
        _label = NewText(_card, "StageLabel", 30f, LabelColor, TextAlignmentOptions.Left);
        Inset(_label, 30f, 18f, 24f, 40f);
        _name = NewText(_card, "StageName", 52f, Color.white, TextAlignmentOptions.Left);
        Inset(_name, 30f, 58f, 24f, 66f);
        _name.enableAutoSizing = true;
        _name.fontSizeMin = 32f;
        _name.fontSizeMax = 52f;

        _new = MapUi.NewRect("New", _root);
        MapUi.Place(_new, new Vector2(0.5f, 0.5f), new Vector2(0f, NewY), new Vector2(CellWidth * 2f + 80f, 340f));
        _newGroup = _new.gameObject.AddComponent<CanvasGroup>();

        _ready = NewWord("Ready", "READY", 150f, Color.white);
        _go = NewWord("Go", "GO!", 190f, GoColor);

        Hide();
    }

    private TMP_Text NewText(Transform parent, string name, float size, Color color, TextAlignmentOptions alignment)
    {
        TMP_Text text = UIThemeStyle.CreateText(parent, name, string.Empty, _font, size, color, Vector2.zero, Vector2.zero, Vector2.zero);
        text.alignment = alignment;
        text.fontStyle = FontStyles.Bold;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        return text;
    }

    private static void Inset(TMP_Text text, float left, float top, float right, float height)
    {
        RectTransform rect = text.rectTransform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(left, -top - height);
        rect.offsetMax = new Vector2(-right, -top);
    }

    private TMP_Text NewWord(string name, string content, float size, Color color)
    {
        TMP_Text text = NewText(_root, name, size, color, TextAlignmentOptions.Center);
        text.text = content;
        text.characterSpacing = 4f;
        text.outlineWidth = 0.22f;
        text.outlineColor = new Color32(0x15, 0x1c, 0x30, 0xff);
        MapUi.Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, WordY), new Vector2(900f, 220f));
        return text;
    }

    // 새 요소 줄: NEW 알약과 요소마다 그림·이름 칸.
    private void BuildNew(IReadOnlyList<StageNewElements.Element> elements)
    {
        for (int i = _new.childCount - 1; i >= 0; i--) Destroy(_new.GetChild(i).gameObject);
        if (elements == null || elements.Count == 0) return;

        UITheme theme = UIThemeStyle.Theme;
        float width = CellWidth * elements.Count + 40f;
        Image panel = MapUi.NewImage("Panel", _new, theme != null ? theme.Chip : null, new Color(1f, 1f, 1f, 0.85f));
        panel.type = Image.Type.Sliced;
        panel.pixelsPerUnitMultiplier = 2f;
        MapUi.Place(panel, new Vector2(0.5f, 0.5f), new Vector2(0f, -25f), new Vector2(width, 300f));

        Image pill = MapUi.NewImage("Pill", _new, theme != null ? theme.PillPurple : null, Color.white);
        pill.type = Image.Type.Sliced;
        MapUi.Place(pill, new Vector2(0.5f, 0.5f), new Vector2(0f, 125f), new Vector2(180f, 74f));
        TMP_Text pillText = NewText(pill.rectTransform, "Text", 40f, Color.white, TextAlignmentOptions.Center);
        MapUi.Stretch(pillText.rectTransform);
        pillText.text = "NEW";

        for (int i = 0; i < elements.Count; i++)
        {
            float x = (i - (elements.Count - 1) * 0.5f) * CellWidth;
            RectTransform cell = MapUi.NewRect("Cell" + i, _new);
            MapUi.Place(cell, new Vector2(0.5f, 0.5f), new Vector2(x, -15f), new Vector2(CellWidth, 260f));
            BuildIcon(cell, elements[i]);
            TMP_Text name = NewText(cell, "Name", 40f, Color.white, TextAlignmentOptions.Center);
            MapUi.Place(name.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -95f), new Vector2(CellWidth - 20f, 56f));
            name.enableAutoSizing = true;
            name.fontSizeMin = 24f;
            name.fontSizeMax = 40f;
            name.text = elements[i].Name;
        }
    }

    // 적은 그림 세트의 몸통(색을 곱한다)과 무늬, 아이템은 떨어지는 보급품처럼 색 원과 글자, 장치는 짙은 원과 글자.
    private void BuildIcon(RectTransform cell, StageNewElements.Element element)
    {
        Vector2 position = new Vector2(0f, 30f);
        Vector2 size = new Vector2(IconSize, IconSize);
        if (element.Category == StageNewElements.Category.Enemy)
        {
            EnemyArtSet.Entry entry = EnemyArtSet.Instance != null ? EnemyArtSet.Instance.Find(element.Enemy) : null;
            if (entry != null && entry.Body != null)
            {
                Image body = MapUi.NewImage("Body", cell, entry.Body, element.EnemyColor.ToColor());
                body.preserveAspect = true;
                MapUi.Place(body, new Vector2(0.5f, 0.5f), position, size);
                if (entry.Pattern != null)
                {
                    Image pattern = MapUi.NewImage("Pattern", cell, entry.Pattern, Color.white);
                    pattern.preserveAspect = true;
                    MapUi.Place(pattern, new Vector2(0.5f, 0.5f), position, size);
                }
                return;
            }
        }

        bool item = element.Category == StageNewElements.Category.Item;
        Color color = item ? element.Item.ToColor() : new Color(0.16f, 0.2f, 0.34f);
        Image disc = MapUi.NewImage("Disc", cell, ProcSprites.Disc, color);
        MapUi.Place(disc, new Vector2(0.5f, 0.5f), position, size * 0.9f);
        TMP_Text label = NewText(disc.rectTransform, "Label", item ? 34f : 30f, item ? new Color(0.08f, 0.1f, 0.18f) : Color.white, TextAlignmentOptions.Center);
        MapUi.Stretch(label.rectTransform);
        label.text = item ? element.Item.ToLabel() : MechanicMark(element.Mechanic);
    }

    private static string MechanicMark(StageNewElements.Mechanic mechanic)
    {
        return mechanic switch
        {
            StageNewElements.Mechanic.Toggle => "XOR",
            StageNewElements.Mechanic.Gate => "게이트",
            StageNewElements.Mechanic.Cancel => "상쇄",
            StageNewElements.Mechanic.RuleFlip => "반전",
            StageNewElements.Mechanic.Laser => "레이저",
            _ => "!"
        };
    }

    public void Begin(int number, string stageName, IReadOnlyList<StageNewElements.Element> elements, bool shortIntro)
    {
        _short = shortIntro;
        _hasNew = !shortIntro && elements != null && elements.Count > 0;
        _label.text = $"STAGE {number}";
        _name.text = stageName;
        BuildNew(_hasNew ? elements : null);

        _time = 0f;
        _running = true;
        _jinglePlayed = false;
        _flown = shortIntro;
        _lettersDone = shortIntro;
        _flyTargetSet = false;
        GoReached = false;
        gameObject.SetActive(true);
        if (_hudCard != null) _hudCard.gameObject.SetActive(shortIntro);
        Apply();
    }

    // 즉시 클리어처럼 인트로를 끊을 때: 모두 숨기고 HUD 카드를 보인다.
    public void Skip()
    {
        GoReached = true;
        Hide();
    }

    private void Hide()
    {
        _running = false;
        if (_hudCard != null) _hudCard.gameObject.SetActive(true);
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!_running) return;

        _time += Time.deltaTime;
        Apply();
    }

    private void Apply()
    {
        if (!_jinglePlayed && _time >= (_short ? 0f : CardIn))
        {
            _jinglePlayed = true;
            UiAudio.Play(SfxId.UiStageIntro);
        }

        if (!_flown) ApplyCard();
        else _card.gameObject.SetActive(false);
        ApplyNew();
        ApplyWords();

        if (_time >= GoAt) GoReached = true;
        if (_time >= GoAt + GoTime) Hide();
    }

    private void ApplyCard()
    {
        _card.gameObject.SetActive(_time >= CardIn);
        if (_time < CardIn) return;

        float fly = FlyStart;
        if (_time < fly)
        {
            float p = Mathf.Clamp01((_time - CardIn) / PopTime);
            Vector2 pop = p < 1f ? PopupBase.OpenScale(p) : Vector2.one;
            _card.localScale = new Vector3(pop.x * CardScale, pop.y * CardScale, 1f);
            _card.anchoredPosition = new Vector2(0f, CardY);
            _cardGroup.alpha = Mathf.Clamp01((_time - CardIn) / 0.12f);
            _flyFrom = _card.anchoredPosition;
            ApplyLetters();
            return;
        }

        if (!_lettersDone) FinishLetters();
        if (_time < fly + FlyTime)
        {
            if (!_flyTargetSet)
            {
                _flyTo = HudCardPosition();
                _flyTargetSet = true;
            }
            float q = Mathf.Clamp01((_time - fly) / FlyTime);
            q = q * q * (3f - 2f * q);
            _card.anchoredPosition = Vector2.Lerp(_flyFrom, _flyTo, q);
            _card.localScale = Vector3.one * Mathf.Lerp(CardScale, 1f, q);
            return;
        }

        _flown = true;
        _card.gameObject.SetActive(false);
        if (_hudCard != null) _hudCard.gameObject.SetActive(true);
    }

    // HUD 스테이지 카드 가운데를 이 화면(Overlay) 좌표로 바꾼다. 두 Canvas는 같은 루트 Canvas 아래라 배율이 같다.
    private Vector2 HudCardPosition()
    {
        if (_hudCard == null) return new Vector2(0f, CardY);
        Vector3 world = _hudCard.TransformPoint(_hudCard.rect.center);
        Vector3 local = _root.InverseTransformPoint(world);
        RectTransform parent = (RectTransform)_card.parent;
        return (Vector2)local - (parent.rect.center);
    }

    // 이름 글자가 하나씩 작게 시작해 튀며 나온다.
    private void ApplyLetters()
    {
        _name.ForceMeshUpdate();
        TMP_TextInfo info = _name.textInfo;
        int last = 0;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo ch = info.characterInfo[i];
            if (!ch.isVisible) continue;
            last = i;

            float p = Mathf.Clamp01((_time - (LettersIn + i * LetterGap)) / LetterPop);
            float scale = BackOut(p);
            byte alpha = (byte)(255f * Mathf.Clamp01(p * 3f));
            int vi = ch.vertexIndex;
            Vector3[] vertices = info.meshInfo[ch.materialReferenceIndex].vertices;
            Color32[] colors = info.meshInfo[ch.materialReferenceIndex].colors32;
            Vector3 middle = (vertices[vi] + vertices[vi + 2]) * 0.5f;
            for (int k = 0; k < 4; k++)
            {
                vertices[vi + k] = middle + (vertices[vi + k] - middle) * scale;
                colors[vi + k].a = alpha;
            }
        }
        _name.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
        if (_time > LettersIn + last * LetterGap + LetterPop) FinishLetters();
    }

    private void FinishLetters()
    {
        _lettersDone = true;
        _name.ForceMeshUpdate();
    }

    private static float BackOut(float p)
    {
        const float c = 1.70158f;
        float q = p - 1f;
        return 1f + (c + 1f) * q * q * q + c * q * q;
    }

    private void ApplyNew()
    {
        bool show = _hasNew && _time >= NewIn && _time < FlyStart + 0.2f;
        _new.gameObject.SetActive(show);
        if (!show) return;

        float p = Mathf.Clamp01((_time - NewIn) / PopTime);
        Vector2 pop = p < 1f ? PopupBase.OpenScale(p) : Vector2.one;
        _new.localScale = new Vector3(pop.x, pop.y, 1f);
        float fadeIn = Mathf.Clamp01((_time - NewIn) / 0.12f);
        float fadeOut = 1f - Mathf.Clamp01((_time - FlyStart) / 0.2f);
        _newGroup.alpha = fadeIn * fadeOut;
    }

    // READY는 튀어 올라 GO! 전까지 있고, GO!는 튀어 오른 뒤 커지며 터져 사라진다.
    private void ApplyWords()
    {
        bool ready = _time >= ReadyAt && _time < GoAt;
        _ready.gameObject.SetActive(ready);
        if (ready)
        {
            float p = Mathf.Clamp01((_time - ReadyAt) / PopTime);
            Vector2 pop = p < 1f ? PopupBase.OpenScale(p) : Vector2.one;
            _ready.rectTransform.localScale = new Vector3(pop.x, pop.y, 1f);
            _ready.alpha = Mathf.Clamp01((_time - ReadyAt) / 0.1f);
        }

        bool go = _time >= GoAt && _time < GoAt + GoTime;
        _go.gameObject.SetActive(go);
        if (!go) return;

        float t = _time - GoAt;
        float scale;
        float alpha = 1f;
        if (t < 0.15f) scale = Mathf.Lerp(0.5f, 1.25f, BackOut(t / 0.15f));
        else
        {
            float q = (t - 0.15f) / (GoTime - 0.15f);
            scale = Mathf.Lerp(1.25f, 1.9f, q);
            alpha = 1f - q * q;
        }
        _go.rectTransform.localScale = Vector3.one * scale;
        _go.alpha = alpha;
    }
}
