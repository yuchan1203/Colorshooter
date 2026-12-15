using System;
using System.Collections.Generic;

// 도감 페이지의 공개 단계(GameDesign 8.11). 저장에 숫자로 들어가므로 값을 바꾸지 않는다.
public enum CodexState
{
    Unknown = 0,   // 아직 못 만남
    Met = 1,       // 화면에 나타남: 실루엣
    Killed = 2,    // 처치함: 전부 공개, 보상 받기 가능
    Claimed = 3    // 보상을 받음
}

// 도감 기록과 보상(GameDesign 8.11). 상태는 MetaProfile에 저장된다.
// 누적 처치 통계(StatsData.KillsByKind)에는 도감이 생기기 전 기록이 섞여 있어 쓰지 않는다.
public static class CodexTracker
{
    // 상태가 바뀌었을 때. 도감 팝업과 메인 화면 빨간 점이 구독한다.
    public static event Action Changed;

    public static CodexState State(string id)
    {
        CodexRecord record = Find(MetaProfile.Data.Codex, id);
        return record != null ? (CodexState)record.State : CodexState.Unknown;
    }

    public static bool HasClaimable
    {
        get
        {
            foreach (CodexPage page in CodexConfig.Instance.Pages)
            {
                if (State(page.Id) == CodexState.Killed) return true;
            }
            return false;
        }
    }

    // 끝난 판의 기록을 반영한다. 저장은 호출한 쪽(StageSettlement)이 한 번에 한다.
    public static void Record(RunStats run)
    {
        if (Apply(MetaProfile.Data.Codex, CodexConfig.Instance.Pages, run)) Changed?.Invoke();
    }

    // 판에서 만나고 처치한 종류로 상태를 올린다. 내리지는 않는다. 바뀐 것이 있으면 true. 저장소를 건드리지 않아 테스트가 바로 부른다.
    public static bool Apply(List<CodexRecord> records, IReadOnlyList<CodexPage> pages, RunStats run)
    {
        bool changed = false;
        foreach (CodexPage page in pages)
        {
            // 보스는 종류가 모두 같아 이 판의 보스 이름으로 가린다.
            if (page.Kind == EnemyKind.Boss && page.BossName != run.BossName) continue;

            int kind = (int)page.Kind;
            CodexState reached = run.KillsByKind[kind] > 0 ? CodexState.Killed
                : run.SeenKinds[kind] ? CodexState.Met
                : CodexState.Unknown;
            if (reached == CodexState.Unknown) continue;

            CodexRecord record = Find(records, page.Id);
            if (record == null)
            {
                record = new CodexRecord { Id = page.Id };
                records.Add(record);
            }
            if (record.State >= (int)reached) continue;

            record.State = (int)reached;
            changed = true;
        }
        return changed;
    }

    // 처치한 페이지의 보상을 한 번 지급한다. 받았으면 true.
    public static bool Claim(string id)
    {
        if (CodexConfig.Instance.Find(id) == null) return false;

        CodexRecord record = Find(MetaProfile.Data.Codex, id);
        if (record == null || record.State != (int)CodexState.Killed) return false;

        record.State = (int)CodexState.Claimed;
        CurrencyWallet.Add(GoldRewardConfig.Instance.CodexReward, save: false);
        MetaProfile.Save();
        Changed?.Invoke();
        return true;
    }

    // 진행 초기화 직후 빨간 점과 팝업을 갱신하게 한다.
    internal static void NotifyReset() => Changed?.Invoke();

    private static CodexRecord Find(List<CodexRecord> records, string id)
    {
        foreach (CodexRecord record in records)
        {
            if (record.Id == id) return record;
        }
        return null;
    }
}
