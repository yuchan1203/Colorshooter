using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 지도의 노드 하나. 번호(잠겼으면 자물쇠), 위에 호 모양으로 얹은 별 3개, 도전할 스테이지의 빛 고리로 이루어진다.
// 무엇을 보일지는 StageMapView가 저장된 진행으로 정해 Apply로 넘긴다. 별은 폰트에 ★ 글자가 없어 벡터로 그린다.
public sealed class StageMapNode
{
    private static readonly Color PlayableFill = new Color(1f, 0.78f, 0.2f);
    private static readonly Color BossFill = new Color(0.95f, 0.3f, 0.35f);
    private static readonly Color ClearedFill = new Color(0.35f, 0.8f, 0.4f);
    private static readonly Color LockedFill = new Color(0.62f, 0.62f, 0.66f);
    private static readonly Color RingColor = new Color(0.25f, 0.14f, 0.05f);
    private static readonly Color StarOnFill = new Color(1f, 0.83f, 0.18f);
    private static readonly Color StarOnOutline = new Color(0.62f, 0.33f, 0.04f);
    // 못 얻은 별: 지도 바탕 위에 별 자리만 보이는 어두운 반투명 별
    private static readonly Color StarOffFill = new Color(0.06f, 0.08f, 0.2f, 0.42f);
    private static readonly Color StarOffOutline = new Color(0.02f, 0.03f, 0.1f, 0.8f);
    private static readonly Color LockColor = new Color(0.95f, 0.95f, 0.97f);
    private static readonly Color DimNumberColor = new Color(0.9f, 0.9f, 0.93f);

    // 별 3개를 노드 위 호에 얹는다. 가운데 별이 조금 높고 양옆 별은 바깥으로 기운다. 보스 노드는 별도 크게.
    private const float StarSize = 54f;
    private const float BossStarScale = 1.2f;
    private const float StarArcAngle = 40f;     // 노드 중심에서 본 가운데 별과 양옆 별 사이 각도
    private const float StarLift = 18f;         // 별이 놓이는 호의 반지름 = 노드 반지름 + 이 값
    private const float StarTilt = 15f;
    private const float GlintScale = 1f;        // 십자 반짝이 크기(별 크기 대비)

    // 잠긴 노드를 탭하면 노드가 좌우로 짧게 흔들린다.
    private const float ShakeDuration = 0.35f;
    private const float ShakeDistance = 10f;
    private const float ShakeCycles = 3f;

    private Image _fill;
    private Image _glow;
    private TMP_Text _number;
    private IconGraphic _lock;
    private StarGraphic[] _stars;
    private StarTwinkle[] _twinkles;
    private float _shakeStart = -1f;

    private StageMapNode(int index, bool isBoss, Vector2 position, float radius, RectTransform root)
    {
        Index = index;
        IsBoss = isBoss;
        Position = position;
        Radius = radius;
        Root = root;
    }

    public int Index { get; }
    public bool IsBoss { get; }
    public Vector2 Position { get; }    // Content 아래 끝 가운데 기준
    public float Radius { get; }
    public RectTransform Root { get; }
    public int EarnedStars { get; private set; }

    // 10, 20번(보스)은 노드를 크게 그린다. 잠긴 노드도 눌러서 카드(여는 조건)를 볼 수 있으므로 버튼은 늘 켜 둔다.
    public static StageMapNode Create(RectTransform content, StageMapLayout layout, int index, TMP_FontAsset font, Action<int> clicked)
    {
        bool isBoss = (index + 1) % 10 == 0;
        float size = isBoss ? layout.NodeSize * 1.3f : layout.NodeSize;
        Vector2 position = layout.NodePosition(index);

        RectTransform root = MapUi.NewRect($"Node_{index + 1:00}", content);
        MapUi.Place(root, new Vector2(0.5f, 0f), position, new Vector2(size, size));
        Image hit = root.gameObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        Button button = root.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.targetGraphic = hit;
        button.onClick.AddListener(() => clicked(index));

        StageMapNode node = new StageMapNode(index, isBoss, position, size * 0.5f, root);
        node.BuildFace(size, font);
        node.BuildStars();
        return node;
    }

    // 그림자 → 빛 고리 → 테두리 → 바탕 → 광택 → 번호·자물쇠 순으로 쌓는다.
    private void BuildFace(float size, TMP_FontAsset font)
    {
        Vector2 center = new Vector2(0.5f, 0.5f);

        MapUi.Place(MapUi.NewImage("Shadow", Root, MapArt.Circle, new Color(0f, 0f, 0f, 0.28f)), center, new Vector2(0f, -10f), Vector2.one * size * 1.08f);

        _glow = MapUi.NewImage("Glow", Root, MapArt.Circle, new Color(1f, 0.9f, 0.4f, 0.55f));
        MapUi.Place(_glow, center, Vector2.zero, Vector2.one * size * 1.4f);
        _glow.gameObject.AddComponent<MapPulse>();

        MapUi.Place(MapUi.NewImage("Ring", Root, MapArt.Circle, RingColor), center, Vector2.zero, Vector2.one * size);
        _fill = MapUi.NewImage("Fill", Root, MapArt.Circle, PlayableFill);
        MapUi.Place(_fill, center, Vector2.zero, Vector2.one * size * 0.86f);
        MapUi.Place(MapUi.NewImage("Shine", Root, MapArt.Circle, new Color(1f, 1f, 1f, 0.24f)), center,
            new Vector2(0f, size * 0.16f), new Vector2(size * 0.6f, size * 0.32f));

        _number = NewText("Number", Root, font, (Index + 1).ToString(), IsBoss ? 76f : 66f);
        MapUi.Place(_number, center, Vector2.zero, new Vector2(size, size));

        _lock = MapUi.New<IconGraphic>("Lock", Root);
        _lock.IconShape = IconGraphic.Shape.Lock;
        _lock.color = LockColor;
        _lock.raycastTarget = false;
        MapUi.Place(_lock, center, Vector2.zero, Vector2.one * size * 0.5f);
    }

    // 별 3개를 노드 위 호에 얹는다. 별 자리를 눌러도 노드를 누른 것으로 친다.
    private void BuildStars()
    {
        float starSize = StarSize * (IsBoss ? BossStarScale : 1f);
        float arcRadius = Radius + StarLift;
        Vector2 center = new Vector2(0.5f, 0.5f);

        Image starHit = MapUi.NewImage("StarHit", Root, null, new Color(0f, 0f, 0f, 0f), true);
        MapUi.Place(starHit, center, new Vector2(0f, arcRadius), new Vector2(Radius * 2f, starSize * 1.4f));

        _stars = new StarGraphic[3];
        _twinkles = new StarTwinkle[3];
        for (int s = 0; s < _stars.Length; s++)
        {
            float side = 1 - s; // 왼쪽 별 +1, 가운데 0, 오른쪽 별 -1
            float angle = (90f + side * StarArcAngle) * Mathf.Deg2Rad;
            StarGraphic star = MapUi.New<StarGraphic>("Star" + s, Root);
            star.raycastTarget = false;
            MapUi.Place(star, center, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * arcRadius, Vector2.one * starSize);
            star.rectTransform.localEulerAngles = new Vector3(0f, 0f, side * StarTilt);

            // 십자 반짝이는 별 오른쪽 위에서 스친다.
            GlintGraphic glint = MapUi.New<GlintGraphic>("Glint", star.transform);
            glint.raycastTarget = false;
            MapUi.Place(glint, center, new Vector2(starSize * 0.22f, starSize * 0.2f), Vector2.one * starSize * GlintScale);

            StarTwinkle twinkle = star.gameObject.AddComponent<StarTwinkle>();
            twinkle.Init(Index * 3 + s + 1, star, glint);
            twinkle.enabled = false;

            _stars[s] = star;
            _twinkles[s] = twinkle;
        }
    }

    // ready: 스테이지 에셋이 있다(없으면 준비 중). stars: 저장된 별 개수(깬 스테이지만 쓴다). focus: 지금 도전할 스테이지.
    public void Apply(bool ready, bool unlocked, bool cleared, int stars, bool focus)
    {
        Color fill;
        Color numberColor;
        if (!unlocked)
        {
            fill = LockedFill;
            numberColor = DimNumberColor;
        }
        else if (cleared)
        {
            fill = ClearedFill;
            numberColor = Color.white;
        }
        else
        {
            fill = IsBoss ? BossFill : PlayableFill;
            numberColor = IsBoss ? Color.white : new Color(0.35f, 0.2f, 0.05f);
        }

        _fill.color = fill;
        _number.color = numberColor;

        // 잠긴 스테이지는 번호 대신 자물쇠, 준비 중(에셋 없음)은 흐린 번호만 둔다.
        bool locked = ready && !unlocked;
        _number.gameObject.SetActive(!locked);
        _lock.gameObject.SetActive(locked);

        // 열린 스테이지는 별 3칸을 보인다. 얻은 별만 금색으로 반짝이고 나머지는 어두운 빈 별이다.
        EarnedStars = cleared ? Mathf.Clamp(stars, 0, _stars.Length) : 0;
        for (int s = 0; s < _stars.Length; s++)
        {
            bool earned = s < EarnedStars;
            StarGraphic star = _stars[s];
            star.gameObject.SetActive(unlocked);
            star.SetColors(earned ? StarOnFill : StarOffFill, earned ? StarOnOutline : StarOffOutline);
            star.Highlight = earned;
            if (!earned) _twinkles[s].enabled = false;
        }

        _glow.gameObject.SetActive(unlocked && !cleared && focus);
    }

    // 얻은 별은 노드가 화면에 보이는 동안만 반짝인다.
    public void SetTwinkling(bool visible)
    {
        for (int s = 0; s < _twinkles.Length; s++)
        {
            bool on = visible && s < EarnedStars;
            if (_twinkles[s].enabled != on) _twinkles[s].enabled = on;
        }
    }

    public void StartShake()
    {
        _shakeStart = Time.unscaledTime;
    }

    // 흔들리는 중이면 true. 다 흔들리면 제자리로 돌아온다.
    public bool UpdateShake()
    {
        if (_shakeStart < 0f) return false;

        float progress = (Time.unscaledTime - _shakeStart) / ShakeDuration;
        if (progress >= 1f)
        {
            StopShake();
            return false;
        }

        float offset = Mathf.Sin(progress * ShakeCycles * Mathf.PI * 2f) * ShakeDistance * (1f - progress);
        Root.anchoredPosition = Position + new Vector2(offset, 0f);
        return true;
    }

    public void StopShake()
    {
        _shakeStart = -1f;
        Root.anchoredPosition = Position;
    }

    private static TMP_Text NewText(string name, Transform parent, TMP_FontAsset font, string content, float size)
    {
        TextMeshProUGUI text = MapUi.New<TextMeshProUGUI>(name, parent);
        if (font != null) text.font = font;
        text.text = content;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        text.richText = true;
        return text;
    }
}
