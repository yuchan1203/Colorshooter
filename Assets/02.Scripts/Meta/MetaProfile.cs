using System;
using UnityEngine;

// 골드·누적 통계(이후 퀘스트·업적 상태 포함)를 JSON 하나로 저장한다. 캠페인 진행(CampaignProgress)과는 따로 둔다.
public static class MetaProfile
{
    private const string ProfileKey = "ColorShooter.Profile";

    private static ProfileData _data;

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
        PlayerPrefs.SetString(ProfileKey, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(ProfileKey);
        PlayerPrefs.Save();
        _data = new ProfileData();
        CurrencyWallet.NotifyReset();
    }

    private static void Load()
    {
        string json = PlayerPrefs.GetString(ProfileKey, string.Empty);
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
    }
}

[Serializable]
public class ProfileData
{
    public int Gold;
    public int GoldEarnedTotal;
    public StatsData Stats = new StatsData();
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
}
