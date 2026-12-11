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
    public const int CurrentVersion = 1;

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
        data.Stats.EnsureKillsByKind();
        Migrate(data);
        if (retired != null) MoveRetiredGoals(data.Goals, retired);
        return data;
    }

    // 버전별 변환 자리. 새 버전을 더하면 아래에 if (data.Version < N) { 변환; data.Version = N; }을 이어 쓴다.
    private static void Migrate(ProfileData data)
    {
        if (data.Version < 1) data.Version = 1;
    }

    // 옮긴 목표(Goals.xlsx 폐기 시트의 '옮긴 Id')의 저장 상태를 새 Id로 넘긴다. 다음 저장 때 함께 기록된다.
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
}

// 목표 하나의 저장 상태. JsonUtility가 Dictionary를 저장하지 못해 목록으로 둔다. 목록에 없으면 진행 중이다.
[Serializable]
public class GoalRecord
{
    public string Id;
    public int State;
}

// 업그레이드 하나의 레벨. Type은 UpgradeType 값이다. 목록에 없으면 LV.0이다.
[Serializable]
public class UpgradeRecord
{
    public int Type;
    public int Level;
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
