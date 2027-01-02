using System.Collections.Generic;
using UnityEngine;

// 스테이지 지도 장식의 자리 계산(그리기 없음). 큰 것 하나에 작은 것을 붙여 무리 짓고, 무리 사이에는 작은 것만 드문드문 흩는다.
// 길과 노드가 장식 위에 그려지므로 그림이 길·노드에 잘리지 않는 자리에만 놓는다.
public static class StageMapDecorLayout
{
    public const int TierCount = 3;             // 0 큰 것, 1 중간, 2 작은 것

    private const float RoadHalf = 72f;         // 길 반폭(윤곽 포함) + 여유
    private const float NodeHalfWidth = 128f;   // 노드와 그 위에 호로 얹힌 별
    private const float NodeBelow = 90f;
    private const float NodeAbove = 170f;
    private const float ClusterStep = 300f;     // 무리 한 줄의 높이 간격
    private const float SmallStep = 105f;
    private const float MaxX = 540f;
    private const int Tries = 24;

    public struct Item
    {
        public int Tier;
        public int Variant;
        public Vector2 Ground;      // 바닥 가운데(지도 Content 아래 끝 가운데 기준)
        public Vector2 Size;
        public bool Flip;

        // 그림의 여백을 뺀 어림 영역
        public Rect Body => new Rect(Ground.x - Size.x * 0.42f, Ground.y, Size.x * 0.84f, Size.y * 0.88f);
    }

    // from~to 높이에 장식을 놓는다. sizes[tier][variant]는 그림 크기다. 먼 것(위쪽)부터 그리도록 높이 내림차순으로 돌려준다.
    // 중간 이상은 clusterFrom보다 위에만 놓는다(지도 아래 끝 너머 모래사장에는 작은 것만 둔다).
    public static List<Item> Build(StageMapLayout layout, float from, float to, float clusterFrom, Vector2[][] sizes, int seed)
    {
        System.Random rng = new System.Random(seed);
        List<Item> items = new List<Item>();

        for (float y = clusterFrom; y < to; y += ClusterStep)
        {
            float top = Mathf.Min(y + ClusterStep, to);
            for (int side = -1; side <= 1; side += 2)
            {
                // 길이 굽어 들어와 좁은 쪽에는 큰 것이 들어가지 않으므로 중간 것으로 대신한다.
                if (!TryPlace(rng, layout, items, sizes, 0, side, y, top, out Item main)
                    && !TryPlace(rng, layout, items, sizes, 1, side, y, top, out main)) continue;

                for (int i = 0, friends = 2 + rng.Next(2); i < friends; i++)
                {
                    int tier = i == 0 && main.Tier == 0 ? 1 : 2;
                    TryPlaceNear(rng, layout, items, sizes, tier, main, from, to);
                }
            }
        }

        for (float y = from; y < to; y += SmallStep)
        {
            TryPlace(rng, layout, items, sizes, 2, rng.Next(2) * 2 - 1, y, Mathf.Min(y + SmallStep, to), out _);
        }

        items.Sort((a, b) => b.Ground.y.CompareTo(a.Ground.y));
        return items;
    }

    private static bool TryPlace(System.Random rng, StageMapLayout layout, List<Item> items, Vector2[][] sizes, int tier, int side, float from, float to, out Item item)
    {
        for (int i = 0; i < Tries; i++)
        {
            float y = Range(rng, from, to);
            float road = layout.RoadX(y);
            float x = side < 0 ? Range(rng, -MaxX, Mathf.Max(-MaxX, road)) : Range(rng, Mathf.Min(MaxX, road), MaxX);
            item = NewItem(rng, sizes, tier, new Vector2(x, y));
            if (item.Size == Vector2.zero) return false;
            if (!IsFree(layout, items, item, tier == 2 ? 46f : 18f)) continue;
            items.Add(item);
            return true;
        }
        item = default;
        return false;
    }

    private static void TryPlaceNear(System.Random rng, StageMapLayout layout, List<Item> items, Vector2[][] sizes, int tier, Item main, float from, float to)
    {
        for (int i = 0; i < Tries; i++)
        {
            float side = rng.Next(2) * 2 - 1;
            Item item = NewItem(rng, sizes, tier, Vector2.zero);
            if (item.Size == Vector2.zero) return;
            // 큰 것은 줄기만 땅에 닿으므로 작은 것을 잎 아래까지 바짝 붙인다.
            float reach = (main.Tier == 0 ? 34f : main.Size.x * 0.42f) + item.Size.x * 0.42f;
            item.Ground = main.Ground + new Vector2(side * (reach + Range(rng, 0f, 40f)), Range(rng, -46f, 22f));
            if (item.Ground.y < from || item.Ground.y > to || Mathf.Abs(item.Ground.x) > MaxX) continue;
            if (!IsFree(layout, items, item, 0f, main)) continue;
            items.Add(item);
            return;
        }
    }

    private static Item NewItem(System.Random rng, Vector2[][] sizes, int tier, Vector2 ground)
    {
        int count = sizes[tier].Length;
        if (count == 0) return default;
        int variant = rng.Next(count);
        return new Item
        {
            Tier = tier,
            Variant = variant,
            Ground = ground,
            Size = sizes[tier][variant] * Range(rng, 0.86f, 1.08f),
            Flip = rng.Next(2) == 0
        };
    }

    // 길·노드와 겹치지 않고, 다른 장식과 gap 이상 떨어졌는지. main(같은 무리의 큰 것)과는 잎 아래로 들어가도 된다.
    private static bool IsFree(StageMapLayout layout, List<Item> items, Item item, float gap, Item? main = null)
    {
        Rect body = item.Body;
        if (HitsRoad(layout, body)) return false;
        foreach (Item other in items)
        {
            if (main.HasValue && main.Value.Ground == other.Ground) continue;
            Rect area = other.Body;
            if (body.xMin < area.xMax + gap && body.xMax > area.xMin - gap && body.yMin < area.yMax + gap && body.yMax > area.yMin - gap) return false;
        }
        return true;
    }

    public static bool HitsRoad(StageMapLayout layout, Rect body)
    {
        for (float y = body.yMin; ; y = Mathf.Min(y + 20f, body.yMax))
        {
            float road = layout.RoadX(y);
            if (body.xMax > road - RoadHalf && body.xMin < road + RoadHalf) return true;
            if (y >= body.yMax) break;
        }
        for (int i = 0; i < layout.StageCount; i++)
        {
            Vector2 node = layout.NodePosition(i);
            if (body.yMin < node.y + NodeAbove && body.yMax > node.y - NodeBelow
                && body.xMax > node.x - NodeHalfWidth && body.xMin < node.x + NodeHalfWidth) return true;
        }
        return false;
    }

    private static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
}
