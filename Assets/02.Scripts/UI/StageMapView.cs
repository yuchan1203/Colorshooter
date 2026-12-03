using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 스테이지 선택 지도. 코드로 생성하며, 에디터에서도 보이지만 씬에는 저장되지 않는다(DontSaveInEditor).
// 모양을 바꾸려면 SerializeField 값을 조정하고 컴포넌트 메뉴의 "Rebuild Map"을 누른다.
// 노드에는 번호(잠겼으면 자물쇠)와 별 3개만 두고, 노드를 탭하면 이름·최고 점수·시작 버튼이 있는 정보 카드(StageInfoCard)를 연다.
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class StageMapView : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private CampaignConfig _campaign;
    [SerializeField] private TMP_FontAsset _font;

    [Header("Layout")]
    [SerializeField] private float _nodeSpacing = 260f;
    [SerializeField] private float _curveAmplitude = 300f;
    [SerializeField] private float _bottomMargin = 300f;
    [SerializeField] private float _topMargin = 420f;
    [SerializeField] private float _nodeSize = 150f;
    [SerializeField] private float _pathWidth = 100f;

    private const string RootName = "MapRoot";
    private const float MapWidth = 1200f;

    // 지도 위·아래 끝 너머에 이어 붙이는 배경 길이. 끝에서 끌면 탄성 스크롤은 뷰포트 높이보다 덜 밀리지만,
    // 마우스 휠은 한 칸에 360(틱당 6 × 감도 60)씩 밀어 빠르게 돌리면 더 멀리 가므로 넉넉히 잡는다.
    private const float EdgeLength = 4000f;
    // 지도 아래 끝에서 물가까지 이어지는 모래사장 깊이. 맨 아래 언덕(끝 너머로 최대 220)이 물에 걸리지 않는다.
    private const float ShoreDepth = 300f;
    private const float WaveHalfWidth = 800f;

    // 길이 허공에서 끊기지 않게, 아래는 모래사장의 나무 부두에서 시작하고 위는 지도 위 하늘의 구름 속으로 들어간다.
    private const float PierTop = -200f;    // 부두는 모래사장에서 시작해 물가(-ShoreDepth) 너머 바다로 나간다
    private const float PierBottom = -470f;
    private const float PierWidth = 112f;
    private const float PathStartY = PierTop - 15f; // 길의 아래 끝은 부두 밑에 숨긴다
    private const float PathTopOverhang = 260f;     // 지도 위 끝 너머로 이어지는 길이

    private static readonly Color PierDeck = new Color(0.76f, 0.54f, 0.31f);
    private static readonly Color PierEdge = new Color(0.42f, 0.25f, 0.11f);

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

    // 노드 위에 호 모양으로 얹는 별 3개. 가운데 별이 조금 높고 양옆 별은 바깥으로 기운다. 보스 노드는 별도 크게.
    private const float StarSize = 54f;
    private const float BossStarScale = 1.2f;
    private const float StarArcAngle = 40f;     // 노드 중심에서 본 가운데 별과 양옆 별 사이 각도
    private const float StarLift = 18f;         // 별이 놓이는 호의 반지름 = 노드 반지름 + 이 값
    private const float StarTilt = 15f;
    private const float GlintScale = 1f;        // 십자 반짝이 크기(별 크기 대비)

    // 화면 밖 노드의 별은 움직이지 않는다. 가장자리에서 멈춘 별이 보이지 않게 조금 넉넉히 본다.
    private const float TwinkleMargin = 200f;

    // 잠긴 노드를 탭하면 노드가 좌우로 짧게 흔들린다.
    private const float ShakeDuration = 0.35f;
    private const float ShakeDistance = 10f;
    private const float ShakeCycles = 3f;

    // 카드를 열고 닫는 탭은 클릭음을 아주 작게 낸다. 잠긴 노드는 거부음만 낸다.
    private const float CardTapVolume = 0.5f;

    private class NodeView
    {
        public int Index;
        public float Y;
        public bool IsBoss;
        public Vector2 Position;    // Content 아래 끝 가운데 기준
        public float Radius;
        public RectTransform Root;
        public Button Button;
        public Image Fill;
        public Image Glow;
        public TMP_Text Number;
        public IconGraphic Lock;
        public StarGraphic[] Stars;
        public StarTwinkle[] Twinkles;
        public int EarnedStars;
    }

    private readonly List<NodeView> _nodes = new List<NodeView>();
    private readonly List<Vector2> _pathPoints = new List<Vector2>();
    private ScrollRect _scroll;
    private RectTransform _viewport;
    private RectTransform _content;
    private PathGraphic _pathDone;
    private StageInfoCard _card;
    private float _contentHeight;
    private bool _pendingFocus;
    private UITheme _theme;
    private int _shakeIndex = -1;
    private float _shakeStart;

    private int StageCount => CampaignProgress.TotalStages;

    private void OnEnable()
    {
        Build();
    }

    private void OnDisable()
    {
        ClearMap();
    }

    [ContextMenu("Rebuild Map")]
    private void Rebuild()
    {
        Build();
    }

    public void Refresh()
    {
        if (_nodes.Count == 0) return;

        int focus = GetFocusIndex();
        foreach (NodeView node in _nodes) ApplyState(node, focus);
        UpdateDonePath();
        if (_card != null && _card.IsOpen) OpenCard(_card.StageIndex, false);
    }

    private void Update()
    {
        if (!Application.isPlaying || _nodes.Count == 0) return;

        if (_pendingFocus)
        {
            _pendingFocus = false;
            Canvas.ForceUpdateCanvases();
            int focus = GetFocusIndex();
            FocusOn(focus);
            // 들어오면 도전할 스테이지의 카드를 열어 둔다. 이어서 할 스테이지는 시작 버튼 한 번으로 들어간다.
            OpenCard(focus, true);
        }

        UpdateShake();
        UpdateTwinkles();
    }

    private void Build()
    {
        ClearMap();
        if (!isActiveAndEnabled) return;

        _theme = Resources.Load<UITheme>("UITheme");
        _contentHeight = _bottomMargin + (StageCount - 1) * _nodeSpacing + _topMargin;

        GameObject rootObject = NewObject(RootName, transform);
        Stretch((RectTransform)rootObject.transform);
        Image hit = rootObject.AddComponent<Image>();
        hit.color = new Color(0f, 0f, 0f, 0f);
        _scroll = rootObject.AddComponent<ScrollRect>();

        GameObject viewportObject = NewObject("Viewport", rootObject.transform);
        _viewport = (RectTransform)viewportObject.transform;
        Stretch(_viewport);
        viewportObject.AddComponent<RectMask2D>();

        GameObject contentObject = NewObject("Content", viewportObject.transform);
        _content = (RectTransform)contentObject.transform;
        _content.anchorMin = new Vector2(0f, 1f);
        _content.anchorMax = new Vector2(1f, 1f);
        _content.pivot = new Vector2(0.5f, 1f);
        _content.anchoredPosition = Vector2.zero;
        _content.sizeDelta = new Vector2(0f, _contentHeight);

        _scroll.viewport = _viewport;
        _scroll.content = _content;
        _scroll.horizontal = false;
        _scroll.vertical = true;
        _scroll.movementType = ScrollRect.MovementType.Elastic;
        _scroll.elasticity = 0.08f;
        _scroll.decelerationRate = 0.135f;
        _scroll.scrollSensitivity = 60f;

        BuildBackground();
        BuildDecor();
        BuildEdgeDecor();
        BuildPath();
        BuildPier();
        BuildPathEndCloud();
        BuildNodes();

        // 노드보다 나중에 만들어 노드 위에 그린다.
        _card = StageInfoCard.Create(_content, _font, _theme);
        _card.StartRequested += StartStage;

        Refresh();
        _pendingFocus = true;
    }

    private void ClearMap()
    {
        _nodes.Clear();
        _pathPoints.Clear();
        _pathDone = null;
        _card = null;
        _shakeIndex = -1;

        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);
            if (child.name != RootName) continue;

            // CanvasRenderer가 살아 있을 때 RectMask2D/그래픽이 해제되도록 먼저 비활성화한다.
            // (바로 파괴하면 MissingComponentException이 난다)
            child.gameObject.SetActive(false);
            if (Application.isPlaying) Destroy(child.gameObject);
            else DestroyImmediate(child.gameObject);
        }
    }

    private float PathX(float y)
    {
        float period = _nodeSpacing * 4f;
        return _curveAmplitude * Mathf.Sin((y - _bottomMargin) * Mathf.PI * 2f / period);
    }

    private float NodeY(int index) => _bottomMargin + index * _nodeSpacing;

    // 1번 노드 아래에서 곡선이 가장 왼쪽(세로 방향)에 닿는 높이. 길은 여기서부터 곧게 내려가 부두에 닿는다.
    private float RoadBendY => _bottomMargin - _nodeSpacing;

    private float RoadX(float y) => PathX(Mathf.Max(y, RoadBendY));

    // 연장 배경과 이음매가 맞아야 해서 지도 맨 아래·맨 위 색은 따로 둔다(아래 키 배열보다 먼저 선언해야 한다).
    private static readonly Color Sand = new Color(0.93f, 0.84f, 0.62f);
    private static readonly Color SkyTop = new Color(0.60f, 0.80f, 0.96f);

    private static readonly (float t, Color color)[] GroundKeys =
    {
        (0.00f, Sand), // 모래사장
        (0.07f, Sand),
        (0.14f, new Color(0.52f, 0.78f, 0.28f)), // 초원
        (0.55f, new Color(0.68f, 0.84f, 0.32f)),
        (0.78f, new Color(0.97f, 0.80f, 0.40f)), // 꿀빛 언덕
        (0.90f, new Color(0.82f, 0.90f, 0.98f)), // 하늘
        (1.00f, SkyTop)
    };

    // 아래 끝 너머: 물가로 갈수록 젖은 모래색이 되고, 물가 아래는 얕은 물에서 먼바다로 짙어진다.
    private static readonly (float t, Color color)[] ShoreKeys =
    {
        (0.00f, new Color(0.86f, 0.75f, 0.53f)), // 젖은 모래
        (1.00f, Sand)
    };

    private static readonly (float t, Color color)[] SeaKeys =
    {
        (0.00f, new Color(0.10f, 0.36f, 0.70f)), // 먼바다
        (0.60f, new Color(0.10f, 0.36f, 0.70f)),
        (0.85f, new Color(0.18f, 0.58f, 0.86f)),
        (1.00f, new Color(0.38f, 0.83f, 0.86f)) // 물가의 얕은 물
    };

    // 위 끝 너머: 지도 맨 위 하늘색에서 조금 더 짙은 하늘로.
    private static readonly (float t, Color color)[] SkyKeys =
    {
        (0.00f, SkyTop),
        (0.30f, new Color(0.45f, 0.70f, 0.94f)),
        (0.60f, new Color(0.37f, 0.61f, 0.91f)),
        (1.00f, new Color(0.37f, 0.61f, 0.91f))
    };

    // 다시 빌드할 때마다 텍스처가 새로 생기지 않도록 한 번만 만든다.
    private static Sprite _groundSprite;
    private static Sprite _shoreSprite;
    private static Sprite _seaSprite;
    private static Sprite _skySprite;

    private void BuildBackground()
    {
        if (_groundSprite == null) _groundSprite = MapArt.CreateGradient(GroundKeys);
        if (_shoreSprite == null) _shoreSprite = MapArt.CreateGradient(ShoreKeys);
        if (_seaSprite == null) _seaSprite = MapArt.CreateGradient(SeaKeys);
        if (_skySprite == null) _skySprite = MapArt.CreateGradient(SkyKeys);

        Image background = NewImage("Background", _content, _groundSprite, Color.white);
        Stretch(background.rectTransform);

        // 끝에서 더 끌어도 카메라 배경이 드러나지 않게 위·아래로 배경을 이어 붙인다.
        // 스크롤 범위는 Content 크기로만 정해지므로 바깥에 붙인 배경은 스크롤 범위를 바꾸지 않는다.
        PlaceBand(NewImage("Shore", _content, _shoreSprite, Color.white), 0f, -ShoreDepth, 0f);
        PlaceBand(NewImage("Sea", _content, _seaSprite, Color.white), 0f, -EdgeLength, -ShoreDepth);
        PlaceBand(NewImage("SkyAbove", _content, _skySprite, Color.white), 1f, 0f, EdgeLength);

        // 물가의 거품 띠가 모래와 바다의 곧은 경계를 덮는다(진폭 7 < 반폭 12). 그 아래로 옅은 물결 두 줄.
        AddWave("Foam", -ShoreDepth, 7f, 180f, 0f, 24f, new Color(1f, 1f, 1f, 0.95f));
        AddWave("Ripple", -ShoreDepth - 80f, 6f, 240f, 70f, 9f, new Color(1f, 1f, 1f, 0.45f));
        AddWave("Ripple", -ShoreDepth - 190f, 5f, 300f, 150f, 7f, new Color(1f, 1f, 1f, 0.28f));
    }

    // 연장 배경 장식: 모래사장의 불가사리·조개, 바다의 물결 표시, 지도 위 하늘의 구름.
    // 시드를 따로 써서 기존 지도 장식의 배치를 바꾸지 않는다.
    private void BuildEdgeDecor()
    {
        System.Random rng = new System.Random(20261202);
        Vector2 bottom = new Vector2(0.5f, 0f);

        // 모래사장 장식은 부두로 내려가는 길(왼쪽)을 비켜 놓는다.
        float[] starfishX = { -120f, 130f, 410f };
        foreach (float baseX in starfishX)
        {
            float size = Range(rng, 44f, 62f);
            Image starfish = NewImage("Starfish", _content, MapArt.Star, new Color(1f, 0.56f, 0.42f));
            Place(starfish, bottom, new Vector2(baseX + Range(rng, -40f, 40f), -Range(rng, 90f, 230f)), Vector2.one * size);
            starfish.rectTransform.localEulerAngles = new Vector3(0f, 0f, Range(rng, 0f, 72f));
        }

        for (int i = 0; i < 5; i++)
        {
            float size = Range(rng, 18f, 28f);
            Vector2 position = new Vector2(Range(rng, -480f, 480f), -Range(rng, 40f, 250f));
            if (Mathf.Abs(position.x - RoadX(position.y)) < 110f) continue;

            Place(NewImage("Shell", _content, MapArt.Circle, new Color(1f, 0.88f, 0.84f)), bottom, position,
                new Vector2(size * 1.25f, size));
        }

        for (int i = 0; i < 10; i++)
        {
            float y = -ShoreDepth - Mathf.Lerp(280f, 1300f, i / 9f) + Range(rng, -40f, 40f);
            float x = (i % 2 == 0 ? -1f : 1f) * Range(rng, 60f, 460f);
            AddWaveMark(new Vector2(x, y), Range(rng, 54f, 84f), new Color(1f, 1f, 1f, Range(rng, 0.3f, 0.5f)));
        }

        // 높이 올라갈수록 구름을 작게, 하늘색에 섞어 멀어 보이게 한다. 투명도로 흐리게 하면 겹친 원의 테두리가 드러나서
        // 투명도는 기존 구름과 같게 두고 색만 섞는다.
        for (int i = 0; i < 5; i++)
        {
            float k = i / 4f;
            float y = _contentHeight + Mathf.Lerp(200f, 1700f, k) + Range(rng, -80f, 80f);
            float x = (i % 2 == 0 ? -1f : 1f) * Range(rng, 80f, 420f);
            float scale = Mathf.Lerp(1f, 0.72f, k);
            Color cloud = Color.Lerp(Color.white, SkyTop, k * 0.45f);
            cloud.a = 0.92f;
            int puffs = 3 + rng.Next(3);
            for (int p = 0; p < puffs; p++)
            {
                float size = Range(rng, 140f, 260f) * scale;
                Place(NewImage("Cloud", _content, MapArt.Circle, cloud), bottom,
                    new Vector2(x + (p - (puffs - 1) * 0.5f) * 120f * scale, y + Range(rng, -30f, 30f) * scale),
                    new Vector2(size * 1.2f, size * 0.8f));
            }
        }
    }

    // 지도 폭을 넘게 가로로 이어지는 물결선. y는 Content 아래 끝 기준 높이다.
    private void AddWave(string name, float y, float amplitude, float wavelength, float phase, float width, Color color)
    {
        List<Vector2> points = new List<Vector2>();
        for (float x = -WaveHalfWidth; x <= WaveHalfWidth; x += 12f)
        {
            points.Add(new Vector2(x, y + amplitude * Mathf.Sin((x + phase) * Mathf.PI * 2f / wavelength)));
        }
        AddPath(name, points, width, color);
    }

    // 바다 위의 작은 물결 표시(~). center는 Content 아래 끝 가운데 기준이다.
    private void AddWaveMark(Vector2 center, float length, Color color)
    {
        List<Vector2> points = new List<Vector2>();
        for (int i = 0; i <= 12; i++)
        {
            float k = i / 12f;
            points.Add(center + new Vector2((k - 0.5f) * length, Mathf.Sin(k * Mathf.PI * 2f) * length * 0.09f));
        }
        AddPath("WaveMark", points, 6f, color);
    }

    private void BuildDecor()
    {
        System.Random rng = new System.Random(20240607);
        Transform parent = _content;

        for (int i = 0; i < 30; i++)
        {
            float y = Mathf.Lerp(60f, _contentHeight - 360f, i / 30f) + Range(rng, -50f, 50f);
            float t = y / _contentHeight;
            float side = i % 2 == 0 ? -1f : 1f;
            float x = side * Range(rng, 430f, 560f);
            float size = Range(rng, 260f, 460f);

            Color ground = MapArt.SampleKeys(GroundKeys, t);
            Color tint = rng.NextDouble() < 0.5 ? Color.Lerp(ground, Color.black, 0.10f) : Color.Lerp(ground, Color.white, 0.18f);
            Place(NewImage("Hill", parent, MapArt.Circle, tint), new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(size * 1.3f, size));
        }

        for (int i = 0; i < 9; i++)
        {
            float y = _contentHeight - Range(rng, 80f, 700f);
            float x = Range(rng, -420f, 420f);
            int puffs = 3 + rng.Next(3);
            for (int p = 0; p < puffs; p++)
            {
                float size = Range(rng, 140f, 260f);
                Place(NewImage("Cloud", parent, MapArt.Circle, new Color(1f, 1f, 1f, 0.92f)),
                    new Vector2(0.5f, 0f), new Vector2(x + (p - puffs * 0.5f) * 120f, y + Range(rng, -30f, 30f)),
                    new Vector2(size * 1.2f, size * 0.8f));
            }
        }

        Color[] sprinkles =
        {
            new Color(1f, 0.55f, 0.75f), Color.white, new Color(1f, 0.9f, 0.3f), new Color(0.75f, 0.55f, 1f)
        };
        for (int i = 0; i < 90; i++)
        {
            float y = Range(rng, 40f, _contentHeight - 500f);
            float x = Range(rng, -520f, 520f);
            if (Mathf.Abs(x - PathX(y)) < 130f) continue; // 길 위는 비운다

            float size = Range(rng, 16f, 34f);
            Color color = sprinkles[rng.Next(sprinkles.Length)];
            Place(NewImage("Dot", parent, MapArt.Circle, color), new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(size, size));
        }

        for (int i = 0; i < 16; i++)
        {
            float y = Range(rng, 200f, _contentHeight - 200f);
            float x = Range(rng, -500f, 500f);
            if (Mathf.Abs(x - PathX(y)) < 140f) continue;

            float size = Range(rng, 28f, 56f);
            Place(NewImage("Sparkle", parent, MapArt.Star, new Color(1f, 1f, 1f, 0.8f)),
                new Vector2(0.5f, 0f), new Vector2(x, y), new Vector2(size, size));
        }
    }

    private void BuildPath()
    {
        float endY = _contentHeight + PathTopOverhang;
        for (float y = PathStartY; y <= endY; y += 14f) _pathPoints.Add(new Vector2(RoadX(y), y));

        AddPath("PathOutline", _pathPoints, _pathWidth + 28f, new Color(0.45f, 0.27f, 0.10f));
        AddPath("PathBase", _pathPoints, _pathWidth, new Color(0.90f, 0.74f, 0.45f));
        _pathDone = AddPath("PathDone", _pathPoints, _pathWidth - 22f, new Color(1f, 0.86f, 0.35f));
    }

    // 길이 시작되는 나무 부두. 길보다 나중에 그려 길의 아래 끝을 덮는다.
    private void BuildPier()
    {
        float x = RoadX(PierTop);
        float centerY = (PierTop + PierBottom) * 0.5f;
        float length = PierTop - PierBottom;
        float waterY = -ShoreDepth;
        Vector2 bottom = new Vector2(0.5f, 0f);

        // 물 위에 드리운 그림자
        Place(NewImage("PierShadow", _content, null, new Color(0.04f, 0.18f, 0.38f, 0.28f)), bottom,
            new Vector2(x + 16f, (waterY + PierBottom) * 0.5f - 12f), new Vector2(PierWidth + 10f, waterY - PierBottom));

        Place(NewImage("PierEdge", _content, null, PierEdge), bottom, new Vector2(x, centerY), new Vector2(PierWidth + 20f, length));
        Place(NewImage("PierDeck", _content, null, PierDeck), bottom, new Vector2(x, centerY), new Vector2(PierWidth, length - 16f));

        Color gap = new Color(PierEdge.r, PierEdge.g, PierEdge.b, 0.55f);
        for (float y = PierTop - 30f; y > PierBottom + 20f; y -= 26f)
        {
            Place(NewImage("PierGap", _content, null, gap), bottom, new Vector2(x, y), new Vector2(PierWidth, 3f));
        }

        // 물속 말뚝: 부두 끝과 물가 조금 아래, 양옆에 하나씩. 말뚝 둘레로 작은 물결.
        float[] postYs = { PierBottom + 12f, waterY - 80f };
        foreach (float postY in postYs)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 post = new Vector2(x + side * (PierWidth * 0.5f + 6f), postY);
                Place(NewImage("PostRipple", _content, MapArt.Circle, new Color(1f, 1f, 1f, 0.5f)), bottom,
                    post + new Vector2(0f, -12f), new Vector2(60f, 18f));
                Place(NewImage("Post", _content, MapArt.Circle, PierEdge), bottom, post, new Vector2(32f, 32f));
            }
        }
    }

    // 길의 위 끝을 덮는 구름. 길보다 나중에 그려 길이 구름 속으로 들어가는 것처럼 보이게 한다.
    private void BuildPathEndCloud()
    {
        float y = _contentHeight + PathTopOverhang - 40f;
        float x = PathX(y);
        float[] offsets = { -180f, -65f, 60f, 175f };
        float[] sizes = { 210f, 285f, 265f, 205f };
        for (int i = 0; i < offsets.Length; i++)
        {
            Place(NewImage("PathEndCloud", _content, MapArt.Circle, new Color(1f, 1f, 1f, 0.97f)), new Vector2(0.5f, 0f),
                new Vector2(x + offsets[i], y + (i % 2 == 0 ? -12f : 22f)), new Vector2(sizes[i] * 1.2f, sizes[i] * 0.8f));
        }
    }

    private PathGraphic AddPath(string name, IList<Vector2> points, float width, Color color)
    {
        GameObject obj = NewObject(name, _content);
        Stretch((RectTransform)obj.transform);
        PathGraphic graphic = obj.AddComponent<PathGraphic>();
        graphic.raycastTarget = false;
        graphic.SetPath(points, width, color);
        return graphic;
    }

    private void UpdateDonePath()
    {
        if (_pathDone == null) return;

        int reached = Mathf.Min(CampaignProgress.ClearedCount, StageCount - 1);
        float limit = NodeY(reached);
        List<Vector2> done = new List<Vector2>();
        foreach (Vector2 point in _pathPoints)
        {
            if (point.y <= limit) done.Add(point);
        }

        _pathDone.SetPath(done, _pathWidth - 22f, new Color(1f, 0.86f, 0.35f));
    }

    private void BuildNodes()
    {
        for (int i = 0; i < StageCount; i++)
        {
            NodeView node = new NodeView { Index = i, Y = NodeY(i), IsBoss = (i + 1) % 10 == 0 };
            float size = node.IsBoss ? _nodeSize * 1.3f : _nodeSize;
            node.Radius = size * 0.5f;
            node.Position = new Vector2(PathX(node.Y), node.Y);

            GameObject rootObject = NewObject($"Node_{i + 1:00}", _content);
            Place(rootObject, new Vector2(0.5f, 0f), node.Position, new Vector2(size, size));
            node.Root = (RectTransform)rootObject.transform;
            Image hit = rootObject.AddComponent<Image>();
            hit.color = new Color(0f, 0f, 0f, 0f);
            node.Button = rootObject.AddComponent<Button>();
            node.Button.transition = Selectable.Transition.None;
            node.Button.targetGraphic = hit;
            int index = i;
            node.Button.onClick.AddListener(() => OnNodeClicked(index));

            Transform root = rootObject.transform;
            Vector2 center = new Vector2(0.5f, 0.5f);

            Place(NewImage("Shadow", root, MapArt.Circle, new Color(0f, 0f, 0f, 0.28f)), center, new Vector2(0f, -10f), Vector2.one * size * 1.08f);

            node.Glow = NewImage("Glow", root, MapArt.Circle, new Color(1f, 0.9f, 0.4f, 0.55f));
            Place(node.Glow, center, Vector2.zero, Vector2.one * size * 1.4f);
            node.Glow.gameObject.AddComponent<MapPulse>();

            Place(NewImage("Ring", root, MapArt.Circle, RingColor), center, Vector2.zero, Vector2.one * size);
            node.Fill = NewImage("Fill", root, MapArt.Circle, PlayableFill);
            Place(node.Fill, center, Vector2.zero, Vector2.one * size * 0.86f);
            Place(NewImage("Shine", root, MapArt.Circle, new Color(1f, 1f, 1f, 0.24f)), center,
                new Vector2(0f, size * 0.16f), new Vector2(size * 0.6f, size * 0.32f));

            node.Number = NewText("Number", root, (i + 1).ToString(), node.IsBoss ? 76f : 66f);
            Place(node.Number, center, Vector2.zero, new Vector2(size, size));

            node.Lock = NewObject("Lock", root).AddComponent<IconGraphic>();
            node.Lock.IconShape = IconGraphic.Shape.Lock;
            node.Lock.color = LockColor;
            node.Lock.raycastTarget = false;
            Place(node.Lock, center, Vector2.zero, Vector2.one * size * 0.5f);

            BuildStars(node);
            _nodes.Add(node);
        }
    }

    // 별 3개를 노드 위 호에 얹는다. 폰트에 ★ 글자가 없어 별은 벡터로 그린다. 별 자리를 눌러도 노드를 누른 것으로 친다.
    private void BuildStars(NodeView node)
    {
        float starSize = StarSize * (node.IsBoss ? BossStarScale : 1f);
        float arcRadius = node.Radius + StarLift;
        Vector2 center = new Vector2(0.5f, 0.5f);

        Image starHit = NewImage("StarHit", node.Root, null, new Color(0f, 0f, 0f, 0f));
        starHit.raycastTarget = true;
        Place(starHit, center, new Vector2(0f, arcRadius), new Vector2(node.Radius * 2f, starSize * 1.4f));

        node.Stars = new StarGraphic[3];
        node.Twinkles = new StarTwinkle[3];
        for (int s = 0; s < node.Stars.Length; s++)
        {
            float side = 1 - s; // 왼쪽 별 +1, 가운데 0, 오른쪽 별 -1
            float angle = (90f + side * StarArcAngle) * Mathf.Deg2Rad;
            StarGraphic star = NewObject("Star" + s, node.Root).AddComponent<StarGraphic>();
            star.raycastTarget = false;
            Place(star, center, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * arcRadius, Vector2.one * starSize);
            star.rectTransform.localEulerAngles = new Vector3(0f, 0f, side * StarTilt);

            // 십자 반짝이는 별 오른쪽 위에서 스친다.
            GlintGraphic glint = NewObject("Glint", star.transform).AddComponent<GlintGraphic>();
            glint.raycastTarget = false;
            Place(glint, center, new Vector2(starSize * 0.22f, starSize * 0.2f), Vector2.one * starSize * GlintScale);

            StarTwinkle twinkle = star.gameObject.AddComponent<StarTwinkle>();
            twinkle.Init(node.Index * 3 + s + 1, star, glint);
            twinkle.enabled = false;

            node.Stars[s] = star;
            node.Twinkles[s] = twinkle;
        }
    }

    // 현재 도전할 스테이지: 아직 깨지 않은 첫 스테이지 (준비 중이면 마지막 제작 스테이지)
    private int GetFocusIndex()
    {
        int focus = Mathf.Min(CampaignProgress.ClearedCount, StageCount - 1);
        while (focus > 0 && (_campaign == null || _campaign.GetStage(focus) == null)) focus--;
        return focus;
    }

    // 잠긴 노드도 눌러서 카드(여는 조건)를 볼 수 있으므로 버튼은 늘 켜 둔다.
    private void ApplyState(NodeView node, int focusIndex)
    {
        StageConfig stage = _campaign != null ? _campaign.GetStage(node.Index) : null;
        bool ready = stage != null;
        bool unlocked = ready && CampaignProgress.IsUnlocked(node.Index);
        bool cleared = unlocked && CampaignProgress.IsCleared(node.Index);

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
            fill = node.IsBoss ? BossFill : PlayableFill;
            numberColor = node.IsBoss ? Color.white : new Color(0.35f, 0.2f, 0.05f);
        }

        node.Fill.color = fill;
        node.Number.color = numberColor;

        // 잠긴 스테이지는 번호 대신 자물쇠, 준비 중(에셋 없음)은 흐린 번호만 둔다.
        bool locked = ready && !unlocked;
        node.Number.gameObject.SetActive(!locked);
        node.Lock.gameObject.SetActive(locked);

        // 열린 스테이지는 별 3칸을 보인다. 얻은 별만 금색으로 반짝이고 나머지는 어두운 빈 별이다.
        node.EarnedStars = cleared ? Mathf.Clamp(CampaignProgress.GetStars(node.Index), 0, node.Stars.Length) : 0;
        for (int s = 0; s < node.Stars.Length; s++)
        {
            bool earned = s < node.EarnedStars;
            StarGraphic star = node.Stars[s];
            star.gameObject.SetActive(unlocked);
            star.SetColors(earned ? StarOnFill : StarOffFill, earned ? StarOnOutline : StarOffOutline);
            star.Highlight = earned;
            if (!earned) node.Twinkles[s].enabled = false;
        }

        node.Button.interactable = true;
        node.Glow.gameObject.SetActive(unlocked && !cleared && node.Index == focusIndex);
    }

    private void FocusOn(int index)
    {
        float viewportHeight = _viewport.rect.height;
        float scrollable = _contentHeight - viewportHeight;
        if (scrollable <= 0f)
        {
            _scroll.verticalNormalizedPosition = 0f;
            return;
        }

        float y = NodeY(Mathf.Clamp(index, 0, StageCount - 1));
        _scroll.verticalNormalizedPosition = Mathf.Clamp01((y - viewportHeight * 0.45f) / scrollable);
    }

    // 노드를 탭하면 옆에 정보 카드를 연다. 같은 노드를 다시 탭하면 닫고, 다른 노드를 탭하면 카드가 그 노드로 옮겨 간다.
    // 게임은 카드의 시작 버튼으로만 시작한다. 노드에서 시작한 끌기는 지도 스크롤이 되어 여기까지 오지 않는다.
    private void OnNodeClicked(int index)
    {
        if (!Application.isPlaying || _card == null) return;

        if (_card.IsOpen && _card.StageIndex == index)
        {
            _card.Hide(true);
            UiAudio.Play(SfxId.UiClick, 1f, CardTapVolume);
            return;
        }

        OpenCard(index, true);
        if (CanStart(index))
        {
            UiAudio.Play(SfxId.UiClick, 1f, CardTapVolume);
            return;
        }

        StartShake(index);
        UiAudio.Play(SfxId.UiLocked);
    }

    // 지도 빈 곳을 탭하면 카드를 닫는다. 끌기는 클릭이 되지 않고, 카드 바탕을 누른 것은 무시한다.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (_card == null || !_card.IsOpen || eventData.dragging) return;
        if (_scroll == null || eventData.rawPointerPress != _scroll.gameObject) return;

        _card.Hide(true);
    }

    private void OpenCard(int index, bool animate)
    {
        if (_card == null || index < 0 || index >= _nodes.Count) return;

        NodeView node = _nodes[index];
        DescribeStage(index, out string title, out string detail, out bool canStart);
        _card.Show(index, title, detail, canStart, node.Position, node.Radius, CardOnRight(node), _content.rect.width, animate);
    }

    private void DescribeStage(int index, out string title, out string detail, out bool canStart)
    {
        StageConfig stage = _campaign != null ? _campaign.GetStage(index) : null;
        canStart = CanStart(index);
        if (stage == null)
        {
            title = "준비 중";
            detail = "아직 만들고 있는 스테이지예요";
            return;
        }

        title = stage.StageName;
        if (!canStart)
        {
            // N번은 N-1번을 클리어하면 열린다. index는 0부터라 바로 앞 스테이지 번호와 같다.
            detail = $"잠김 · {index}번을 클리어하면 열려요";
            return;
        }

        int best = CampaignProgress.GetBestScore(index);
        detail = best > 0 ? $"최고 {best:N0}" : "기록 없음";
    }

    private bool CanStart(int index)
    {
        return _campaign != null && _campaign.GetStage(index) != null && CampaignProgress.IsUnlocked(index);
    }

    // 노드가 지도 왼쪽에 있으면 오른쪽에, 오른쪽에 있으면 왼쪽에 카드를 놓는다.
    // 가운데 노드는 다음 스테이지의 반대쪽에 놓아 이어지는 길을 가리지 않는다.
    private bool CardOnRight(NodeView node)
    {
        if (node.Position.x < -1f) return true;
        if (node.Position.x > 1f) return false;

        float next = node.Index + 1 < StageCount ? PathX(NodeY(node.Index + 1)) : -PathX(NodeY(node.Index - 1));
        return next < 0f;
    }

    private void StartStage(int index)
    {
        if (!Application.isPlaying || !CanStart(index)) return;

        CampaignProgress.SelectedStageIndex = index;
        SceneManager.LoadScene(CampaignProgress.GameSceneName);
    }

    private void StartShake(int index)
    {
        StopShake();
        _shakeIndex = index;
        _shakeStart = Time.unscaledTime;
    }

    private void UpdateShake()
    {
        if (_shakeIndex < 0) return;

        float progress = (Time.unscaledTime - _shakeStart) / ShakeDuration;
        if (progress >= 1f)
        {
            StopShake();
            return;
        }

        NodeView node = _nodes[_shakeIndex];
        float offset = Mathf.Sin(progress * ShakeCycles * Mathf.PI * 2f) * ShakeDistance * (1f - progress);
        node.Root.anchoredPosition = node.Position + new Vector2(offset, 0f);
    }

    private void StopShake()
    {
        if (_shakeIndex >= 0 && _shakeIndex < _nodes.Count) _nodes[_shakeIndex].Root.anchoredPosition = _nodes[_shakeIndex].Position;
        _shakeIndex = -1;
    }

    // 화면에 보이는 노드의 얻은 별만 반짝인다.
    private void UpdateTwinkles()
    {
        Rect view = _viewport.rect;
        foreach (NodeView node in _nodes)
        {
            float y = _viewport.InverseTransformPoint(node.Root.position).y;
            bool visible = y > view.yMin - TwinkleMargin && y < view.yMax + TwinkleMargin;
            for (int s = 0; s < node.Twinkles.Length; s++)
            {
                bool on = visible && s < node.EarnedStars;
                if (node.Twinkles[s].enabled != on) node.Twinkles[s].enabled = on;
            }
        }
    }

    private static float Range(System.Random rng, float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }

    private static GameObject NewObject(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.hideFlags = HideFlags.DontSaveInEditor;
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static Image NewImage(string name, Transform parent, Sprite sprite, Color color)
    {
        GameObject obj = NewObject(name, parent);
        Image image = obj.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private TMP_Text NewText(string name, Transform parent, string content, float size)
    {
        GameObject obj = NewObject(name, parent);
        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        if (_font != null) text.font = _font;
        text.text = content;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        text.richText = true;
        return text;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // Content 아래 끝(anchorY 0)이나 위 끝(anchorY 1)을 기준으로 bottom~top 높이에 가로로 꽉 차게 놓는다.
    private static void PlaceBand(Graphic graphic, float anchorY, float bottom, float top)
    {
        RectTransform rect = graphic.rectTransform;
        rect.anchorMin = new Vector2(0f, anchorY);
        rect.anchorMax = new Vector2(1f, anchorY);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = new Vector2(0f, bottom);
        rect.offsetMax = new Vector2(0f, top);
    }

    private static void Place(GameObject obj, Vector2 anchor, Vector2 position, Vector2 size)
    {
        Place((RectTransform)obj.transform, anchor, position, size);
    }

    private static void Place(Graphic graphic, Vector2 anchor, Vector2 position, Vector2 size)
    {
        Place(graphic.rectTransform, anchor, position, size);
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}
