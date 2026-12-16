using NUnit.Framework;

// HUD 체력 칸(GameDesign 7장 HUD): [방패 칸][하트 × 최대 체력], 카드 폭은 내용에 꼭 맞고 왼쪽 하트가 먼저 빈다.
// 칸이 한 줄(방패 + 하트 5)을 넘으면 아래로 줄이 늘어난다.
public class HudHealthTests
{
    [Test]
    public void 한_줄_카드는_방패와_하트에_꼭_맞는다([Values(1, 2, 3, 4, 5)] int max)
    {
        Assert.AreEqual(1, HudHealth.Rows(max));
        Assert.AreEqual(0f, HudHealth.ExtraHeight(max));
        float width = HudHealth.CardWidth(max);
        float half = HudHealth.HeartSize * 0.5f;
        // 맨 왼쪽(방패) 칸의 왼쪽 끝과 맨 오른쪽 하트의 오른쪽 끝이 카드 안쪽 여백에 닿는다.
        Assert.AreEqual(-(width - HudHealth.Padding), HudHealth.SlotX(0, max) - half, 0.001f);
        Assert.AreEqual(-HudHealth.Padding, HudHealth.SlotX(max, max) + half, 0.001f);
        for (int slot = 1; slot <= max; slot++)
        {
            Assert.AreEqual(HudHealth.HeartSize + HudHealth.Gap, HudHealth.SlotX(slot, max) - HudHealth.SlotX(slot - 1, max), 0.001f);
        }
    }

    [TestCase(5, 1)]
    [TestCase(6, 2)]
    [TestCase(11, 2)]
    [TestCase(12, 3)]
    [TestCase(29, 5)]
    public void 한_줄을_넘으면_줄이_늘어난다(int max, int rows)
    {
        Assert.AreEqual(rows, HudHealth.Rows(max));
        Assert.AreEqual((rows - 1) * (HudHealth.HeartSize + HudHealth.RowGap), HudHealth.ExtraHeight(max), 0.001f);
        // 마지막 칸이 마지막 줄에 있다.
        Assert.AreEqual(rows - 1, HudHealth.SlotRow(max));
    }

    [Test]
    public void 여러_줄이어도_카드_폭은_한_줄과_같고_다음_줄은_왼쪽부터_채운다()
    {
        int full = HudHealth.PerRow - 1;   // 방패 + 하트로 한 줄이 꽉 차는 최대 체력
        Assert.AreEqual(HudHealth.CardWidth(full), HudHealth.CardWidth(full + 1), 0.001f);
        Assert.AreEqual(HudHealth.CardWidth(full), HudHealth.CardWidth(full * 4), 0.001f);

        // 다음 줄의 첫 하트는 첫 줄의 방패 칸 바로 아래다.
        int next = HudHealth.PerRow;
        Assert.AreEqual(1, HudHealth.SlotRow(next));
        Assert.AreEqual(HudHealth.SlotX(0, full + 1), HudHealth.SlotX(next, full + 1), 0.001f);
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
