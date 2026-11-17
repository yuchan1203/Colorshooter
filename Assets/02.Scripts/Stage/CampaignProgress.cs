using UnityEngine;

// 캠페인 진행 상황(선택한 스테이지, 클리어 수, 최고 점수)을 관리한다. 저장은 PlayerPrefs.
public static class CampaignProgress
{
    public const int TotalStages = 10;
    public const string MainSceneName = "MainScene";
    public const string StageSelectSceneName = "StageSelectScene";
    public const string GameSceneName = "GameScene";

    private const string ClearedKey = "ColorShooter.ClearedStages";
    private const string BestScoreKeyFormat = "ColorShooter.BestScore.{0}";

    // 스테이지 선택 화면에서 고른 스테이지 (0부터 시작, 씬 간 전달용)
    public static int SelectedStageIndex { get; set; }

    // 지금까지 연속으로 클리어한 스테이지 수
    public static int ClearedCount => PlayerPrefs.GetInt(ClearedKey, 0);

    // 1번 스테이지는 항상 열려 있고, N번은 N-1번을 클리어하면 열린다.
    public static bool IsUnlocked(int stageIndex) => stageIndex <= ClearedCount;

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

    // 최고 점수를 갱신했으면 true
    public static bool SubmitScore(int stageIndex, int score)
    {
        if (score <= GetBestScore(stageIndex)) return false;

        PlayerPrefs.SetInt(string.Format(BestScoreKeyFormat, stageIndex), score);
        PlayerPrefs.Save();
        return true;
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(ClearedKey);
        for (int i = 0; i < TotalStages; i++)
        {
            PlayerPrefs.DeleteKey(string.Format(BestScoreKeyFormat, i));
        }
        PlayerPrefs.Save();
        SelectedStageIndex = 0;
    }
}
