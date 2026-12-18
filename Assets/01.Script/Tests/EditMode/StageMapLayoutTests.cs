using NUnit.Framework;

// 막 공개 덮개의 좌표(GameDesign 5.2)
public class StageMapLayoutTests
{
    private static StageMapLayout Layout() => new StageMapLayout(CampaignProgress.TotalStages, 260f, 300f, 300f, 420f, 150f);

    [Test]
    public void 모든_막이_공개되면_덮개가_없고_지도_전체가_스크롤된다()
    {
        StageMapLayout layout = Layout();
        Assert.IsFalse(layout.HasCover(CampaignProgress.TotalActs));
        Assert.AreEqual(layout.ContentHeight, layout.VisibleHeight(CampaignProgress.TotalActs));
    }

    [Test]
    public void 덮개_선은_공개된_막_보스_위이고_다음_막_첫_노드_아래다()
    {
        StageMapLayout layout = Layout();
        for (int acts = 1; acts < CampaignProgress.TotalActs; acts++)
        {
            Assert.IsTrue(layout.HasCover(acts), $"{acts}막 공개");
            int boss = acts * CampaignProgress.StagesPerAct - 1;
            float cut = layout.CoverY(acts);
            Assert.Greater(cut, layout.NodeY(boss), $"{acts}막 보스 노드는 덮개 선 아래(보임)");
            Assert.Less(cut, layout.NodeY(boss + 1) - layout.NodeSize * 0.5f + 1f, $"{acts}막 다음 노드는 덮개 선 위(가림)");
        }
    }

    [Test]
    public void 지도는_구름_띠_위에서_끝나고_공개될수록_길어진다()
    {
        StageMapLayout layout = Layout();
        float last = 0f;
        for (int acts = 1; acts < CampaignProgress.TotalActs; acts++)
        {
            float height = layout.VisibleHeight(acts);
            Assert.AreEqual(layout.CoverY(acts) + StageMapLayout.CloudBand, height, 0.01f);
            Assert.Greater(height, last);
            Assert.Less(height, layout.ContentHeight);
            last = height;
        }
    }
}
