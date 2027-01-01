using System;
using System.Collections.Generic;
using UnityEngine;

// 골드·누적 통계·퀘스트·업적 상태·업그레이드 레벨을 JSON 하나로 저장한다. 캠페인 진행(CampaignProgress)과는 따로 둔다.
public static class MetaProfile
{
    private const string ProfileKey = "ColorShooter.Profile";
    // 읽지 못한 프로필 원문을 남겨 두는 키. 다음 저장이 원래 키를 덮어써도 원문은 여기 남는다(새로 깨지면 덮어쓴다).
    public const string CorruptKey = "ColorShooter.Profile.Corrupt";

    // ProfileData 구조 버전. 필드 의미가 바뀌어 옛 저장을 고쳐 읽어야 할 때 올리고 Migrate에 변환을 더한다.
    // 필드를 더하기만 하면(목록에 없으면 기본값) 올리지 않는다.
    // 0: 버전 칸이 없던 저장(2026-12-11 이전). 구조가 1과 같다.
    // 2: 퀘스트가 반복 퀘스트로 바뀜(2026-12-15). 옛 퀘스트 보상을 지급하고, 새 퀘스트는 지금 기록의 다음 단계부터 시작한다.
    // 3: 업그레이드 비용이 레벨마다 오르게 바뀜(2027-01-02). 옛 고정 가격으로 더 낸 골드를 돌려준다.
    public const int CurrentVersion = 3;

    private static ProfileData _data;

    // 도메인 리로드가 꺼져 있어도 플레이를 시작할 때마다 저장에서 다시 읽는다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _data = null;

    public static ProfileData Data
    {
        get
        {
            if (_data == null) Load();
            return _data;
        }
    }

    public static void Save()
    {
        SaveStore.SetString(ProfileKey, JsonUtility.ToJson(Data));
        SaveStore.Save();
    }

    public static void ResetAll()
    {
        SaveStore.DeleteKey(ProfileKey);
        SaveStore.Save();
        _data = Parse(null, GoalCatalog.Retired, out _);
        CurrencyWallet.NotifyReset();
        GoalTracker.NotifyReset();
        UpgradeShop.NotifyReset();
        CodexTracker.NotifyReset();
    }

    private static void Load()
    {
        string json = SaveStore.GetString(ProfileKey, string.Empty);
        _data = Parse(json, GoalCatalog.Retired, out bool corrupt);
        if (!corrupt) return;

        SaveStore.SetString(CorruptKey, json);
        SaveStore.Save();
        Debug.LogWarning($"[MetaProfile] 저장 데이터를 읽지 못해 새로 시작합니다. 원문은 {CorruptKey}에 남겼습니다.");
    }

    // 저장 문자열을 프로필로 바꾼다. 비었으면 새 프로필, 읽지 못하면 corrupt = true와 새 프로필.
    // 빠진 목록·배열을 채우고, 옛 버전을 지금 버전으로 고치고, 옮긴 목표 Id를 넘긴다. 저장소는 건드리지 않는다.
    public static ProfileData Parse(string json, IReadOnlyList<GoalRetired> retired, out bool corrupt)
    {
        corrupt = false;
        ProfileData data = null;
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                data = JsonUtility.FromJson<ProfileData>(json);
            }
            catch (ArgumentException)
            {
                data = null;
            }
            corrupt = data == null;
        }

        data ??= new ProfileData();
        data.Stats ??= new StatsData();
        data.Goals ??= new List<GoalRecord>();
        data.Upgrades ??= new List<UpgradeRecord>();
        data.Codex ??= new List<CodexRecord>();
        data.Stats.EnsureKillsByKind();
        Migrate(data);
        if (retired != null) MoveRetiredGoals(data.Goals, retired);
        return data;
    }

    // 버전별 변환 자리. 새 버전을 더하면 아래에 if (data.Version < N) { 변환; data.Version = N; }을 이어 쓴다.
    private static void Migrate(ProfileData data)
    {
        if (data.Version < 1) data.Version = 1;
        if (data.Version < 2) MigrateToQuestRepeat(data);
        if (data.Version < 3) MigrateToRisingCost(data);
    }

    // 옛 퀘스트가 받을 수 있던 보상. 과거 저장용으로 고정된 표라 GoalCatalog를 읽지 않는다.
    private static readonly (string id, int reward)[] LegacyQuestRewards =
    {
        ("Q01", 30), ("Q02", 50), ("Q03", 50), ("Q05", 100), ("Q06", 80), ("Q07", 100), ("Q08", 80), ("Q09", 200),
        ("Q10", 100), ("Q11", 100), ("Q12", 100), ("Q13", 200), ("Q14", 150), ("Q15", 150), ("Q16", 200),
        ("Q17", 300), ("Q19", 500), ("Q20", 1000)
    };

    // 새 반복 퀘스트의 Id와 세는 값. 별 획득(Q26)은 새로 세는 값이라 0부터 시작하므로 없다.
    private static (string id, int value)[] LegacyQuestStarts(StatsData s) => new[]
    {
        ("Q21", s.GamesPlayed), ("Q22", s.GamesCleared), ("Q23", s.NoHitClears),
        ("Q24", s.TotalKills), ("Q25", s.BulletsCancelled), ("Q27", s.ItemsCollected)
    };

    // 버전 1 → 2. CurrencyWallet.Add는 MetaProfile.Data를 다시 불러 순환하므로 골드를 직접 더한다.
    private static void MigrateToQuestRepeat(ProfileData data)
    {
        // 달성했지만 받지 않은 옛 퀘스트는 이미 번 보상이라 한 번 지급하고 받음으로 바꾼다. 업적은 건드리지 않는다.
        foreach ((string id, int reward) in LegacyQuestRewards)
        {
            GoalRecord record = data.Goals.Find(g => g.Id == id);
            if (record == null || record.State != 1) continue;

            data.Gold += reward;
            data.GoldEarnedTotal += reward;
            record.State = 2;
        }

        // 지금 기록은 받은 것으로 보고 그 값에서 시작한다(나누지 않는다). 단계는 값 ÷ 배수로 계산한다.
        foreach ((string id, int value) in LegacyQuestStarts(data.Stats))
        {
            if (value <= 0 || data.Goals.Exists(g => g.Id == id)) continue;
            data.Goals.Add(new GoalRecord { Id = id, ClaimedValue = value, SeenValue = value });
        }
        data.Version = 2;
    }

    // 비용이 바뀐 항목의 (UpgradeType, 최대 레벨, 옛 고정 비용, 새 첫 비용, 새 비용 증가). 과거 저장용으로 고정된 표라 UpgradeConfig를 읽지 않는다.
    private static readonly (int type, int maxLevel, int oldCost, int cost, int step)[] RisingCosts =
    {
        (0, 10, 750, 300, 100), (1, 4, 3750, 1500, 1500), (2, 5, 750, 350, 200), (3, 5, 750, 350, 200), (4, 5, 750, 350, 200)
    };

    // 버전 2 → 3. 옛 가격으로 낸 골드와 새 가격 누적의 차이를 돌려준다. 총액이 같아 최대 레벨이면 차이가 0이다.
    // 이미 번 골드를 돌려받는 것이라 누적 획득 골드는 올리지 않는다.
    private static void MigrateToRisingCost(ProfileData data)
    {
        foreach ((int type, int maxLevel, int oldCost, int cost, int step) in RisingCosts)
        {
            UpgradeRecord record = data.Upgrades.Find(u => u.Type == type);
            if (record == null) continue;

            int level = Mathf.Clamp(record.Level, 0, maxLevel);
            data.Gold += oldCost * level - (cost * level + step * (level * (level - 1) / 2));
        }
        data.Version = 3;
    }

    // 옮긴 목표(Docs/Data/Goals 폐기 시트의 '옮긴 Id')의 저장 상태를 새 Id로 넘긴다. 다음 저장 때 함께 기록된다.
    public static void MoveRetiredGoals(List<GoalRecord> goals, IReadOnlyList<GoalRetired> retired)
    {
        foreach (GoalRetired item in retired)
        {
            if (string.IsNullOrEmpty(item.To)) continue;

            GoalRecord from = goals.Find(g => g.Id == item.Id);
            if (from == null) continue;

            GoalRecord to = goals.Find(g => g.Id == item.To);
            if (to == null) from.Id = item.To;
            else
            {
                to.State = Math.Max(to.State, from.State);
                goals.Remove(from);
            }
        }
    }
}

[Serializable]
public class ProfileData
{
    // 구조 버전(MetaProfile.CurrentVersion). 옛 저장에는 칸이 없어 0으로 읽힌다.
    public int Version;
    public int Gold;
    public int GoldEarnedTotal;
    public StatsData Stats = new StatsData();
    public List<GoalRecord> Goals = new List<GoalRecord>();
    public List<UpgradeRecord> Upgrades = new List<UpgradeRecord>();
    public List<CodexRecord> Codex = new List<CodexRecord>();
}

// 목표 하나의 저장 상태. JsonUtility가 Dictionary를 저장하지 못해 목록으로 둔다. 목록에 없으면 진행 중이다.
[Serializable]
public class GoalRecord
{
    public string Id;
    public int State;        // 업적만 쓴다. 반복 퀘스트는 아래 두 값으로 단계를 센다.
    public int ClaimedValue; // 반복 퀘스트: 여기까지 받음(누적 값)
    public int SeenValue;    // 반복 퀘스트: 여기까지 알림(누적 값)
}

// 업그레이드 하나의 레벨. Type은 UpgradeType 값이다. 목록에 없으면 LV.0이다.
[Serializable]
public class UpgradeRecord
{
    public int Type;
    public int Level;
}

// 도감 한 페이지의 저장 상태. State는 CodexState 값이다. 목록에 없으면 모름이다.
[Serializable]
public class CodexRecord
{
    public string Id;
    public int State;
}

[Serializable]
public class StatsData
{
    public int GamesPlayed;
    public int GamesCleared;
    public int GameOvers;
    public int NoHitClears;
    public int TotalKills;
    public int MaxCombo;
    public int BulletsCancelled;
    public int MixedShots;
    public int ItemsCollected;
    public float PlayTimeSeconds;
    public int[] KillsByKind = new int[0];   // EnemyKind 순서
    public int ClearStreak;                  // 게임오버 없이 이어진 클리어 수
    public int BestClearStreak;
    public int ShapesPopped;                 // 메인 화면 배경 도형을 터뜨린 수 (A12)
    public int StarsEarned;                  // 클리어한 판마다 받은 별(1~3개)의 누적 합 (퀘스트 별 획득)

    // 옛 저장이나 적 종류가 늘어난 경우 배열 길이를 맞춘다.
    public void EnsureKillsByKind()
    {
        int count = RunStats.EnemyKindCount;
        if (KillsByKind != null && KillsByKind.Length >= count) return;

        int[] resized = new int[count];
        if (KillsByKind != null) Array.Copy(KillsByKind, resized, KillsByKind.Length);
        KillsByKind = resized;
    }
}
