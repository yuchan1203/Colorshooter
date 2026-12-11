using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

// 저장 데이터 읽기(프로필 JSON 변환·옛 저장·깨진 저장)와 정산 계산(별, 클리어 골드). 저장(PlayerPrefs)은 쓰지 않는다.
public class SaveDataTests
{
    private static readonly List<GoalRetired> NoRetired = new List<GoalRetired>();

    // ---- 프로필 읽기 ----

    [Test]
    public void 빈_저장은_지금_버전의_새_프로필이다()
    {
        ProfileData data = MetaProfile.Parse(string.Empty, NoRetired, out bool corrupt);

        Assert.IsFalse(corrupt);
        Assert.AreEqual(MetaProfile.CurrentVersion, data.Version);
        Assert.AreEqual(0, data.Gold);
        Assert.IsNotNull(data.Goals);
        Assert.IsNotNull(data.Upgrades);
        Assert.AreEqual(RunStats.EnemyKindCount, data.Stats.KillsByKind.Length);
    }

    [Test]
    public void 버전_칸이_없는_옛_저장을_첫_버전으로_읽는다()
    {
        const string json = "{\"Gold\":120,\"GoldEarnedTotal\":300," +
                            "\"Stats\":{\"GamesPlayed\":5,\"KillsByKind\":[7,3]}," +
                            "\"Goals\":[{\"Id\":\"Q01\",\"State\":2}]," +
                            "\"Upgrades\":[{\"Type\":1,\"Level\":2}]}";

        ProfileData data = MetaProfile.Parse(json, NoRetired, out bool corrupt);

        Assert.IsFalse(corrupt);
        Assert.AreEqual(1, data.Version);
        Assert.AreEqual(120, data.Gold);
        Assert.AreEqual(300, data.GoldEarnedTotal);
        Assert.AreEqual(5, data.Stats.GamesPlayed);
        Assert.AreEqual("Q01", data.Goals[0].Id);
        Assert.AreEqual(2, data.Goals[0].State);
        Assert.AreEqual(2, data.Upgrades[0].Level);
        // 적 종류가 늘어도 앞의 값은 그대로 두고 길이만 맞춘다.
        Assert.AreEqual(RunStats.EnemyKindCount, data.Stats.KillsByKind.Length);
        Assert.AreEqual(7, data.Stats.KillsByKind[0]);
        Assert.AreEqual(3, data.Stats.KillsByKind[1]);
        Assert.AreEqual(0, data.Stats.KillsByKind[2]);
    }

    [Test]
    public void 저장하고_다시_읽으면_같다()
    {
        ProfileData data = MetaProfile.Parse(null, NoRetired, out _);
        data.Gold = 42;
        data.Stats.TotalKills = 9;
        data.Goals.Add(new GoalRecord { Id = "A01", State = 1 });

        ProfileData again = MetaProfile.Parse(JsonUtility.ToJson(data), NoRetired, out bool corrupt);

        Assert.IsFalse(corrupt);
        Assert.AreEqual(JsonUtility.ToJson(data), JsonUtility.ToJson(again));
    }

    [TestCase("{\"Gold\":12")]
    [TestCase("not json")]
    [TestCase("[]")]
    public void 읽지_못한_저장은_깨짐으로_알리고_새로_시작한다(string json)
    {
        ProfileData data = MetaProfile.Parse(json, NoRetired, out bool corrupt);

        Assert.IsTrue(corrupt, json);
        Assert.AreEqual(0, data.Gold);
        Assert.AreEqual(MetaProfile.CurrentVersion, data.Version);
    }

    [Test]
    public void 빠진_목록은_빈_목록으로_채운다()
    {
        ProfileData data = MetaProfile.Parse("{\"Gold\":5}", NoRetired, out bool corrupt);

        Assert.IsFalse(corrupt);
        Assert.AreEqual(5, data.Gold);
        Assert.IsNotNull(data.Stats);
        Assert.IsNotNull(data.Goals);
        Assert.IsNotNull(data.Upgrades);
    }

    // ---- 옮긴 목표 Id ----

    private static List<GoalRetired> Retired(params (string id, string to)[] items)
    {
        List<GoalRetired> list = new List<GoalRetired>();
        foreach ((string id, string to) in items) list.Add(new GoalRetired { Id = id, To = to });
        return list;
    }

    [Test]
    public void 옮긴_Id의_상태가_새_Id로_넘어간다()
    {
        List<GoalRecord> goals = new List<GoalRecord> { new GoalRecord { Id = "OLD", State = 2 } };

        MetaProfile.MoveRetiredGoals(goals, Retired(("OLD", "NEW")));

        Assert.AreEqual(1, goals.Count);
        Assert.AreEqual("NEW", goals[0].Id);
        Assert.AreEqual(2, goals[0].State);
    }

    [Test]
    public void 새_Id에도_상태가_있으면_더_나아간_상태를_남긴다()
    {
        List<GoalRecord> goals = new List<GoalRecord>
        {
            new GoalRecord { Id = "OLD", State = 2 },
            new GoalRecord { Id = "NEW", State = 1 },
        };

        MetaProfile.MoveRetiredGoals(goals, Retired(("OLD", "NEW")));

        Assert.AreEqual(1, goals.Count);
        Assert.AreEqual("NEW", goals[0].Id);
        Assert.AreEqual(2, goals[0].State);
    }

    [Test]
    public void 옮길_곳이_없는_폐기_Id는_그대로_둔다()
    {
        List<GoalRecord> goals = new List<GoalRecord> { new GoalRecord { Id = "GONE", State = 1 } };

        MetaProfile.MoveRetiredGoals(goals, Retired(("GONE", "")));

        Assert.AreEqual("GONE", goals[0].Id);
    }

    [Test]
    public void 프로필을_읽을_때_옮긴_Id를_넘긴다()
    {
        const string json = "{\"Goals\":[{\"Id\":\"OLD\",\"State\":1}]}";

        ProfileData data = MetaProfile.Parse(json, Retired(("OLD", "NEW")), out _);

        Assert.AreEqual("NEW", data.Goals[0].Id);
    }

    // ---- 적 종류별 처치 배열 ----

    [Test]
    public void 처치_배열이_없거나_짧으면_길이를_맞춘다()
    {
        StatsData missing = new StatsData { KillsByKind = null };
        missing.EnsureKillsByKind();
        Assert.AreEqual(RunStats.EnemyKindCount, missing.KillsByKind.Length);

        StatsData shorter = new StatsData { KillsByKind = new[] { 4 } };
        shorter.EnsureKillsByKind();
        Assert.AreEqual(RunStats.EnemyKindCount, shorter.KillsByKind.Length);
        Assert.AreEqual(4, shorter.KillsByKind[0]);
    }

    // ---- 별 ----

    [TestCase(0, 10, 10, 3)]
    [TestCase(0, 9, 10, 2)]
    [TestCase(1, 99, 10, 1)]
    [TestCase(3, 0, 0, 1)]
    public void 별은_클리어_무피격_콤보_목표로_정한다(int hits, int maxCombo, int comboGoal, int stars)
    {
        StageResult result = new StageResult(1000, hits, maxCombo, comboGoal, false, 1000);
        Assert.AreEqual(stars, result.Stars);
    }

    // ---- 클리어 골드 ----

    [Test]
    public void 클리어_골드는_첫_클리어와_다시_클리어가_다르다()
    {
        GoldRewardConfig config = ScriptableObject.CreateInstance<GoldRewardConfig>();
        try
        {
            config.FirstClearBase = 40;
            config.FirstClearPerStage = 10;
            config.ReplayClearBase = 10;
            config.ReplayClearPerStage = 2;

            // 스테이지 번호는 1부터: 인덱스 2 → 3번
            Assert.AreEqual(40 + 10 * 3, config.ClearReward(2, true));
            Assert.AreEqual(10 + 2 * 3, config.ClearReward(2, false));
        }
        finally
        {
            Object.DestroyImmediate(config);
        }
    }
}
