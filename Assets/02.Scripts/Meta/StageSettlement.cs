using System.Collections.Generic;

// 스테이지가 끝났을 때(클리어 또는 게임오버) 골드·통계·목표 달성을 한 번에 반영한다.
public static class StageSettlement
{
    public readonly struct GoldBreakdown
    {
        public readonly int Kill;
        public readonly int Clear;
        public readonly int Stars;
        public readonly bool FirstClear;

        public GoldBreakdown(int kill, int clear, int stars, bool firstClear)
        {
            Kill = kill;
            Clear = clear;
            Stars = stars;
            FirstClear = firstClear;
        }

        public int Total => Kill + Clear + Stars;
    }

    public readonly struct Result
    {
        public readonly GoldBreakdown Gold;
        // 이번 판으로 새로 달성한 퀘스트·업적 (결과 화면 알림용)
        public readonly List<GoalDefinition> NewGoals;

        public Result(GoldBreakdown gold, List<GoalDefinition> newGoals)
        {
            Gold = gold;
            NewGoals = newGoals;
        }
    }

    // run의 Cleared, FirstClear, Stars, NewStars는 호출 전에 채워 둔다.
    public static Result Settle(RunStats run)
    {
        GoldRewardConfig config = GoldRewardConfig.Instance;

        int kill = run.Kills * config.PerKill;
        int clear = run.Cleared ? config.ClearReward(run.StageIndex, run.FirstClear) : 0;
        int stars = run.Cleared ? run.NewStars * config.PerNewStar : 0;
        GoldBreakdown gold = new GoldBreakdown(kill, clear, stars, run.FirstClear);

        PlayerStats.Accumulate(run);
        CurrencyWallet.Add(gold.Total, $"stage {run.StageIndex + 1}", save: false);
        List<GoalDefinition> newGoals = GoalTracker.Evaluate(run, save: false);
        MetaProfile.Save();
        return new Result(gold, newGoals);
    }
}
