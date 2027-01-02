using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 지도의 배경 풍경: 땅·하늘 그라데이션, 무지개 고리, 언덕·나무·꽃·구름, 지도 끝 너머의 모래사장·바다·하늘, 나무 부두, 길 끝 구름.
// 한 번 만들면 바뀌지 않는다. 장식은 고정 시드로 놓으므로 매번 같은 자리에 나온다(난수를 뽑는 순서를 바꾸면 배치가 달라진다).
// 나무·꽃·구름 그림은 StageMapArtSet에서 꺼낸다.
public static class StageMapScenery
{
    // 지도 위·아래 끝 너머에 이어 붙이는 배경 길이. 끝에서 끌면 탄성 스크롤은 뷰포트 높이보다 덜 밀리지만,
    // 마우스 휠은 한 칸에 360(틱당 6 × 감도 60)씩 밀어 빠르게 돌리면 더 멀리 가므로 넉넉히 잡는다.
    private const float EdgeLength = 4000f;
    // 지도 아래 끝에서 물가까지 이어지는 모래사장 깊이. 맨 아래 언덕(끝 너머로 최대 220)이 물에 걸리지 않는다.
    private const float ShoreDepth = 300f;
    private const float WaveHalfWidth = 800f;

    private const float PierBottom = -470f;
    private const float PierWidth = 112f;

    private static readonly Color PierDeck = new Color(0.76f, 0.54f, 0.31f);
    private static readonly Color PierEdge = new Color(0.42f, 0.25f, 0.11f);

    // 연장 배경과 이음매가 맞아야 해서 지도 맨 아래·맨 위 색은 따로 둔다(아래 키 배열보다 먼저 선언해야 한다).
    private static readonly Color Sand = new Color(0.93f, 0.84f, 0.62f);
    private static readonly Color SkyTop = new Color(0.60f, 0.80f, 0.96f);

    // 땅색의 다섯 테마 지역(해변·초원·꿀빛 언덕·하늘·무지개 하늘). 키의 t는 5막 기준 높이 비율이고(지역 r은 r/5 ~ (r+1)/5),
    // 실제 땅색은 막 수(CampaignProgress.TotalActs)에 맞춰 막마다 이 지역을 차례로 놓아 만든다(GroundKeys).
    // 막이 다섯보다 많으면 지역이 처음부터 되풀이된다(새 막의 그림을 만들기 전까지의 대체).
    private const int ThemeCount = 5;

    private static readonly (float t, Color color)[] ThemeKeys =
    {
        (0.00f, Sand), // 모래사장
        (0.07f, Sand),
        (0.14f, new Color(0.52f, 0.78f, 0.28f)), // 초원
        (0.36f, new Color(0.68f, 0.84f, 0.32f)),
        (0.50f, new Color(0.97f, 0.80f, 0.40f)), // 꿀빛 언덕
        (0.64f, new Color(0.82f, 0.90f, 0.98f)), // 하늘
        (0.73f, new Color(0.80f, 0.86f, 0.98f)),
        (0.79f, new Color(0.86f, 0.80f, 0.98f)), // 무지개 하늘(연보라 → 분홍 → 살구 → 민트)
        (0.84f, new Color(0.98f, 0.82f, 0.91f)),
        (0.89f, new Color(1.00f, 0.90f, 0.78f)),
        (0.94f, new Color(0.82f, 0.95f, 0.88f)),
        (1.00f, SkyTop)
    };

    private static (float t, Color color)[] _groundKeys;
    private static int _groundKeyActs;

    private static (float t, Color color)[] GroundKeys
    {
        get
        {
            int acts = CampaignProgress.TotalActs;
            if (_groundKeys == null || _groundKeyActs != acts)
            {
                _groundKeyActs = acts;
                _groundKeys = BuildGroundKeys(acts);
                _groundSprite = null;   // 키가 바뀌면 그라데이션 그림도 다시 만든다
            }
            return _groundKeys;
        }
    }

    // 5막 기준 높이 비율 t5(지역 안의 위치)를 act번째 막 안의 지도 높이 비율로 옮긴다. 5막이면 t5 그대로다.
    private static float ActT(float t5, int act)
    {
        int region = act % ThemeCount;
        return (act + (t5 * ThemeCount - region)) / CampaignProgress.TotalActs;
    }

    private static (float t, Color color)[] BuildGroundKeys(int acts)
    {
        List<(float t, Color color)> keys = new List<(float t, Color color)>();
        for (int act = 0; act < acts; act++)
        {
            int region = act % ThemeCount;
            foreach ((float t5, Color color) in ThemeKeys)
            {
                float local = t5 * ThemeCount;
                if (local < region || local >= region + 1) continue;
                keys.Add((ActT(t5, act), color));
            }
        }
        keys.Add((1f, SkyTop));
        return keys.ToArray();
    }

    // 그림 장식(StageMapArtSet)을 놓는 지역별 높이 범위(5막 기준 비율). 땅색이 바뀌는 중간에서 다음 지역으로 넘긴다.
    private static readonly (float from, float to)[] ArtZones = { (0f, 0.103f), (0.103f, 0.42f), (0.42f, 0.58f), (0.58f, 0.76f), (0.76f, 1f) };
    private const float HillHalfWidth = 1400f;      // StageMapCover처럼 어떤 화면비에서도 옆이 비지 않는 폭
    private const float HillStep = 330f;

    // 무지개 하늘 지역의 고리 색(바깥부터)
    private static readonly Color[] RainbowBands =
    {
        new Color(1f, 0.62f, 0.68f), new Color(1f, 0.78f, 0.55f), new Color(1f, 0.93f, 0.55f),
        new Color(0.62f, 0.90f, 0.62f), new Color(0.58f, 0.78f, 1f), new Color(0.74f, 0.62f, 1f)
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

    // 길보다 먼저(아래에) 그리는 것: 배경, 지도 안 장식, 지도 끝 너머 장식
    public static void BuildUnderPath(RectTransform content, StageMapLayout layout)
    {
        BuildBackground(content, layout);
        BuildHills(content, layout);
        BuildRainbows(content, layout);
        BuildDecor(content, layout);
        BuildEdgeDecor(content, layout);
    }

    // 길보다 나중에(위에) 그려 길의 양 끝을 덮는 것: 아래 끝의 부두, 위 끝의 구름
    public static void BuildOverPath(RectTransform content, StageMapLayout layout)
    {
        BuildPier(content, layout);
        BuildPathEndCloud(content, layout);
    }

    private static void BuildBackground(RectTransform content, StageMapLayout layout)
    {
        if (_groundSprite == null) _groundSprite = MapArt.CreateGradient(GroundKeys);
        if (_shoreSprite == null) _shoreSprite = MapArt.CreateGradient(ShoreKeys);
        if (_seaSprite == null) _seaSprite = MapArt.CreateGradient(SeaKeys);
        if (_skySprite == null) _skySprite = MapArt.CreateGradient(SkyKeys);

        // 땅 그라데이션은 Content 높이가 아니라 지도 전체 높이(ContentHeight)에 맞춘다. 막이 가려져 Content가 짧아져도 색이 눌리지 않는다.
        Image background = MapUi.NewImage("Background", content, _groundSprite, Color.white);
        RectTransform ground = background.rectTransform;
        ground.anchorMin = Vector2.zero;
        ground.anchorMax = new Vector2(1f, 0f);
        ground.pivot = new Vector2(0.5f, 0f);
        ground.offsetMin = Vector2.zero;
        ground.offsetMax = new Vector2(0f, layout.ContentHeight);

        // 끝에서 더 끌어도 카메라 배경이 드러나지 않게 위·아래로 배경을 이어 붙인다.
        // 스크롤 범위는 Content 크기로만 정해지므로 바깥에 붙인 배경은 스크롤 범위를 바꾸지 않는다.
        MapUi.PlaceBand(MapUi.NewImage("Shore", content, _shoreSprite, Color.white), 0f, -ShoreDepth, 0f);
        MapUi.PlaceBand(MapUi.NewImage("Sea", content, _seaSprite, Color.white), 0f, -EdgeLength, -ShoreDepth);
        MapUi.PlaceBand(MapUi.NewImage("SkyAbove", content, _skySprite, Color.white), 1f, 0f, EdgeLength);

        // 물가의 거품 띠가 모래와 바다의 곧은 경계를 덮는다(진폭 7 < 반폭 12). 그 아래로 옅은 물결 두 줄.
        AddWave(content, "Foam", -ShoreDepth, 7f, 180f, 0f, 24f, new Color(1f, 1f, 1f, 0.95f));
        AddWave(content, "Ripple", -ShoreDepth - 80f, 6f, 240f, 70f, 9f, new Color(1f, 1f, 1f, 0.45f));
        AddWave(content, "Ripple", -ShoreDepth - 190f, 5f, 300f, 150f, 7f, new Color(1f, 1f, 1f, 0.28f));
    }

    // 무지개 하늘 지역(5막, 막이 더 많으면 그 지역이 되풀이되는 막)의 양옆 무지개 고리. 언덕보다 나중, 나무·구름보다 먼저 그린다. 안쪽 끝은 구름에서 솟는 것처럼 구름으로 덮는다.
    private static void BuildRainbows(RectTransform content, StageMapLayout layout)
    {
        (float side, float t5, float radius)[] arcs = { (-1f, 0.81f, 330f), (1f, 0.90f, 290f) };
        for (int act = ThemeCount - 1; act < CampaignProgress.TotalActs; act += ThemeCount)
        foreach (var (side, t5, radius) in arcs)
        {
            Vector2 center = new Vector2(side * 560f, layout.ContentHeight * ActT(t5, act));
            for (int band = 0; band < RainbowBands.Length; band++)
            {
                float r = radius - band * 24f;
                List<Vector2> points = new List<Vector2>();
                for (int i = 0; i <= 40; i++)
                {
                    float angle = Mathf.PI * i / 40f;
                    points.Add(center + new Vector2(Mathf.Cos(angle) * r, Mathf.Sin(angle) * r));
                }
                Color color = RainbowBands[band];
                color.a = 0.75f;
                MapUi.NewPath("Rainbow", content, points, 24f, color);
            }
            AddCloud(content, "RainbowCloud", 1, center + new Vector2(-side * (radius - 60f), -4f), 1.15f, Color.white);
        }
    }

    // act번째 막에서 그림 장식이 맡는 지역과 높이 범위. 그림이 없는 지역이면 null이다.
    private static StageMapArtSet.Region ArtRegion(StageMapLayout layout, int act, out float from, out float to)
    {
        int theme = act % ThemeCount;
        from = to = 0f;
        StageMapArtSet art = GameAssets.StageMapArt;
        StageMapArtSet.Region region = art != null && theme < ArtZones.Length ? art.Find(theme) : null;
        if (region == null) return null;
        from = layout.ContentHeight * ActT(ArtZones[theme].from, act);
        to = layout.ContentHeight * ActT(ArtZones[theme].to, act);
        return region;
    }

    // 굽은 언덕을 겹겹이 깐다. 언덕은 아래로 번지므로 모든 지역의 언덕을 장식보다 먼저 깐다
    // (지역마다 따로 그리면 위 지역 언덕이 아래 지역 나무를 덮는다). 위 막부터 그린다.
    private static void BuildHills(RectTransform content, StageMapLayout layout)
    {
        for (int act = CampaignProgress.TotalActs - 1; act >= 0; act--)
        {
            if (ArtRegion(layout, act, out float from, out float to) != null) BuildHills(content, layout, from, to, 20270102 + act);
        }
    }

    // 지역마다 나무·바위·꽃·구름 무리를 놓는다. 길 위는 비운다.
    private static void BuildDecor(RectTransform content, StageMapLayout layout)
    {
        for (int act = CampaignProgress.TotalActs - 1; act >= 0; act--)
        {
            StageMapArtSet.Region region = ArtRegion(layout, act, out float from, out float to);
            if (region != null) BuildRegionDecor(content, layout, region, act, from, to);
        }
    }

    private static void BuildRegionDecor(RectTransform content, StageMapLayout layout, StageMapArtSet.Region region, int act, float from, float to)
    {
        Vector2[][] sizes = new Vector2[StageMapDecorLayout.TierCount][];
        for (int tier = 0; tier < sizes.Length; tier++) sizes[tier] = System.Array.ConvertAll(region.Tier(tier), StageMapArtSet.SizeOf);

        // 지도 맨 아래는 끝 너머 모래사장까지 작은 것을 흩는다.
        float smallFrom = act == 0 ? 60f - ShoreDepth : from;
        foreach (StageMapDecorLayout.Item item in StageMapDecorLayout.Build(layout, smallFrom, to, from, sizes, 711 + act))
        {
            Image image = MapUi.NewImage("Decor", content, region.Tier(item.Tier)[item.Variant], Color.white);
            float scale = item.Size.y / sizes[item.Tier][item.Variant].y;
            Vector2 center = item.Ground + Vector2.up * (item.Size.y * 0.5f - StageMapArtSet.GroundInset * scale);
            MapUi.Place(image, new Vector2(0.5f, 0f), center, item.Size);
            if (item.Flip) image.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }
    }

    // 언덕은 땅색에서 밝게·어둡게 번갈아 얻는다. 어두운 쪽은 검정을 섞으면 옅은 하늘색이 탁해지므로 땅색을 제곱해 색을 살린다. 위(먼 것)부터 그려 아래 언덕이 앞에 온다.
    private static void BuildHills(RectTransform content, StageMapLayout layout, float from, float to, int seed)
    {
        System.Random rng = new System.Random(seed);
        int index = 0;
        for (float y = to; y > from; y -= HillStep, index++)
        {
            float waveA = Range(rng, 900f, 1300f);
            float waveB = Range(rng, 420f, 620f);
            float phaseA = Range(rng, 0f, 6.28f);
            float phaseB = Range(rng, 0f, 6.28f);
            float height = Range(rng, 46f, 70f);
            List<Vector2> top = new List<Vector2>();
            for (float x = -HillHalfWidth; x <= HillHalfWidth; x += 20f)
            {
                float rise = Mathf.Sin(x * Mathf.PI * 2f / waveA + phaseA) * height + Mathf.Sin(x * Mathf.PI * 2f / waveB + phaseB) * height * 0.25f;
                top.Add(new Vector2(x, y + rise));
            }

            Color ground = MapArt.SampleKeys(GroundKeys, y / layout.ContentHeight);
            Color fill = index % 2 == 0 ? Color.Lerp(ground, ground * ground, 0.3f) : Color.Lerp(ground, Color.white, 0.14f);
            HillBandGraphic band = MapUi.New<HillBandGraphic>("HillBand", content);
            MapUi.Stretch(band.rectTransform);
            band.raycastTarget = false;
            band.SetBand(top, HillStep * 1.25f, 7f, fill, Color.Lerp(fill, Color.white, 0.34f));
        }
    }

    // 구름 그림 하나를 바닥 가운데가 position에 오게 놓는다. variant가 그림 수보다 크면 되풀이한다.
    private static void AddCloud(RectTransform content, string name, int variant, Vector2 position, float scale, Color color)
    {
        StageMapArtSet art = GameAssets.StageMapArt;
        if (art == null || art.Clouds == null || art.Clouds.Length == 0) return;
        Sprite sprite = art.Clouds[variant % art.Clouds.Length];
        Vector2 size = StageMapArtSet.SizeOf(sprite) * scale;
        Vector2 center = position + Vector2.up * (size.y * 0.5f - StageMapArtSet.GroundInset * scale);
        MapUi.Place(MapUi.NewImage(name, content, sprite, color), new Vector2(0.5f, 0f), center, size);
    }

    // 지도 끝 너머 장식: 바다의 물결 표시, 지도 위 하늘의 구름. 모래사장의 불가사리·조개는 BuildRegionDecor가 놓는다.
    private static void BuildEdgeDecor(RectTransform content, StageMapLayout layout)
    {
        System.Random rng = new System.Random(20261202);

        for (int i = 0; i < 10; i++)
        {
            float y = -ShoreDepth - Mathf.Lerp(280f, 1300f, i / 9f) + Range(rng, -40f, 40f);
            float x = (i % 2 == 0 ? -1f : 1f) * Range(rng, 60f, 460f);
            AddWaveMark(content, new Vector2(x, y), Range(rng, 54f, 84f), new Color(1f, 1f, 1f, Range(rng, 0.3f, 0.5f)));
        }

        // 높이 올라갈수록 구름을 작게, 하늘색에 섞어 멀어 보이게 한다.
        for (int i = 0; i < 7; i++)
        {
            float k = i / 6f;
            float y = layout.ContentHeight + Mathf.Lerp(320f, 1800f, k) + Range(rng, -60f, 60f);
            float x = (i % 2 == 0 ? -1f : 1f) * Range(rng, 120f, 420f);
            AddCloud(content, "Cloud", rng.Next(2), new Vector2(x, y), Mathf.Lerp(1.15f, 0.75f, k), Color.Lerp(Color.white, SkyTop, k * 0.45f));
        }
    }

    // 지도 폭을 넘게 가로로 이어지는 물결선. y는 Content 아래 끝 기준 높이다.
    private static void AddWave(RectTransform content, string name, float y, float amplitude, float wavelength, float phase, float width, Color color)
    {
        List<Vector2> points = new List<Vector2>();
        for (float x = -WaveHalfWidth; x <= WaveHalfWidth; x += 12f)
        {
            points.Add(new Vector2(x, y + amplitude * Mathf.Sin((x + phase) * Mathf.PI * 2f / wavelength)));
        }
        MapUi.NewPath(name, content, points, width, color);
    }

    // 바다 위의 작은 물결 표시(~). center는 Content 아래 끝 가운데 기준이다.
    private static void AddWaveMark(RectTransform content, Vector2 center, float length, Color color)
    {
        List<Vector2> points = new List<Vector2>();
        for (int i = 0; i <= 12; i++)
        {
            float k = i / 12f;
            points.Add(center + new Vector2((k - 0.5f) * length, Mathf.Sin(k * Mathf.PI * 2f) * length * 0.09f));
        }
        MapUi.NewPath("WaveMark", content, points, 6f, color);
    }

    // 길이 시작되는 나무 부두. 길보다 나중에 그려 길의 아래 끝을 덮는다. 모래사장에서 물가(-ShoreDepth) 너머 바다로 나간다.
    private static void BuildPier(RectTransform content, StageMapLayout layout)
    {
        float top = StageMapLayout.PierTop;
        float x = layout.RoadX(top);
        float centerY = (top + PierBottom) * 0.5f;
        float length = top - PierBottom;
        float waterY = -ShoreDepth;
        Vector2 bottom = new Vector2(0.5f, 0f);

        // 물 위에 드리운 그림자
        MapUi.Place(MapUi.NewImage("PierShadow", content, null, new Color(0.04f, 0.18f, 0.38f, 0.28f)), bottom,
            new Vector2(x + 16f, (waterY + PierBottom) * 0.5f - 12f), new Vector2(PierWidth + 10f, waterY - PierBottom));

        MapUi.Place(MapUi.NewImage("PierEdge", content, null, PierEdge), bottom, new Vector2(x, centerY), new Vector2(PierWidth + 20f, length));
        MapUi.Place(MapUi.NewImage("PierDeck", content, null, PierDeck), bottom, new Vector2(x, centerY), new Vector2(PierWidth, length - 16f));

        Color gap = new Color(PierEdge.r, PierEdge.g, PierEdge.b, 0.55f);
        for (float y = top - 30f; y > PierBottom + 20f; y -= 26f)
        {
            MapUi.Place(MapUi.NewImage("PierGap", content, null, gap), bottom, new Vector2(x, y), new Vector2(PierWidth, 3f));
        }

        // 물속 말뚝: 부두 끝과 물가 조금 아래, 양옆에 하나씩. 말뚝 둘레로 작은 물결.
        float[] postYs = { PierBottom + 12f, waterY - 80f };
        foreach (float postY in postYs)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 post = new Vector2(x + side * (PierWidth * 0.5f + 6f), postY);
                MapUi.Place(MapUi.NewImage("PostRipple", content, MapArt.Circle, new Color(1f, 1f, 1f, 0.5f)), bottom,
                    post + new Vector2(0f, -12f), new Vector2(60f, 18f));
                MapUi.Place(MapUi.NewImage("Post", content, MapArt.Circle, PierEdge), bottom, post, new Vector2(32f, 32f));
            }
        }
    }

    // 길의 위 끝을 덮는 구름. 길보다 나중에 그려 길이 구름 속으로 들어가는 것처럼 보이게 한다.
    private static void BuildPathEndCloud(RectTransform content, StageMapLayout layout)
    {
        float y = layout.ContentHeight + StageMapLayout.PathTopOverhang - 40f;
        float x = layout.PathX(y);
        // 가운데 큰 구름이 길을 덮고 양옆 구름이 이어 붙는다.
        AddCloud(content, "PathEndCloud", 1, new Vector2(x - 190f, y - 70f), 1.25f, Color.white);
        AddCloud(content, "PathEndCloud", 1, new Vector2(x + 185f, y - 50f), 1.15f, Color.white);
        AddCloud(content, "PathEndCloud", 0, new Vector2(x, y - 110f), 1.3f, Color.white);
    }

    private static float Range(System.Random rng, float min, float max)
    {
        return min + (float)rng.NextDouble() * (max - min);
    }
}
