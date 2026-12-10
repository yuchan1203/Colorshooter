using UnityEngine;

public static class CampaignProgress
{
    public const int TotalStages = 25;
    public const string MainSceneName = "MainScene";
    public const string StageSelectSceneName = "StageSelectScene";
    public const string GameSceneName = "GameScene";
    public const string PrologueSceneName = "PrologueScene";

    private const string ClearedKey = "ColorShooter.ClearedStages";
    private const string DevUnlockKey = "ColorShooter.DevUnlockAll";
    private const string BestScoreKeyFormat = "ColorShooter.BestScore.{0}";
    private const string StarsKeyFormat = "ColorShooter.Stars.{0}";
    private const string SaveVersionKey = "ColorShooter.SaveVersion";
    private const string PrologueSeenKey = "ColorShooter.PrologueSeen";

    // 저장 버전. 스테이지 번호 체계가 바뀌면 올리고, 낮은 버전의 저장은 한 번 초기화한다.
    // 1 → 2: 스테이지 10개 → 20개로 재구성(전부 초기화)
    // 2 → 3: 스테이지 20개 → 25개로 재구성(캠페인 진행만 초기화)
    private const int CurrentSaveVersion = 3;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void MigrateSave()
    {
        int version = PlayerPrefs.GetInt(SaveVersionKey, 1);
        if (version >= CurrentSaveVersion) return;

        if (version < 2) ResetAll();
        else ResetCampaign();
        PlayerPrefs.SetInt(SaveVersionKey, CurrentSaveVersion);
        PlayerPrefs.Save();
    }

    // 0부터 시작, 씬 간 전달용
    public static int SelectedStageIndex { get; set; }

    // 프롤로그(GameDesign 8.9)를 끝까지 보거나 건너뛰었다. 진행 초기화 때 함께 지워 다시 보게 한다.
    public static bool PrologueSeen
    {
        get => PlayerPrefs.GetInt(PrologueSeenKey, 0) == 1;
        set => PlayerPrefs.SetInt(PrologueSeenKey, value ? 1 : 0);
    }

    public static int ClearedCount => PlayerPrefs.GetInt(ClearedKey, 0);

    // 개발용 우회: 모든 스테이지 입장 허용. 개발자 모드가 켜져 있을 때만 쓸 수 있고 효과가 있다.
    public static bool IsDevUnlockAvailable => GameSettings.DevMode;

    public static bool DevUnlockAll
    {
        get => IsDevUnlockAvailable && PlayerPrefs.GetInt(DevUnlockKey, 0) == 1;
        set
        {
            if (!IsDevUnlockAvailable) return;
            PlayerPrefs.SetInt(DevUnlockKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // N번은 N-1번을 클리어하면 열린다.
    public static bool IsUnlocked(int stageIndex) => DevUnlockAll || stageIndex <= ClearedCount;

    public static bool IsCleared(int stageIndex) => stageIndex < ClearedCount;

    public static void MarkCleared(int stageIndex)
    {
        if (stageIndex + 1 > ClearedCount)
        {
            PlayerPrefs.SetInt(ClearedKey, Mathf.Min(stageIndex + 1, TotalStages));
            PlayerPrefs.Save();
        }
    }

    public static int GetBestScore(int stageIndex)
    {
        return PlayerPrefs.GetInt(string.Format(BestScoreKeyFormat, stageIndex), 0);
    }

    public static int GetTotalBestScore()
    {
        int total = 0;
        for (int i = 0; i < TotalStages; i++) total += GetBestScore(i);
        return total;
    }

    public static bool SubmitScore(int stageIndex, int score)
    {
        if (score <= GetBestScore(stageIndex)) return false;

        PlayerPrefs.SetInt(string.Format(BestScoreKeyFormat, stageIndex), score);
        PlayerPrefs.Save();
        return true;
    }

    public static int GetStars(int stageIndex)
    {
        return PlayerPrefs.GetInt(string.Format(StarsKeyFormat, stageIndex), 0);
    }

    public static void SubmitStars(int stageIndex, int stars)
    {
        if (stars <= GetStars(stageIndex)) return;

        PlayerPrefs.SetInt(string.Format(StarsKeyFormat, stageIndex), stars);
        PlayerPrefs.Save();
    }

    // 진행 초기화는 골드·통계·퀘스트·업적까지 함께 지운다. 사용자 설정(GameSettings)은 남긴다.
    public static void ResetAll()
    {
        ResetCampaign();
        MetaProfile.ResetAll();
    }

    // 스테이지 진행(클리어 수, 최고 점수, 별)과 프롤로그 본 표시를 지운다.
    public static void ResetCampaign()
    {
        PlayerPrefs.DeleteKey(ClearedKey);
        PlayerPrefs.DeleteKey(PrologueSeenKey);
        for (int i = 0; i < TotalStages; i++)
        {
            PlayerPrefs.DeleteKey(string.Format(BestScoreKeyFormat, i));
            PlayerPrefs.DeleteKey(string.Format(StarsKeyFormat, i));
        }
        PlayerPrefs.Save();
        SelectedStageIndex = 0;
    }
}
