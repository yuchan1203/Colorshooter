using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 도감의 적 그림(GameDesign 8.11). EnemyArtSet의 몸통·무늬와 늘 붙는 부품, 보스 고리를 UI Image로 겹친다.
// 실루엣은 같은 그림을 한 색으로 칠해 만든다. 색만 곱하면 짙은 윤곽선과 눈이 몸보다 더 검게 비쳐서,
// 실루엣에서는 몸통을 맨 위에 그려 몸 안쪽의 무늬(눈, 윤곽선)와 부품 안쪽을 덮는다.
public static class CodexPicture
{
    private const int PatternOrder = 2;          // EnemyLook과 같은 겹 순서
    private const float StripeAlpha = 0.45f;     // 카멜레온 줄무늬의 평소 투명도(ChameleonEnemy)
    private const float TwinOffset = 0.32f;      // 쌍둥이의 평평한 쪽이 맞닿는 거리(1유닛 기준)

    private struct Layer
    {
        public Sprite Sprite;
        public Vector2 Center;
        public int Order;
        public Color Color;
        public bool Flip;
        public bool IsBody;
    }

    // 그림 전체의 가운데가 parent 가운데에 오게 그린다. pixelsPerUnit은 1유닛의 화면 크기(px)다.
    public static void Build(RectTransform parent, CodexPage page, float pixelsPerUnit, bool silhouette, bool rings = true)
    {
        List<Layer> layers = Layers(page, rings);
        Rect bounds = Bounds(layers);
        // 실루엣은 몸통을 맨 위에 그린다.
        List<Layer> drawn = silhouette ? layers.FindAll(l => !l.IsBody) : layers;
        if (silhouette) drawn.AddRange(layers.FindAll(l => l.IsBody));
        foreach (Layer layer in drawn)
        {
            Image image = MapUi.NewImage(layer.Sprite.name, parent, layer.Sprite, silhouette ? GameAssets.UIPalette.Silhouette : layer.Color);
            MapUi.Place(image, new Vector2(0.5f, 0.5f), (layer.Center - bounds.center) * pixelsPerUnit,
                (Vector2)layer.Sprite.bounds.size * pixelsPerUnit);
            if (layer.Flip) image.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
        }
    }

    // 그림의 긴 변(1유닛 기준). 작은 칸에 맞춰 줄일 때 쓴다.
    public static float Extent(CodexPage page, bool rings = true)
    {
        Rect bounds = Bounds(Layers(page, rings));
        return Mathf.Max(0.01f, bounds.width, bounds.height);
    }

    // 밑에서부터 그리는 순서로 돌려준다.
    private static List<Layer> Layers(CodexPage page, bool rings)
    {
        List<Layer> layers = new List<Layer>();
        EnemyArtSet.Entry entry = EnemyArtSet.Instance == null ? null
            : page.Kind == EnemyKind.Boss ? EnemyArtSet.Instance.FindBoss(page.BossType) : EnemyArtSet.Instance.Find(page.Kind);
        if (entry == null) return layers;

        if (page.Kind == EnemyKind.Twin)
        {
            // 평평한 쪽이 서로를 보게 두 마리를 붙여 하트로 보인다.
            AddEnemy(layers, entry, page, rings, -TwinOffset, false);
            AddEnemy(layers, entry, page, rings, TwinOffset, true);
            return layers;
        }
        AddEnemy(layers, entry, page, rings, 0f, false);
        return layers;
    }

    private static void AddEnemy(List<Layer> layers, EnemyArtSet.Entry entry, CodexPage page, bool rings, float x, bool flip)
    {
        List<Layer> own = new List<Layer>();
        Add(own, entry.Body, new Vector2(x, 0f), 0, page.Color.ToColor(), flip, isBody: true);
        Add(own, entry.Pattern, new Vector2(x, 0f), PatternOrder, Color.white, flip);
        foreach (EnemyArtSet.Part part in entry.Parts)
        {
            if (!part.AutoAttach) continue;
            Color color = part.Name == "Stripes" ? new Color(1f, 1f, 1f, StripeAlpha) : Color.white;
            Add(own, part.Sprite, new Vector2(x + (flip ? -part.Offset.x : part.Offset.x), part.Offset.y), part.Order, color, flip);
        }
        EnemyArtSet.Part mouth = entry.FindPart(AbsorberEnemy.MouthPart(page.Kind, page.Color));
        if (mouth != null) Add(own, mouth.Sprite, new Vector2(x + mouth.Offset.x, mouth.Offset.y), mouth.Order, Color.white, flip);
        for (int i = 1; rings && i <= page.Rings; i++)
        {
            EnemyArtSet.Part ring = entry.FindPart("Ring" + i);
            if (ring != null) Add(own, ring.Sprite, ring.Offset, ring.Order, Color.white, false);
        }
        own.Sort((a, b) => a.Order.CompareTo(b.Order));
        layers.AddRange(own);
    }

    private static void Add(List<Layer> layers, Sprite sprite, Vector2 center, int order, Color color, bool flip, bool isBody = false)
    {
        if (sprite != null) layers.Add(new Layer { Sprite = sprite, Center = center, Order = order, Color = color, Flip = flip, IsBody = isBody });
    }

    private static Rect Bounds(List<Layer> layers)
    {
        if (layers.Count == 0) return new Rect();

        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        foreach (Layer layer in layers)
        {
            Vector2 half = (Vector2)layer.Sprite.bounds.extents;
            min = Vector2.Min(min, layer.Center - half);
            max = Vector2.Max(max, layer.Center + half);
        }
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }
}
