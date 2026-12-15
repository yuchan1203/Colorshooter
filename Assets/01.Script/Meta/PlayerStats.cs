using UnityEngine;

// 누적 통계. 값은 MetaProfile에 저장된다.
public static class PlayerStats
{
    public static StatsData Data => MetaProfile.Data.Stats;

    public static int TotalStars
    {
        get
        {
            int total = 0;
            for (int i = 0; i < CampaignProgress.TotalStages; i++) total += CampaignProgress.GetStars(i);
            return total;
        }
    }

    public static int TotalBestScore
    {
        get
        {
            int total = 0;
            for (int i = 0; i < CampaignProgress.TotalStages; i++) total += CampaignProgress.GetBestScore(i);
            return total;
        }
    }

    // 저장은 호출한 쪽(StageSettlement)이 한 번에 한다.
    public static void Accumulate(RunStats run)
    {
        StatsData s = Data;
        s.GamesPlayed++;
        if (run.Cleared)
        {
            s.GamesCleared++;
            s.StarsEarned += run.Stars;
            if (run.NoHit) s.NoHitClears++;
            s.ClearStreak++;
            s.BestClearStreak = Mathf.Max(s.BestClearStreak, s.ClearStreak);
        }
        else
        {
            s.GameOvers++;
            s.ClearStreak = 0;
        }

        s.EnsureKillsByKind();
        for (int i = 0; i < run.KillsByKind.Length && i < s.KillsByKind.Length; i++) s.KillsByKind[i] += run.KillsByKind[i];

        s.TotalKills += run.Kills;
        s.MaxCombo = Mathf.Max(s.MaxCombo, run.MaxCombo);
        s.BulletsCancelled += run.BulletsCancelled;
        s.MixedShots += run.MixedShots;
        s.ItemsCollected += run.ItemsCollected;
        s.PlayTimeSeconds += run.Duration;
    }
}
