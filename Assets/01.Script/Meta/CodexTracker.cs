using System;
using System.Collections.Generic;

// 도감 페이지의 공개 단계(GameDesign 8.11). 저장에 숫자로 들어가므로 값을 바꾸지 않는다.
public enum CodexState
{
    Unknown = 0,   // 아직 못 만남
    Met = 1,       // 화면에 나타남: 실루엣
    Killed = 2,    // 처치함(아이템은 먹음): 전부 공개, 보상 받기 가능
    Claimed = 3    // 보상을 받음
}

// 도감 기록과 보상(GameDesign 8.11 슬라임, 8.11.1 아이템). 상태는 MetaProfile에 저장된다.
// 누적 처치 통계(StatsData.KillsByKind)에는 도감이 생기기 전 기록이 섞여 있어 쓰지 않는다.
// 아이템 페이지는 ItemConfig의 아이템 줄마다 하나이고(따로 페이지 목록을 두지 않는다), 같은 저장 목록에 ItemPageId로 들어간다.
public static class CodexTracker
{
    // 상태가 바뀌었을 때. 도감 팝업과 메인 화면 빨간 점이 구독한다.
    public static event Action Changed;

    public static CodexState State(string id)
    {
        CodexRecord record = Find(MetaProfile.Data.Codex, id);
        return record != null ? (CodexState)record.State : CodexState.Unknown;
    }

    // 아이템 페이지의 저장 키. 아이템 종류 값(숫자)으로 만들어 슬라임 페이지 Id와 겹치지 않고, 종류 이름을 바꿔도 그대로다.
    public static string ItemPageId(ItemType type) => "Item" + (int)type;

    public static CodexState ItemState(ItemType type) => State(ItemPageId(type));

    // 메인 화면 도감 버튼의 빨간 점: 두 탭 중 하나라도 받을 보상이 있으면.
    public static bool HasClaimable => HasClaimableSlimes || HasClaimableItems;

    public static bool HasClaimableSlimes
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

    public static bool HasClaimableItems
    {
        get
        {
            foreach (ItemDefinition item in ItemConfig.Instance.Items)
            {
                if (ItemState(item.Type) == CodexState.Killed) return true;
            }
            return false;
        }
    }

    // 끝난 판의 기록을 반영한다. 저장은 호출한 쪽(StageSettlement)이 한 번에 한다.
    public static void Record(RunStats run)
    {
        bool slimes = Apply(MetaProfile.Data.Codex, CodexConfig.Instance.Pages, run);
        bool items = ApplyItems(MetaProfile.Data.Codex, ItemConfig.Instance.Items, run);
        if (slimes || items) Changed?.Invoke();
    }

    // 판에서 본 아이템은 만남, 먹은 아이템은 획득(Killed)으로 올린다. 내리지는 않는다. 바뀐 것이 있으면 true.
    public static bool ApplyItems(List<CodexRecord> records, IReadOnlyList<ItemDefinition> items, RunStats run)
    {
        bool changed = false;
        foreach (ItemDefinition item in items)
        {
            if (item == null) continue;
            CodexState reached = run.CollectedItems.Contains(item.Type) ? CodexState.Killed
                : run.SeenItems.Contains(item.Type) ? CodexState.Met
                : CodexState.Unknown;
            changed |= Raise(records, ItemPageId(item.Type), reached);
        }
        return changed;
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
            changed |= Raise(records, page.Id, reached);
        }
        return changed;
    }

    private static bool Raise(List<CodexRecord> records, string id, CodexState reached)
    {
        if (reached == CodexState.Unknown) return false;

        CodexRecord record = Find(records, id);
        if (record == null)
        {
            record = new CodexRecord { Id = id };
            records.Add(record);
        }
        if (record.State >= (int)reached) return false;

        record.State = (int)reached;
        return true;
    }

    // 처치한 페이지의 보상을 한 번 지급한다. 받았으면 true.
    public static bool Claim(string id)
    {
        if (CodexConfig.Instance.Find(id) == null) return false;
        return Pay(id, GoldRewardConfig.Instance.CodexReward);
    }

    // 먹은 아이템 페이지의 보상(등급 줄의 도감 보상)을 한 번 지급한다. 받았으면 true.
    public static bool ClaimItem(ItemType type)
    {
        ItemGradeDefinition grade = type.Grade();
        if (grade == null) return false;
        return Pay(ItemPageId(type), grade.CodexReward);
    }

    private static bool Pay(string id, int reward)
    {
        CodexRecord record = Find(MetaProfile.Data.Codex, id);
        if (record == null || record.State != (int)CodexState.Killed) return false;

        record.State = (int)CodexState.Claimed;
        CurrencyWallet.Add(reward, save: false);
        MetaProfile.Save();
        Changed?.Invoke();
        return true;
    }

    // 슬라임 도감에서 받을 수 있는 보상을 모두 받는다. 받은 골드 합계를 돌려준다.
    public static int ClaimAllSlimes()
    {
        int reward = GoldRewardConfig.Instance.CodexReward;
        List<(string, int)> pages = new List<(string, int)>();
        foreach (CodexPage page in CodexConfig.Instance.Pages) pages.Add((page.Id, reward));
        return PayAll(pages);
    }

    // 아이템 도감에서 받을 수 있는 보상(등급마다 다름)을 모두 받는다. 받은 골드 합계를 돌려준다.
    public static int ClaimAllItems()
    {
        List<(string, int)> pages = new List<(string, int)>();
        foreach (ItemDefinition item in ItemConfig.Instance.Items)
        {
            ItemGradeDefinition grade = item?.Type.Grade();
            if (grade != null) pages.Add((ItemPageId(item.Type), grade.CodexReward));
        }
        return PayAll(pages);
    }

    // 골드 연출이 한 번만 돌도록 합계로 지급하고 한 번만 저장한다.
    private static int PayAll(List<(string id, int reward)> pages)
    {
        if (!MarkAllClaimed(MetaProfile.Data.Codex, pages, out int total)) return 0;

        CurrencyWallet.Add(total, save: false);
        MetaProfile.Save();
        Changed?.Invoke();
        return total;
    }

    // pages 가운데 받을 수 있는 것을 모두 받음으로 올리고 보상을 더한다. 바뀐 것이 있으면 true. 저장소를 건드리지 않아 테스트가 바로 부른다.
    public static bool MarkAllClaimed(List<CodexRecord> records, IReadOnlyList<(string id, int reward)> pages, out int total)
    {
        total = 0;
        bool changed = false;
        foreach ((string id, int reward) in pages)
        {
            CodexRecord record = Find(records, id);
            if (record == null || record.State != (int)CodexState.Killed) continue;

            record.State = (int)CodexState.Claimed;
            total += reward;
            changed = true;
        }
        return changed;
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
