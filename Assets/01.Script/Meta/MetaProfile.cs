using System;
using System.Collections.Generic;
using UnityEngine;

// 골드·누적 통계·퀘스트·업적 상태·업그레이드 레벨을 JSON 하나로 저장한다. 캠페인 진행(CampaignProgress)과는 따로 둔다.
public static class MetaProfile
{
    private const string ProfileKey = "ColorShooter.Profile";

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
        _data = new ProfileData();
        CurrencyWallet.NotifyReset();
        GoalTracker.NotifyReset();
        UpgradeShop.NotifyReset();
    }

    private static void Load()
    {
        string json = SaveStore.GetString(ProfileKey, string.Empty);
        _data = null;
        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                _data = JsonUtility.FromJson<ProfileData>(json);
            }
            catch (ArgumentException e)
            {
                Debug.LogWarning($"[MetaProfile] 저장 데이터를 읽지 못해 새로 시작합니다: {e.Message}");
            }
        }

        _data ??= new ProfileData();
        _data.Stats ??= new StatsData();
        _data.Goals ??= new List<GoalRecord>();
        _data.Upgrades ??= new List<UpgradeRecord>();
        _data.Stats.EnsureKillsByKind();
        MoveRetiredGoals(_data.Goals);
    }

    // 옮긴 목표(Goals.xlsx 폐기 시트의 '옮긴 Id')의 저장 상태를 새 Id로 넘긴다. 다음 저장 때 함께 기록된다.
    private static void MoveRetiredGoals(List<GoalRecord> goals)
    {
        foreach (GoalRetired retired in GoalCatalog.Retired)
        {
            if (string.IsNullOrEmpty(retired.To)) continue;

            GoalRecord from = goals.Find(g => g.Id == retired.Id);
            if (from == null) continue;

            GoalRecord to = goals.Find(g => g.Id == retired.To);
            if (to == null) from.Id = retired.To;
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
