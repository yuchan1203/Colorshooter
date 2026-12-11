using System;
using System.Collections.Generic;
using UnityEngine;

// 퀘스트·업적 판정과 보상 받기. 상태는 MetaProfile에 저장된다.
// 판정 시점: 판 정산 직후(StageSettlement), 메인 화면 진입 시(MainSceneUI).
public static class GoalTracker
{
    // 달성 또는 받기로 상태가 바뀌었을 때. 빨간 점과 목록 팝업이 구독한다.
    public static event Action Changed;

    public static GoalState GetState(string id)
    {
        GoalRecord record = FindRecord(id);
        return record != null ? (GoalState)record.State : GoalState.InProgress;
    }

    // 진행 중인 목표를 평가해 조건을 만족한 것을 달성으로 바꾸고, 이번에 새로 달성한 목록을 돌려준다.
    // run이 있으면(클리어한 판) Run 조건도 평가한다. 저장은 호출한 쪽이 save로 정한다.
    public static List<GoalDefinition> Evaluate(RunStats run = null, bool save = true)
    {
        List<GoalDefinition> achieved = new List<GoalDefinition>();
        foreach (GoalDefinition goal in GoalCatalog.All)
        {
            if (GetState(goal.Id) != GoalState.InProgress) continue;
            if (!IsMet(goal, run)) continue;

            SetState(goal.Id, GoalState.Achieved);
            achieved.Add(goal);
        }

        if (achieved.Count > 0)
        {
            if (save) MetaProfile.Save();
            Changed?.Invoke();
        }
        return achieved;
    }

    // (현재, 목표). 현재 값은 목표를 넘지 않게 자른다. 달성·받음 상태면 꽉 찬 값으로 본다.
    public static (int current, int target) GetProgress(GoalDefinition goal)
    {
        int target = goal.Condition switch
        {
            GoalConditionType.Run => 1,
            GoalConditionType.KillsByKind => Mathf.Max(1, KindProgress(goal.KindTargets, null).total),
            _ => Mathf.Max(1, goal.Target)
        };
        if (GetState(goal.Id) != GoalState.InProgress) return (target, target);

        int current = goal.Condition switch
        {
            GoalConditionType.Stat => ReadStat(goal.Stat),
            GoalConditionType.KillsByKind => CountKindsDone(goal),
            _ => 0
        };
        return (Mathf.Clamp(current, 0, target), target);
    }

    public static bool HasClaimable(GoalKind kind)
    {
        foreach (GoalDefinition goal in GoalCatalog.All)
        {
            if (goal.Kind == kind && GetState(goal.Id) == GoalState.Achieved) return true;
        }
        return false;
    }

    public static int CountClaimable(GoalKind kind)
    {
        int count = 0;
        foreach (GoalDefinition goal in GoalCatalog.All)
        {
            if (goal.Kind == kind && GetState(goal.Id) == GoalState.Achieved) count++;
        }
        return count;
    }

    // 받기 가능한 목표의 보상을 지급한다. 받았으면 true.
    public static bool Claim(string id)
    {
        GoalDefinition goal = GoalCatalog.Find(id);
        if (goal == null || GetState(id) != GoalState.Achieved) return false;

        SetState(id, GoalState.Claimed);
        CurrencyWallet.Add(goal.Reward, $"goal {id}", save: false);
        MetaProfile.Save();
        Changed?.Invoke();
        return true;
    }

    // 한 종류의 받기 가능한 목표를 모두 받는다. 받은 골드 합계를 돌려준다.
    public static int ClaimAll(GoalKind kind)
    {
        int total = 0;
        int claimed = 0;
        foreach (GoalDefinition goal in GoalCatalog.All)
        {
            if (goal.Kind != kind || GetState(goal.Id) != GoalState.Achieved) continue;
            SetState(goal.Id, GoalState.Claimed);
            total += goal.Reward;
            claimed++;
        }

        // 보상이 0인 목표만 받아도 받음 상태는 저장한다.
        if (claimed == 0) return 0;

        // 골드 표시 연출이 한 번만 돌도록 합계로 지급한다.
        CurrencyWallet.Add(total, $"goals {kind}", save: false);
        MetaProfile.Save();
        Changed?.Invoke();
        return total;
    }

    private static bool IsMet(GoalDefinition goal, RunStats run)
    {
        switch (goal.Condition)
        {
            case GoalConditionType.Stat:
                return ReadStat(goal.Stat) >= goal.Target;
            case GoalConditionType.Run:
                // 한 판 조건은 클리어한 판에서만 판정한다.
                return run != null && run.Cleared && goal.RunCheck != null && goal.RunCheck(run);
            case GoalConditionType.KillsByKind:
                return goal.KindTargets != null && CountKindsDone(goal) >= KindProgress(goal.KindTargets, null).total;
            default:
                return false;
        }
    }

    private static int ReadStat(StatKey key)
    {
        StatsData s = PlayerStats.Data;
        return key switch
        {
            StatKey.GamesPlayed => s.GamesPlayed,
            StatKey.TotalKills => s.TotalKills,
            StatKey.MixedShots => s.MixedShots,
            StatKey.MaxCombo => s.MaxCombo,
            StatKey.TotalStars => PlayerStats.TotalStars,
            StatKey.ItemsCollected => s.ItemsCollected,
            StatKey.BulletsCancelled => s.BulletsCancelled,
            StatKey.NoHitClears => s.NoHitClears,
            StatKey.ClearStreak => s.ClearStreak,
            StatKey.ShapesPopped => s.ShapesPopped,
            StatKey.ClearedStages => CampaignProgress.ClearedCount,
            _ => 0
        };
    }

    // 기준 처치 수를 넘긴 적 종류의 수
    private static int CountKindsDone(GoalDefinition goal)
    {
        if (goal.KindTargets == null) return 0;

        StatsData s = PlayerStats.Data;
        s.EnsureKillsByKind();
        return KindProgress(goal.KindTargets, s.KillsByKind).done;
    }

    // (목표를 넘긴 종류 수, 대상 종류 수). 목표가 0인 종류(폐기한 적)는 대상이 아니다. kills가 null이면 done은 0.
    public static (int done, int total) KindProgress(int[] targets, int[] kills)
    {
        int done = 0, total = 0;
        if (targets == null) return (0, 0);
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] <= 0) continue;
            total++;
            if (kills != null && i < kills.Length && kills[i] >= targets[i]) done++;
        }
        return (done, total);
    }

    private static GoalRecord FindRecord(string id)
    {
        foreach (GoalRecord record in MetaProfile.Data.Goals)
        {
            if (record.Id == id) return record;
        }
        return null;
    }

    private static void SetState(string id, GoalState state)
    {
        GoalRecord record = FindRecord(id);
        if (record == null)
        {
            record = new GoalRecord { Id = id };
            MetaProfile.Data.Goals.Add(record);
        }
        record.State = (int)state;
    }

    // 진행 초기화 직후 빨간 점·팝업을 갱신하게 한다.
    internal static void NotifyReset()
    {
        Changed?.Invoke();
    }
}
