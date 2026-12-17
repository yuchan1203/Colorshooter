using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 그림 공식 카드(GameDesign 7): 요소의 규칙을 "그림 → 그림" 한 줄로 보인다. 글자는 이름 하나와 아주 짧은 말뿐이다.
// 공식 문법: 칸을 띄어쓰기로, 장면을 ' / '로 나눈다. 장면은 칸이 하나씩 튀어나오며 차례로 바뀌고 반복한다.
//   적:<적 이름>:<색>[:다묾]   적 그림(이름·색은 GameNames, 이름의 띄어쓰기는 _). 다묾은 흡수형의 입을 다문 모습
//   탄:<색>  내 탄       적탄:<색>  적 탄       별탄  지우개 탄       버튼:R / 버튼:RG  조작 버튼(함께 누름)
//   아이템:<ItemType>   = + <- ->  기호       ok / no  맞음·틀림       펑  터짐       점선 · 빔 · 지그재그  선
//   글:<짧은 말>  (밑줄 _는 띄어쓰기)
public class IntroCardView : MonoBehaviour
{
    private const float Cell = 104f;
    private const float StepTime = 0.16f;
    private const float SceneHold = 0.9f;
    private const float PopTime = 0.22f;
    private const float MaxWidth = 960f;

    // 짙은 판에 흰 그림·글을 올린다(게임 화면 위에서도 읽히게).
    private const float PanelAlpha = 0.9f;

    private readonly List<List<RectTransform>> _scenes = new List<List<RectTransform>>();
    private TMP_FontAsset _font;
    private float _time;
    private bool _animate;

    public float Width { get; private set; }

    // scale: 칸 크기 배율. animate가 false면 첫 장면을 다 보인 채 멈춘다(일시정지 화면).
    public static IntroCardView Create(RectTransform parent, IntroCards.Entry entry, TMP_FontAsset font, float scale, bool animate)
    {
        IntroCardView view = MapUi.New<IntroCardView>("Card_" + entry.Key, parent);
        view._font = font;
        view._animate = animate;
        view.Build(entry, scale);
        return view;
    }

    private void Build(IntroCards.Entry entry, float scale)
    {
        RectTransform root = (RectTransform)transform;
        string[] scenes = (entry.Formula ?? string.Empty).Split(new[] { " / " }, System.StringSplitOptions.RemoveEmptyEntries);
        int widest = 1;
        foreach (string scene in scenes) widest = Mathf.Max(widest, Tokens(scene).Length);

        // 칸이 많으면 화면 폭(MaxWidth)에 들어오게 칸만 줄인다.
        float cell = Mathf.Min(Cell * scale, (MaxWidth - 60f * scale) / widest);
        Width = Mathf.Max(widest * cell + 60f * scale, 360f * scale);
        float height = cell + 96f * scale;
        root.sizeDelta = new Vector2(Width, height);

        // 판 아래 두께만큼 카드를 늘리고 칸은 그 위(몸 안)에 둔다.
        JellyBoxGraphic panel = HudUi.Card(root, "Panel", PanelAlpha);
        float depth = panel.Depth;
        root.sizeDelta = new Vector2(Width, height + depth);
        MapUi.Stretch(panel.rectTransform);

        TMP_Text name = JellyStyle.CreateText(root, "Name", entry.Name, _font, UiText.Body * scale, Color.white,
            new Vector2(0.5f, 1f), new Vector2(0f, -30f * scale), new Vector2(Width - 40f, 50f * scale));
        name.fontStyle = FontStyles.Bold;
        name.alignment = TextAlignmentOptions.Center;
        JellyStyle.Label(name, UIRole.Dark);

        foreach (string scene in scenes)
        {
            string[] tokens = Tokens(scene);
            List<RectTransform> cells = new List<RectTransform>();
            for (int i = 0; i < tokens.Length; i++)
            {
                RectTransform rect = MapUi.NewRect("Cell", root);
                float x = (i - (tokens.Length - 1) * 0.5f) * cell;
                MapUi.Place(rect, new Vector2(0.5f, 0f), new Vector2(x, cell * 0.5f + 18f * scale + depth), new Vector2(cell, cell));
                BuildToken(rect, tokens[i], cell, _font);
                cells.Add(rect);
            }
            _scenes.Add(cells);
        }
        SetTime(_animate ? 0f : 99f);
    }

    private static string[] Tokens(string scene) => scene.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);

    private float SceneLength(int index) => _scenes[index].Count * StepTime + PopTime + SceneHold;

    private void Update()
    {
        if (!_animate) return;
        _time += Time.deltaTime;
        SetTime(_time);
    }

    // 장면을 차례로 보이고 끝나면 처음부터 다시. 장면이 하나면 다 보인 뒤 잠깐 쉬고 다시 튀어나온다.
    public void SetTime(float time)
    {
        if (_scenes.Count == 0) return;
        float total = 0f;
        for (int i = 0; i < _scenes.Count; i++) total += SceneLength(i);
        float t = _animate ? Mathf.Repeat(time, total) : SceneLength(0) - 0.01f;

        int current = 0;
        while (current < _scenes.Count - 1 && t >= SceneLength(current))
        {
            t -= SceneLength(current);
            current++;
        }
        for (int s = 0; s < _scenes.Count; s++)
        {
            List<RectTransform> cells = _scenes[s];
            for (int i = 0; i < cells.Count; i++)
            {
                bool show = s == current;
                float p = show ? Mathf.Clamp01((t - i * StepTime) / PopTime) : 0f;
                cells[i].gameObject.SetActive(show && p > 0f);
                if (show && p > 0f)
                {
                    Vector2 pop = JellyMotion.Open(p);
                    cells[i].localScale = new Vector3(pop.x, pop.y, 1f);
                }
            }
        }
    }

    // 지도 정보 카드처럼 공식 대신 대표 그림 하나만 보일 때: 공식의 첫 그림 칸(적·아이템·탄)을 쓴다.
    public static void BuildIcon(RectTransform parent, IntroCards.Entry entry, float size, TMP_FontAsset font)
    {
        if (entry == null) return;
        foreach (string token in Tokens((entry.Formula ?? string.Empty).Replace(" / ", " ")))
        {
            if (!token.StartsWith("적:") && !token.StartsWith("아이템:") && !token.StartsWith("버튼:")) continue;
            BuildToken(parent, token, size, font);
            return;
        }
    }

    // 그림 없이 글자로만 그리는 기호 칸
    private static readonly string[] SymbolWords = { "=", "+" };

    // 공식의 모든 칸을 그릴 수 있는지 본다(모르는 적·색·아이템, 모르는 칸). 빈 목록이면 그릴 수 있다. 테스트가 쓴다.
    public static List<string> FormulaErrors(string formula)
    {
        List<string> errors = new List<string>();
        foreach (string token in Tokens((formula ?? string.Empty).Replace(" / ", " ")))
        {
            string error = TokenError(token);
            if (error != null) errors.Add($"'{token}': {error}");
        }
        return errors;
    }

    private static string TokenError(string token)
    {
        string[] parts = token.Split(':');
        string arg = parts.Length > 1 ? parts[1] : null;
        switch (parts[0])
        {
            case "적":
                if (parts.Length != 3 && !(parts.Length == 4 && parts[3] == "다묾")) return "적:<이름>:<색>[:다묾] 모양이어야 합니다.";
                if (!GameNames.Enemies.ContainsKey(arg.Replace('_', ' '))) return $"모르는 적 '{arg}'";
                return GameNames.Colors.ContainsKey(parts[2]) ? null : $"모르는 색 '{parts[2]}'";
            case "탄":
            case "적탄":
                return arg == null || GameNames.Colors.ContainsKey(arg) ? null : $"모르는 색 '{arg}'";
            case "버튼":
                return arg == null || (arg.Length > 0 && arg.Trim('R', 'G', 'B').Length == 0) ? null : "버튼은 R·G·B 글자만 씁니다.";
            case "아이템":
                return EnumNames.TryParse(arg, out ItemType type) && !type.IsRetired() ? null : $"모르는 아이템 '{arg}'(ItemType 이름)";
            case "글":
                return string.IsNullOrEmpty(arg) ? "글:<짧은 말>에 말이 없습니다." : null;
            case "별탄":
            case "ok":
            case "no":
            case "->":
            case "<-":
            case "펑":
            case "점선":
            case "빔":
            case "지그재그":
                return parts.Length == 1 ? null : "뒤에 :를 붙이지 않습니다.";
            default:
                return System.Array.IndexOf(SymbolWords, token) >= 0 ? null : "모르는 칸";
        }
    }

    // 공식이 글자로 보이는 글들(이름 밖). 글꼴에 글자가 있는지 보는 테스트가 쓴다.
    public static IEnumerable<string> FormulaTexts(string formula)
    {
        foreach (string token in Tokens((formula ?? string.Empty).Replace(" / ", " ")))
        {
            string[] parts = token.Split(':');
            if (parts[0] == "글" && parts.Length > 1) yield return parts[1].Replace('_', ' ');
            else if (parts[0] == "버튼" && parts.Length > 1) yield return parts[1];
            else if (System.Array.IndexOf(SymbolWords, token) >= 0) yield return token;
        }
    }

    private static void BuildToken(RectTransform cell, string token, float size, TMP_FontAsset font)
    {
        string[] parts = token.Split(':');
        switch (parts[0])
        {
            case "적":
                if (parts.Length >= 3) Enemy(cell, parts[1], parts[2], size, parts.Length > 3);
                break;
            case "탄":
                Bullet(cell, parts.Length > 1 ? parts[1] : "흰색", size * 0.34f, false);
                break;
            case "적탄":
                Bullet(cell, parts.Length > 1 ? parts[1] : "흰색", size * 0.36f, true);
                break;
            case "별탄":
                Image star = MapUi.NewImage("Star", cell, MapArt.Star, GameAssets.UIPalette.FormulaStar);
                MapUi.Place(star, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 0.55f);
                break;
            case "버튼":
                Buttons(cell, parts.Length > 1 ? parts[1] : "R", size, font);
                break;
            case "아이템":
                Item(cell, parts.Length > 1 ? parts[1] : string.Empty, size);
                break;
            case "ok":
                Icon(cell, IconGraphic.Shape.Check, GameAssets.UIPalette.FormulaOk, size * 0.62f);
                break;
            case "no":
                Icon(cell, IconGraphic.Shape.Cross, GameAssets.UIPalette.FormulaNo, size * 0.58f);
                break;
            case "->":
                Icon(cell, IconGraphic.Shape.ArrowRight, Color.white, size * 0.5f);
                break;
            case "<-":
                Icon(cell, IconGraphic.Shape.ArrowRight, Color.white, size * 0.5f).rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f);
                break;
            case "펑":
                Burst(cell, size);
                break;
            case "점선":
            case "빔":
            case "지그재그":
                Line(cell, parts[0], size);
                break;
            case "글":
                Word(cell, parts.Length > 1 ? parts[1].Replace('_', ' ') : string.Empty, size, font, UiText.Small);
                break;
            default:
                Word(cell, token, size, font, UiText.Title);
                break;
        }
    }

    private static void Enemy(RectTransform cell, string kindName, string colorName, float size, bool shut)
    {
        if (!GameNames.Enemies.TryGetValue(kindName.Replace('_', ' '), out EnemyKind kind)) return;
        ColorType color = GameNames.Colors.TryGetValue(colorName, out ColorType c) ? c : ColorType.White;
        EnemyArtSet.Entry entry = EnemyArtSet.Instance != null ? EnemyArtSet.Instance.Find(kind) : null;
        if (entry == null || entry.Body == null) return;
        float s = size * (kind == EnemyKind.Boss || kind == EnemyKind.Elite ? 1f : 0.86f);
        Image body = MapUi.NewImage("Body", cell, entry.Body, color.ToColor());
        body.preserveAspect = true;
        MapUi.Place(body, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * s);
        if (entry.Pattern == null) return;
        Image pattern = MapUi.NewImage("Pattern", cell, entry.Pattern, Color.white);
        pattern.preserveAspect = true;
        MapUi.Place(pattern, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * s);

        // 흡수형·먹보는 입을 따로 그린다(색에 따라 벌리거나 다문다). 몸통 1유닛 = s.
        EnemyArtSet.Part mouth = entry.FindPart(AbsorberEnemy.MouthPart(kind, color, shut));
        if (mouth == null || mouth.Sprite == null) return;
        Image mouthImage = MapUi.NewImage("Mouth", cell, mouth.Sprite, Color.white);
        MapUi.Place(mouthImage, new Vector2(0.5f, 0.5f), mouth.Offset * s, (Vector2)mouth.Sprite.bounds.size * s);
    }

    private static void Bullet(RectTransform cell, string colorName, float size, bool enemy)
    {
        ColorType color = GameNames.Colors.TryGetValue(colorName, out ColorType c) ? c : ColorType.White;
        Image outline = MapUi.NewImage("Outline", cell, MapArt.Circle, GameAssets.UIPalette.Ink);
        MapUi.Place(outline, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * (size + 8f));
        Image fill = MapUi.NewImage("Fill", cell, MapArt.Circle, color.ToColor());
        MapUi.Place(fill, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size);
        if (!enemy) return;
        // 적 탄은 가운데가 짙은 고리로 내 탄과 구분한다.
        Image core = MapUi.NewImage("Core", cell, MapArt.Circle, GameAssets.UIPalette.Ink);
        MapUi.Place(core, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 0.38f);
    }

    private static void Buttons(RectTransform cell, string letters, float size, TMP_FontAsset font)
    {
        int count = letters.Length;
        float button = size * (count == 1 ? 0.72f : 0.5f);
        for (int i = 0; i < count; i++)
        {
            ColorType color = letters[i] switch { 'G' => ColorType.Green, 'B' => ColorType.Blue, _ => ColorType.Red };
            float x = (i - (count - 1) * 0.5f) * button * 0.92f;
            // 조작 띠 버튼과 같은 게임 색 + 짙은 톤 윤곽 원. 작은 그림이라 두께 없이 그린다.
            Color fill = color.ToColor();
            Color edge = UIPalette.ToneEdge(fill);
            JellyBoxGraphic disc = MapUi.New<JellyBoxGraphic>("Button", cell);
            disc.Flat = true;
            disc.SetColors(fill, edge);
            disc.raycastTarget = false;
            MapUi.Place(disc, new Vector2(0.5f, 0.5f), new Vector2(x, 0f), Vector2.one * button);
            TMP_Text text = JellyStyle.CreateText(disc.rectTransform, "Letter", letters[i].ToString(), font, button * 0.5f, Color.white,
                new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * button);
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            JellyStyle.LabelOn(text, edge);
        }
    }

    private static void Item(RectTransform cell, string typeName, float size)
    {
        if (!EnumNames.TryParse(typeName, out ItemType type)) return;
        ItemIcon.Create(cell, "Item", Vector2.zero, size * 1.15f).Show(type);
    }

    private static IconGraphic Icon(RectTransform cell, IconGraphic.Shape shape, Color color, float size)
    {
        IconGraphic icon = MapUi.New<IconGraphic>("Icon", cell);
        icon.IconShape = shape;
        icon.color = color;
        icon.raycastTarget = false;
        MapUi.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size);
        return icon;
    }

    private static void Burst(RectTransform cell, float size)
    {
        Image back = MapUi.NewImage("Burst", cell, MapArt.Star, GameAssets.UIPalette.FormulaBurst);
        MapUi.Place(back, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 0.85f);
        Image front = MapUi.NewImage("BurstCore", cell, MapArt.Star, Color.white);
        MapUi.Place(front, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * size * 0.45f);
        front.rectTransform.localEulerAngles = new Vector3(0f, 0f, 36f);
    }

    // 세로 점선(조준·예고), 굵은 빔, 벽에 튕기는 지그재그 궤적.
    private static void Line(RectTransform cell, string kind, float size)
    {
        float h = size * 0.42f;
        Color red = GameAssets.UIPalette.FormulaNo;
        if (kind == "빔")
        {
            Image beam = MapUi.NewImage("Beam", cell, null, red);
            MapUi.Place(beam, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.24f, h * 2f));
            Image core = MapUi.NewImage("BeamCore", cell, null, GameAssets.UIPalette.FormulaBeamCore);
            MapUi.Place(core, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 0.08f, h * 2f));
            return;
        }
        if (kind == "점선")
        {
            for (int i = 0; i < 5; i++)
            {
                Image dash = MapUi.NewImage("Dash", cell, null, red);
                MapUi.Place(dash, new Vector2(0.5f, 0.5f), new Vector2(0f, h - i * h * 0.5f), new Vector2(6f, h * 0.28f));
            }
            return;
        }
        List<Vector2> points = new List<Vector2>();
        // 경로 점은 칸 아래 끝 가운데 기준이다(MapUi.NewPath).
        for (int i = 0; i <= 4; i++) points.Add(new Vector2(i % 2 == 0 ? -size * 0.3f : size * 0.3f, size * 0.5f + h - i * h * 0.5f));
        MapUi.NewPath("Zigzag", cell, points, 7f, Color.white);
    }

    private static void Word(RectTransform cell, string text, float size, TMP_FontAsset font, float fontSize)
    {
        TMP_Text label = JellyStyle.CreateText(cell, "Word", text, font, fontSize, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size * 1.6f, size));
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.textWrappingMode = TextWrappingModes.Normal;
    }
}
