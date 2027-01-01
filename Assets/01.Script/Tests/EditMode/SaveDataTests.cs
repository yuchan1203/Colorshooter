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
        Assert.AreEqual(MetaProfile.CurrentVersion, data.Version);
        Assert.AreEqual(120 + 3000, data.Gold, "최대 체력 LV.2를 옛 가격으로 산 차액을 돌려받는다.");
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
        Assert.IsNotNull(data.Codex);
    }

    // 옛 고정 가격으로 낸 골드 − 새 가격 누적
    [TestCase(UpgradeType.DropChance, 5, 1250)]
    [TestCase(UpgradeType.DropChance, 10, 0)]
    [TestCase(UpgradeType.MaxHealth, 2, 3000)]
    [TestCase(UpgradeType.MaxHealth, 4, 0)]
    [TestCase(UpgradeType.MoveSpeed, 1, 400)]
    [TestCase(UpgradeType.ItemDuration, 5, 0)]
    [TestCase(UpgradeType.StartShield, 1, 0)]
    public void 옛_가격으로_더_낸_골드를_한_번_돌려준다(UpgradeType type, int level, int refund)
    {
        string json = "{\"Version\":2,\"Gold\":10,\"GoldEarnedTotal\":9000," +
                      $"\"Upgrades\":[{{\"Type\":{(int)type},\"Level\":{level}}}]}}";

        ProfileData data = MetaProfile.Parse(json, NoRetired, out _);

        Assert.AreEqual(MetaProfile.CurrentVersion, data.Version);
        Assert.AreEqual(10 + refund, data.Gold);
        Assert.AreEqual(9000, data.GoldEarnedTotal, "누적 획득 골드는 그대로다.");
        Assert.AreEqual(level, data.Upgrades[0].Level);

        ProfileData again = MetaProfile.Parse(JsonUtility.ToJson(data), NoRetired, out _);
        Assert.AreEqual(data.Gold, again.Gold, "다시 읽어도 또 주지 않는다.");
    }

    [Test]
    public void 도감_칸이_없는_옛_저장은_도감이_빈_목록이다()
    {
        ProfileData data = MetaProfile.Parse("{\"Version\":2,\"Stats\":{\"GamesPlayed\":5,\"KillsByKind\":[7,3]}}", NoRetired, out bool corrupt);

        Assert.IsFalse(corrupt);
        Assert.IsNotNull(data.Codex);
        Assert.IsEmpty(data.Codex);
        Assert.AreEqual(7, data.Stats.KillsByKind[0], "옛 처치 통계는 그대로 읽는다");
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

    // ---- 버전 2: 반복 퀘스트로 교체 ----

    private static GoalRecord Find(ProfileData data, string id) => data.Goals.Find(g => g.Id == id);

    [Test]
    public void 버전_1_저장은_지금_기록을_받은_값으로_넣어_다음_단계부터_시작한다()
    {
        const string json = "{\"Version\":1,\"Gold\":50,\"GoldEarnedTotal\":200," +
                            "\"Stats\":{\"GamesPlayed\":12,\"GamesCleared\":7,\"NoHitClears\":3,\"TotalKills\":1020," +
                            "\"BulletsCancelled\":40,\"ItemsCollected\":9,\"StarsEarned\":0}}";

        ProfileData data = MetaProfile.Parse(json, NoRetired, out _);

        Assert.AreEqual(MetaProfile.CurrentVersion, data.Version);
        Assert.AreEqual(1020, Find(data, "Q24").ClaimedValue);   // 나누지 않고 그대로: 받은 단계 20, 지금 단계 21
        Assert.AreEqual(1020, Find(data, "Q24").SeenValue);
        Assert.AreEqual(12, Find(data, "Q21").ClaimedValue);
        Assert.AreEqual(7, Find(data, "Q22").ClaimedValue);
        Assert.AreEqual(3, Find(data, "Q23").ClaimedValue);
        Assert.AreEqual(40, Find(data, "Q25").ClaimedValue);
        Assert.AreEqual(9, Find(data, "Q27").ClaimedValue);
        Assert.IsNull(Find(data, "Q26"), "별 획득은 새로 세는 값이라 기록을 만들지 않는다.");
        Assert.AreEqual(50, data.Gold, "받을 것이 없으면 골드는 그대로다.");
        Assert.AreEqual(200, data.GoldEarnedTotal);
    }

    [Test]
    public void 값이_0인_통계는_반복_퀘스트_기록을_만들지_않는다()
    {
        ProfileData data = MetaProfile.Parse("{\"Version\":1}", NoRetired, out _);

        foreach (string id in new[] { "Q21", "Q22", "Q23", "Q24", "Q25", "Q26", "Q27" }) Assert.IsNull(Find(data, id), id);
    }

    [Test]
    public void 달성하고_받지_않은_옛_퀘스트는_보상을_한_번_주고_받음으로_바꾼다()
    {
        const string json = "{\"Version\":1,\"Gold\":10,\"GoldEarnedTotal\":100," +
                            "\"Goals\":[{\"Id\":\"Q01\",\"State\":1},{\"Id\":\"Q20\",\"State\":1}," +
                            "{\"Id\":\"Q02\",\"State\":2},{\"Id\":\"Q03\",\"State\":0},{\"Id\":\"A08\",\"State\":1}]}";

        ProfileData data = MetaProfile.Parse(json, NoRetired, out _);

        Assert.AreEqual(10 + 30 + 1000, data.Gold);
        Assert.AreEqual(100 + 30 + 1000, data.GoldEarnedTotal);
        Assert.AreEqual(2, Find(data, "Q01").State);
        Assert.AreEqual(2, Find(data, "Q20").State);
        Assert.AreEqual(2, Find(data, "Q02").State, "이미 받은 것은 지급하지 않는다.");
        Assert.AreEqual(0, Find(data, "Q03").State, "진행 중인 것은 지급하지 않는다.");
        Assert.AreEqual(1, Find(data, "A08").State, "업적은 건드리지 않는다.");

        // 변환한 저장을 다시 읽어도 골드가 또 늘지 않는다.
        ProfileData again = MetaProfile.Parse(JsonUtility.ToJson(data), NoRetired, out _);
        Assert.AreEqual(data.Gold, again.Gold);
        Assert.AreEqual(data.GoldEarnedTotal, again.GoldEarnedTotal);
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
            // 코드 기본값: 첫 클리어 40 + 10 × 번호, 다시 클리어 10 + 2 × 번호. 스테이지 번호는 1부터: 인덱스 2 → 3번
            Assert.AreEqual(40 + 10 * 3, config.ClearReward(2, true));
            Assert.AreEqual(10 + 2 * 3, config.ClearReward(2, false));
        }
        finally
        {
            Object.DestroyImmediate(config);
        }
    }
}
