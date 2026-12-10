using System;
using NUnit.Framework;

// 업적의 한 판 조건식(Goals.xlsx '한 판 조건' 칸). 경계값은 정확히 만족 / 1 모자람으로 본다.
public class RunConditionTests
{
    private static Func<RunStats, bool> Parse(string text)
    {
        Assert.IsTrue(RunCondition.TryParse(text, out Func<RunStats, bool> check, out string error), error);
        return check;
    }

    [Test]
    public void 모든_항목_이름을_읽을_수_있다()
    {
        foreach (string name in RunCondition.FieldNames)
        {
            Assert.IsTrue(RunCondition.TryParse($"{name}>=0", out _, out string error), error);
            Assert.IsTrue(RunCondition.TryParse(name, out _, out error), error);
            Assert.IsTrue(RunCondition.TryParse($"!{name}", out _, out error), error);
        }
    }

    [Test]
    public void 크거나_같음은_목표값에서_참이고_하나_모자라면_거짓이다()
    {
        Func<RunStats, bool> check = Parse("처치>=10");
        Assert.IsTrue(check(new RunStats(0) { Kills = 10 }));
        Assert.IsFalse(check(new RunStats(0) { Kills = 9 }));
    }

    [Test]
    public void 스테이지는_1부터_세는_번호로_비교한다()
    {
        Func<RunStats, bool> check = Parse("스테이지>=15");
        Assert.IsTrue(check(new RunStats(14)));
        Assert.IsFalse(check(new RunStats(13)));
    }

    [TestCase("피격==0", 0, true)]
    [TestCase("피격==0", 1, false)]
    [TestCase("피격!=0", 1, true)]
    [TestCase("피격!=0", 0, false)]
    [TestCase("피격<2", 1, true)]
    [TestCase("피격<2", 2, false)]
    [TestCase("피격<=2", 2, true)]
    [TestCase("피격<=2", 3, false)]
    [TestCase("피격>2", 3, true)]
    [TestCase("피격>2", 2, false)]
    public void 비교_연산자(string text, int hits, bool expected)
    {
        Assert.AreEqual(expected, Parse(text)(new RunStats(0) { HitsTaken = hits }));
    }

    [Test]
    public void 쉼표로_나눈_항은_모두_만족해야_한다()
    {
        Func<RunStats, bool> check = Parse("스테이지>=15, 피격==0");
        Assert.IsTrue(check(new RunStats(14) { HitsTaken = 0 }));
        Assert.IsFalse(check(new RunStats(14) { HitsTaken = 1 }));
        Assert.IsFalse(check(new RunStats(13) { HitsTaken = 0 }));
    }

    [Test]
    public void 참거짓_항목은_이름만_쓰면_참이고_느낌표를_붙이면_거짓이다()
    {
        Assert.IsTrue(Parse("보스스테이지")(new RunStats(0) { IsBossStage = true }));
        Assert.IsFalse(Parse("보스스테이지")(new RunStats(0) { IsBossStage = false }));
        Assert.IsTrue(Parse("!첫클리어")(new RunStats(0) { FirstClear = false }));
        Assert.IsFalse(Parse("!첫클리어")(new RunStats(0) { FirstClear = true }));
    }

    [Test]
    public void 소수는_문화권과_상관없이_점으로_읽는다()
    {
        Func<RunStats, bool> check = Parse("시간<60.5");
        Assert.IsTrue(check(new RunStats(0) { Duration = 60.4f }));
        Assert.IsFalse(check(new RunStats(0) { Duration = 60.5f }));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase(" , ")]
    [TestCase("없는이름>=1")]
    [TestCase("처치>=abc")]
    [TestCase("처치>=10, 없는이름")]
    public void 잘못된_조건식은_오류_문구와_함께_거부한다(string text)
    {
        Assert.IsFalse(RunCondition.TryParse(text, out Func<RunStats, bool> check, out string error));
        Assert.IsNull(check);
        Assert.IsFalse(string.IsNullOrEmpty(error));
    }
}
