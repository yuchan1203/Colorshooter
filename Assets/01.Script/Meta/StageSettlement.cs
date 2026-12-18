using System.Collections.Generic;
using UnityEngine;

// 스테이지가 끝났을 때(클리어 또는 게임오버) 판 결과를 한 번에 저장한다.
// 클리어면 캠페인 진행(클리어 표시·최고 점수·별)을 먼저 기록하고, 이어서 골드·통계·목표 달성을 반영한 뒤 마지막에 한 번 저장한다.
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
        public readonly List<GoalAchievement> NewGoals;
        // 클리어한 판의 별·최고 기록. 게임오버면 기본값(별 0)이다.
        public readonly StageResult Stage;
        // 이번 클리어로 새로 공개되는 막의 번호(0부터). 없으면 -1. 결과 팝업이 막 공개 연출을 띄울지 정한다(GameDesign 5.2).
        public readonly int RevealAct;

        public Result(GoldBreakdown gold, List<GoalAchievement> newGoals, StageResult stage, int revealAct = -1)
        {
            Gold = gold;
            NewGoals = newGoals;
            Stage = stage;
            RevealAct = revealAct;
        }
    }

    // 클리어. run은 판 기록(피격, 최대 콤보 등)을 다 채운 상태로 넘긴다. 클리어·별 정보는 여기서 채운다.
    public static Result SettleClear(RunStats run, int score, int comboGoal)
    {
        int stage = run.StageIndex;
        bool firstClear = !CampaignProgress.IsCleared(stage);
        // 클리어를 기록하기 전의 클리어 수로 계산해야 한다. 개발자 해금 중에는 가려진 막이 없으니 연출도 없다.
        int revealAct = CampaignProgress.DevUnlockAll ? -1 : CampaignProgress.ActToRevealOnClear(stage, CampaignProgress.ClearedCount);
        int previousStars = CampaignProgress.GetStars(stage);
        CampaignProgress.MarkCleared(stage);
        bool isNewBest = CampaignProgress.SubmitScore(stage, score);

        StageResult result = new StageResult(score, run.HitsTaken, run.MaxCombo, comboGoal,
            isNewBest, CampaignProgress.GetBestScore(stage));
        CampaignProgress.SubmitStars(stage, result.Stars);

        run.Cleared = true;
        run.FirstClear = firstClear;
        run.Stars = result.Stars;
        run.NewStars = Mathf.Max(0, result.Stars - previousStars);
        return Settle(run, result, revealAct);
    }

    // 게임오버. 캠페인 진행은 그대로 두고 처치 골드·통계·목표만 반영한다.
    public static Result SettleGameOver(RunStats run) => Settle(run, default);

    private static Result Settle(RunStats run, StageResult stage, int revealAct = -1)
    {
        GoldRewardConfig config = GoldRewardConfig.Instance;

        int kill = run.Kills * config.PerKill;
        int clear = run.Cleared ? config.ClearReward(run.StageIndex, run.FirstClear) : 0;
        int stars = run.Cleared ? run.NewStars * config.PerNewStar : 0;
        GoldBreakdown gold = new GoldBreakdown(kill, clear, stars, run.FirstClear);

        PlayerStats.Accumulate(run);
        CurrencyWallet.Add(gold.Total, save: false);
        List<GoalAchievement> newGoals = GoalTracker.Evaluate(run, save: false);
        CodexTracker.Record(run);
        MetaProfile.Save();   // 프로필과 함께 캠페인 진행도 디스크에 쓴다(SaveStore.Save)

        Debug.Log($"[Settlement] {run} gold={gold.Total} (kill {gold.Kill}, clear {gold.Clear}, stars {gold.Stars})" +
                  $" newGoals={string.Join(",", newGoals.ConvertAll(g => g.Step > 1 || g.Goal.IsRepeat ? $"{g.Goal.Id}#{g.Step}" : g.Goal.Id))}");
        return new Result(gold, newGoals, stage, revealAct);
    }
}
