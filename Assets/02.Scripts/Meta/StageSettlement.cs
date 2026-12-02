using System.Collections.Generic;

// 스테이지가 끝났을 때(클리어 또는 게임오버) 골드와 통계를 한 번에 반영한다.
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

        // 결과 화면 한 줄. 예: "+128 G (처치 38 · 첫 클리어 90)". 받은 골드가 없으면 빈 문자열.
        public string Summary
        {
            get
            {
                if (Total <= 0) return string.Empty;

                List<string> parts = new List<string>();
                if (Kill > 0) parts.Add($"처치 {Kill}");
                if (Clear > 0) parts.Add($"{(FirstClear ? "첫 클리어" : "클리어")} {Clear}");
                if (Stars > 0) parts.Add($"별 {Stars}");
                string detail = parts.Count > 1 ? $" <size=70%>({string.Join(" · ", parts)})</size>" : string.Empty;
                return $"<color=#FFD54A>+{Total:N0} G</color>{detail}";
            }
        }
    }

    // run의 Cleared, FirstClear, Stars, NewStars는 호출 전에 채워 둔다.
    public static GoldBreakdown Settle(RunStats run)
    {
        GoldRewardConfig config = GoldRewardConfig.Instance;

        int kill = run.Kills * config.PerKill;
        int clear = run.Cleared ? config.ClearReward(run.StageIndex, run.FirstClear) : 0;
        int stars = run.Cleared ? run.NewStars * config.PerNewStar : 0;
        GoldBreakdown gold = new GoldBreakdown(kill, clear, stars, run.FirstClear);

        PlayerStats.Accumulate(run);
        CurrencyWallet.Add(gold.Total, $"stage {run.StageIndex + 1}", save: false);
        MetaProfile.Save();
        return gold;
    }
}
