using NUnit.Framework;

// HUD 체력 칸(GameDesign 7장 HUD): [방패 칸][하트 × 최대 체력], 카드 폭은 내용에 꼭 맞고 왼쪽 하트가 먼저 빈다.
public class HudHealthTests
{
    [Test]
    public void 카드는_방패와_하트에_꼭_맞는다([Values(1, 2, 3, 4, 5, 6)] int max)
    {
        float scale = HudHealth.SlotScale(max);
        float width = HudHealth.CardWidth(max);
        float half = HudHealth.HeartSize * scale * 0.5f;
        float padding = HudHealth.Padding * scale;
        // 맨 왼쪽(방패) 칸의 왼쪽 끝과 맨 오른쪽 하트의 오른쪽 끝이 카드 안쪽 여백에 닿는다.
        Assert.AreEqual(-(width - padding), HudHealth.SlotX(0, max) - half, 0.001f);
        Assert.AreEqual(-padding, HudHealth.SlotX(max, max) + half, 0.001f);
        for (int slot = 1; slot <= max; slot++)
        {
            Assert.AreEqual((HudHealth.HeartSize + HudHealth.Gap) * scale, HudHealth.SlotX(slot, max) - HudHealth.SlotX(slot - 1, max), 0.001f);
        }
    }

    [Test]
    public void 하트가_늘어도_카드는_5칸_폭을_넘지_않는다()
    {
        // 구급상자로 최대 체력이 6이 되어도 카드가 왼쪽의 일시정지 버튼에 닿지 않는다.
        Assert.AreEqual(1f, HudHealth.SlotScale(HudHealth.FullSizeMax));
        Assert.Less(HudHealth.SlotScale(6), 1f);
        Assert.AreEqual(HudHealth.CardWidth(HudHealth.FullSizeMax), HudHealth.CardWidth(6), 0.001f);
    }

    [Test]
    public void 왼쪽_하트가_먼저_빈다()
    {
        // 최대 3·현재 2 = ◇♡♥♥
        Assert.IsFalse(HudHealth.HeartFull(0, 3, 2));
        Assert.IsTrue(HudHealth.HeartFull(1, 3, 2));
        Assert.IsTrue(HudHealth.HeartFull(2, 3, 2));
        // 최대 1·현재 1 = ◆♥
        Assert.IsTrue(HudHealth.HeartFull(0, 1, 1));
        Assert.IsFalse(HudHealth.HeartFull(0, 1, 0));
    }
}
