using NUnit.Framework;

// 막 공개(GameDesign 5.2)의 순수 규칙. 저장소를 쓰는 부분(SeenActs·MarkActsSeen)은 시험하지 않는다.
public class ActRevealTests
{
    [TestCase(0, 1)]
    [TestCase(9, 1)]
    [TestCase(10, 2)]
    [TestCase(19, 2)]
    [TestCase(20, 3)]
    [TestCase(30, 4)]
    [TestCase(40, 5)]
    [TestCase(49, 5)]
    [TestCase(50, 5)]
    public void 클리어_수로_공개된_막_수를_센다(int cleared, int acts)
    {
        Assert.AreEqual(acts, CampaignProgress.ActsRevealedBy(cleared));
    }

    [Test]
    public void 막은_다섯이다()
    {
        Assert.AreEqual(5, CampaignProgress.TotalActs);
    }

    // stageIndex는 0부터라 10번 스테이지는 9다.
    [TestCase(9, 9, 1)]     // 10번을 처음 깸 → 2막(인덱스 1)
    [TestCase(19, 19, 2)]
    [TestCase(29, 29, 3)]
    [TestCase(39, 39, 4)]
    public void 막_보스를_처음_깨면_다음_막이_공개된다(int stageIndex, int clearedBefore, int act)
    {
        Assert.AreEqual(act, CampaignProgress.ActToRevealOnClear(stageIndex, clearedBefore));
    }

    [Test]
    public void 마지막_막_보스는_공개할_막이_없다()
    {
        Assert.AreEqual(-1, CampaignProgress.ActToRevealOnClear(49, 49));
    }

    [TestCase(8, 8)]    // 막 보스 바로 앞 스테이지
    [TestCase(4, 4)]    // 중간 보스
    [TestCase(10, 10)]  // 새 막의 첫 스테이지
    public void 막_보스가_아니면_공개하지_않는다(int stageIndex, int clearedBefore)
    {
        Assert.AreEqual(-1, CampaignProgress.ActToRevealOnClear(stageIndex, clearedBefore));
    }

    [TestCase(9, 10)]
    [TestCase(9, 25)]
    [TestCase(19, 20)]
    public void 다시_깬_판은_공개하지_않는다(int stageIndex, int clearedBefore)
    {
        Assert.AreEqual(-1, CampaignProgress.ActToRevealOnClear(stageIndex, clearedBefore));
    }

    [Test]
    public void 해금으로_건너뛰어_깨면_가장_뒤_막_하나만_돌려준다()
    {
        // 클리어 수 5에서 개발자 전체 해금으로 20번을 깨면 2막·3막이 함께 열린다 → 3막(인덱스 2)
        Assert.AreEqual(2, CampaignProgress.ActToRevealOnClear(19, 5));
    }

    [TestCase(0, 1)]
    [TestCase(4, 5)]
    [TestCase(5, 1)]   // 그림이 있는 막보다 많으면 처음 막 그림부터 되풀이한다
    [TestCase(9, 5)]
    public void 막이_그림보다_많으면_배경이_되풀이된다(int act, int art)
    {
        Assert.AreEqual(art, StageBackground.ArtActFor(act));
    }

    [Test]
    public void 막과_스테이지_번호_계산이_맞다()
    {
        Assert.AreEqual(0, CampaignProgress.ActOfStage(0));
        Assert.AreEqual(0, CampaignProgress.ActOfStage(9));
        Assert.AreEqual(1, CampaignProgress.ActOfStage(10));
        Assert.AreEqual(4, CampaignProgress.ActOfStage(49));
        Assert.AreEqual(10, CampaignProgress.FirstStageOfAct(1));
        Assert.AreEqual(40, CampaignProgress.FirstStageOfAct(4));
    }
}
