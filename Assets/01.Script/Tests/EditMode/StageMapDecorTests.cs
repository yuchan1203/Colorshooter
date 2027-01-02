using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 스테이지 지도 장식(GameDesign 5.2): 그림 목록에 빈 칸이 없고, 장식이 길·노드에 잘리지 않는 자리에 놓이는지.
public class StageMapDecorTests
{
    private static readonly Vector2[][] Sizes =
    {
        new[] { new Vector2(350f, 350f), new Vector2(220f, 310f) },
        new[] { new Vector2(190f, 120f) },
        new[] { new Vector2(84f, 90f), new Vector2(110f, 100f) }
    };

    private static List<StageMapDecorLayout.Item> Build(int seed) =>
        StageMapDecorLayout.Build(StageMapLayout.Default(CampaignProgress.TotalStages), -240f, 6400f, 0f, Sizes, seed);

    [Test]
    public void ArtSet_HasNoEmptySlot()
    {
        StageMapArtSet art = GameAssets.StageMapArt;
        Assert.IsNotNull(art, "GameAssets에 StageMapArtSet이 연결되지 않았다");
        foreach (StageMapArtSet.Region region in art.Regions)
        {
            for (int tier = 0; tier < StageMapDecorLayout.TierCount; tier++)
            {
                Assert.IsNotEmpty(region.Tier(tier), $"지역 {region.Theme}의 {tier}단계 그림");
                foreach (Sprite sprite in region.Tier(tier)) Assert.IsTrue(sprite != null, $"지역 {region.Theme}의 {tier}단계에 빈 칸");
            }
        }
    }

    [Test]
    public void ArtSet_CoversEveryThemeAndClouds()
    {
        StageMapArtSet art = GameAssets.StageMapArt;
        for (int theme = 0; theme < 5; theme++) Assert.IsNotNull(art.Find(theme), $"지역 {theme}의 그림 줄이 없다");
        Assert.IsNotEmpty(art.Clouds);
        foreach (Sprite sprite in art.Clouds) Assert.IsTrue(sprite != null, "구름 목록에 빈 칸");
        Assert.IsTrue(art.CloudEdge != null, "막을 덮은 구름의 가장자리 그림이 없다");
    }

    [Test]
    public void Decor_StaysOffRoadAndInsideRange([Values(1, 2, 3, 4, 5)] int seed)
    {
        StageMapLayout layout = StageMapLayout.Default(CampaignProgress.TotalStages);
        List<StageMapDecorLayout.Item> items = Build(seed);
        Assert.Greater(items.Count, 40);
        Assert.IsTrue(items.Exists(item => item.Tier == 0), "큰 장식이 하나도 놓이지 않았다");
        float previous = float.PositiveInfinity;
        foreach (StageMapDecorLayout.Item item in items)
        {
            Assert.IsFalse(StageMapDecorLayout.HitsRoad(layout, item.Body), $"길·노드와 겹침: {item.Ground}");
            Assert.That(item.Ground.y, Is.InRange(item.Tier == 2 ? -240f : -46f, 6400f));
            Assert.LessOrEqual(item.Ground.y, previous, "위쪽(먼 것)부터 그려야 한다");
            previous = item.Ground.y;
        }
    }

    [Test]
    public void Decor_IsSameForSameSeed()
    {
        List<StageMapDecorLayout.Item> a = Build(7);
        List<StageMapDecorLayout.Item> b = Build(7);
        Assert.AreEqual(a.Count, b.Count);
        for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].Ground, b[i].Ground);
    }
}
