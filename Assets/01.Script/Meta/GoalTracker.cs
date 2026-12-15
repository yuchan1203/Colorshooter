using System;
using System.Collections.Generic;
using UnityEngine;

// 새로 달성한 목표 하나. 반복 퀘스트는 단계마다 하나씩 나온다. 업적의 Step은 1이다.
public readonly struct GoalAchievement
{
    public readonly GoalDefinition Goal;
    public readonly int Step;

    public GoalAchievement(GoalDefinition goal, int step)
    {
        Goal = goal;
        Step = step;
    }

    public string Title => Goal.TitleAt(Step);
}

// 퀘스트·업적 판정과 보상 받기. 상태는 MetaProfile에 저장된다.
// 판정 시점: 판 정산 직후(StageSettlement), 메인 화면 진입 시(MainSceneUI).
// 반복 퀘스트(Repeat)는 단계 수가 아니라 「어디까지 받았는지」를 누적 값(ClaimedValue)으로 저장하고, 단계는 늘 값 ÷ 배수(버림)로 계산한다.
public static class GoalTracker
{
    // 달성 또는 받기로 상태가 바뀌었을 때. 빨간 점과 목록 팝업이 구독한다.
    public static event Action Changed;

    // 반복 퀘스트는 Claimed가 나오지 않는다(받으면 다음 단계로 넘어가 다시 진행 중이 된다).
    public static GoalState GetState(GoalDefinition goal)
    {
        if (goal.IsRepeat) return ClaimableSteps(goal) > 0 ? GoalState.Achieved : GoalState.InProgress;

        GoalRecord record = FindRecord(goal.Id);
        return record != null ? (GoalState)record.State : GoalState.InProgress;
    }

    // 지금 보여 줄 단계(받을 차례). 업적은 1이다.
    public static int CurrentStep(GoalDefinition goal)
    {
        if (!goal.IsRepeat) return 1;
        return ClaimedValueOf(goal) / goal.Target + 1;
    }

    // 진행 중인 목표를 평가해 조건을 만족한 것을 달성으로 바꾸고, 이번에 새로 달성한 목록을 돌려준다.
    // run이 있으면(클리어한 판) Run 조건도 평가한다. 저장은 호출한 쪽이 save로 정한다.
    public static List<GoalAchievement> Evaluate(RunStats run = null, bool save = true)
    {
        List<GoalAchievement> achieved = new List<GoalAchievement>();
        bool changed = false;
        foreach (GoalDefinition goal in GoalCatalog.All)
        {
            if (goal.IsRepeat)
            {
                changed |= EvaluateRepeat(goal, achieved);
                continue;
            }

            if (GetState(goal) != GoalState.InProgress) continue;
            if (!IsMet(goal, run)) continue;

            SetState(goal.Id, GoalState.Achieved);
            achieved.Add(new GoalAchievement(goal, 1));
            changed = true;
        }

        if (changed)
        {
            if (save) MetaProfile.Save();
            Changed?.Invoke();
        }
        return achieved;
    }

    // 알림에 아직 올리지 않은 단계(SeenValue ÷ 배수 + 1 ~ 값 ÷ 배수)를 하나씩 넣는다. 새 단계가 없으면 기록을 바꾸지 않는다.
    private static bool EvaluateRepeat(GoalDefinition goal, List<GoalAchievement> achieved)
    {
        int target = goal.Target;
        int stat = ReadStat(goal.Stat);
        GoalRecord record = FindRecord(goal.Id);
        int seen = record != null ? Math.Max(record.SeenValue, record.ClaimedValue) : 0;
        if (stat / target <= seen / target) return false;

        for (int step = seen / target + 1; step <= stat / target; step++) achieved.Add(new GoalAchievement(goal, step));
        GetOrCreateRecord(goal.Id).SeenValue = stat;
        return true;
    }

    // (현재, 목표). 현재 값은 목표를 넘지 않게 자른다. 달성·받음 상태면 꽉 찬 값으로 본다.
    // 반복 퀘스트는 누적 값 그대로 보여 준다(목표는 배수 × 지금 단계).
    public static (int current, int target) GetProgress(GoalDefinition goal)
    {
        if (goal.IsRepeat)
        {
            int repeatTarget = goal.Target * CurrentStep(goal);
            return (Mathf.Clamp(ReadStat(goal.Stat), 0, repeatTarget), repeatTarget);
        }

        int target = goal.Condition switch
        {
            GoalConditionType.Run => 1,
            GoalConditionType.KillsByKind => Mathf.Max(1, KindProgress(goal.KindTargets, null).total),
            _ => Mathf.Max(1, goal.Target)
        };
        if (GetState(goal) != GoalState.InProgress) return (target, target);

        int current = goal.Condition switch
        {
            GoalConditionType.Stat => ReadStat(goal.Stat),
            GoalConditionType.KillsByKind => CountKindsDone(goal),
            _ => 0
        };
        return (Mathf.Clamp(current, 0, target), target);
    }

    public static bool HasClaimable(GoalKind kind) => CountClaimable(kind) > 0;

    // 받을 수 있는 목표의 수. 반복 퀘스트는 밀린 단계마다 센다.
    public static int CountClaimable(GoalKind kind)
    {
        int count = 0;
        foreach (GoalDefinition goal in GoalCatalog.All)
        {
            if (goal.Kind != kind) continue;
            if (goal.IsRepeat) count += ClaimableSteps(goal);
            else if (GetState(goal) == GoalState.Achieved) count++;
        }
        return count;
    }

    // 받기 가능한 목표의 보상을 지급한다. 반복 퀘스트는 한 단계만 받는다. 받았으면 true.
    public static bool Claim(string id)
    {
        GoalDefinition goal = GoalCatalog.Find(id);
        if (goal == null || GetState(goal) != GoalState.Achieved) return false;

        if (goal.IsRepeat)
        {
            GoalRecord record = GetOrCreateRecord(id);
            record.ClaimedValue = (record.ClaimedValue / goal.Target + 1) * goal.Target;
            record.SeenValue = Math.Max(record.SeenValue, record.ClaimedValue);
        }
        else
        {
            SetState(id, GoalState.Claimed);
        }
        CurrencyWallet.Add(goal.Reward, save: false);
        MetaProfile.Save();
        Changed?.Invoke();
        return true;
    }

    // 한 종류의 받기 가능한 목표를 모두 받는다(반복 퀘스트는 밀린 단계 전부). 받은 골드 합계를 돌려준다.
    public static int ClaimAll(GoalKind kind)
    {
        int total = 0;
        int claimed = 0;
        foreach (GoalDefinition goal in GoalCatalog.All)
        {
            if (goal.Kind != kind || GetState(goal) != GoalState.Achieved) continue;

            if (goal.IsRepeat)
            {
                int steps = ClaimableSteps(goal);
                GoalRecord record = GetOrCreateRecord(goal.Id);
                record.ClaimedValue = ReadStat(goal.Stat) / goal.Target * goal.Target;
                record.SeenValue = Math.Max(record.SeenValue, record.ClaimedValue);
                total += steps * goal.Reward;
                claimed += steps;
            }
            else
            {
                SetState(goal.Id, GoalState.Claimed);
                total += goal.Reward;
                claimed++;
            }
        }

        // 보상이 0인 목표만 받아도 받음 상태는 저장한다.
        if (claimed == 0) return 0;

        // 골드 표시 연출이 한 번만 돌도록 합계로 지급한다.
        CurrencyWallet.Add(total, save: false);
        MetaProfile.Save();
        Changed?.Invoke();
        return total;
    }

    // 반복 퀘스트에서 받을 수 있는 단계 수 = 값 ÷ 배수 − 받은 값 ÷ 배수
    private static int ClaimableSteps(GoalDefinition goal)
    {
        return Mathf.Max(0, ReadStat(goal.Stat) / goal.Target - ClaimedValueOf(goal) / goal.Target);
    }

    private static int ClaimedValueOf(GoalDefinition goal)
    {
        GoalRecord record = FindRecord(goal.Id);
        return record != null ? record.ClaimedValue : 0;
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
            StatKey.GamesCleared => s.GamesCleared,
            StatKey.StarsEarned => s.StarsEarned,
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

    private static GoalRecord GetOrCreateRecord(string id)
    {
        GoalRecord record = FindRecord(id);
        if (record == null)
        {
            record = new GoalRecord { Id = id };
            MetaProfile.Data.Goals.Add(record);
        }
        return record;
    }

    private static void SetState(string id, GoalState state) => GetOrCreateRecord(id).State = (int)state;

    // 진행 초기화 직후 빨간 점·팝업을 갱신하게 한다.
    internal static void NotifyReset()
    {
        Changed?.Invoke();
    }
}
