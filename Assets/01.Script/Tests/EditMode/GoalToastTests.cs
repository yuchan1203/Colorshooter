using System.Collections.Generic;
using NUnit.Framework;

// 결과 화면 알림 문구. 업적과 퀘스트 단계를 합해 5개 이상이면 한 줄로 합친다. 화면 없이 문구 목록만 본다.
public class GoalToastTests
{
    private static GoalAchievement Quest(int step) => new GoalAchievement(new GoalDefinition
    {
        Id = "Q99", Kind = GoalKind.Quest, Title = "누적 처치", Description = "적 처치 {0}마리",
        Condition = GoalConditionType.Repeat, Target = 50
    }, step);

    private static GoalAchievement Achievement() => new GoalAchievement(new GoalDefinition
    {
        Id = "A99", Kind = GoalKind.Achievement, Title = "콤보 장인", Description = "한 판 최대 콤보 10", Condition = GoalConditionType.Run
    }, 1);

    private static List<GoalAchievement> Make(int achievements, int quests)
    {
        List<GoalAchievement> list = new List<GoalAchievement>();
        for (int i = 0; i < quests; i++) list.Add(Quest(i + 1));
        for (int i = 0; i < achievements; i++) list.Add(Achievement());
        return list;
    }

    [Test]
    public void 네_개까지는_하나씩_업적을_먼저_띄운다()
    {
        List<(string Message, GoalKind Kind)> messages = GoalToastQueue.BuildMessages(Make(1, 3));

        Assert.AreEqual(4, messages.Count);
        Assert.AreEqual(GoalKind.Achievement, messages[0].Kind);
        Assert.AreEqual("업적  콤보 장인 달성!", messages[0].Message);
        Assert.AreEqual("퀘스트  누적 처치 1 완료!", messages[1].Message);
        Assert.AreEqual("퀘스트  누적 처치 3 완료!", messages[3].Message);
    }

    [Test]
    public void 다섯_개_이상이면_한_줄로_합친다()
    {
        List<(string Message, GoalKind Kind)> messages = GoalToastQueue.BuildMessages(Make(1, 4));

        Assert.AreEqual(1, messages.Count);
        Assert.AreEqual("업적 1개, 퀘스트 4개 달성!", messages[0].Message);
        Assert.AreEqual(GoalKind.Achievement, messages[0].Kind, "업적이 하나라도 있으면 업적 소리");
    }

    [Test]
    public void 업적이_없으면_합친_문구에서_업적을_뺀다()
    {
        List<(string Message, GoalKind Kind)> messages = GoalToastQueue.BuildMessages(Make(0, 5));

        Assert.AreEqual(1, messages.Count);
        Assert.AreEqual("퀘스트 5개 달성!", messages[0].Message);
        Assert.AreEqual(GoalKind.Quest, messages[0].Kind);
    }

    [Test]
    public void 퀘스트가_없으면_합친_문구에서_퀘스트를_뺀다()
    {
        List<(string Message, GoalKind Kind)> messages = GoalToastQueue.BuildMessages(Make(5, 0));

        Assert.AreEqual("업적 5개 달성!", messages[0].Message);
    }

    [Test]
    public void 없으면_알림이_없다()
    {
        Assert.IsEmpty(GoalToastQueue.BuildMessages(null));
        Assert.IsEmpty(GoalToastQueue.BuildMessages(new List<GoalAchievement>()));
    }
}
