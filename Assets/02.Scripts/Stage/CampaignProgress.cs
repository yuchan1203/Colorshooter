using UnityEngine;

// 캠페인 진행 상황(선택한 스테이지, 클리어 수, 최고 점수)을 관리한다. 저장은 PlayerPrefs.
public static class CampaignProgress
{
    public const int TotalStages = 20;
    public const string MainSceneName = "MainScene";
    public const string StageSelectSceneName = "StageSelectScene";
    public const string GameSceneName = "GameScene";

    private const string ClearedKey = "ColorShooter.ClearedStages";
    private const string DevUnlockKey = "ColorShooter.DevUnlockAll";
    private const string BestScoreKeyFormat = "ColorShooter.BestScore.{0}";
    private const string StarsKeyFormat = "ColorShooter.Stars.{0}";
    private const string SaveVersionKey = "ColorShooter.SaveVersion";

    // 저장 버전. 스테이지 번호 체계가 바뀌면 올리고, 낮은 버전의 저장은 한 번 초기화한다.
    // 1 → 2: 스테이지 10개 → 20개로 재구성 (번호가 어긋나므로 진행/점수 초기화)
    private const int CurrentSaveVersion = 2;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void MigrateSave()
    {
        if (PlayerPrefs.GetInt(SaveVersionKey, 1) >= CurrentSaveVersion) return;

        ResetAll();
        PlayerPrefs.SetInt(SaveVersionKey, CurrentSaveVersion);
        PlayerPrefs.Save();
    }

    // 스테이지 선택 화면에서 고른 스테이지 (0부터 시작, 씬 간 전달용)
    public static int SelectedStageIndex { get; set; }

    // 지금까지 연속으로 클리어한 스테이지 수
    public static int ClearedCount => PlayerPrefs.GetInt(ClearedKey, 0);

    // 개발용 우회: 켜면 이전 스테이지를 깨지 않아도 모든 스테이지에 입장할 수 있다.
    // 에디터와 Development Build에서만 사용할 수 있고, 릴리스 빌드에서는 항상 꺼진 것으로 취급한다.
    public static bool IsDevUnlockAvailable => Application.isEditor || Debug.isDebugBuild;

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

    // 1번 스테이지는 항상 열려 있고, N번은 N-1번을 클리어하면 열린다. (개발용 우회가 켜져 있으면 전부 열림)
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

    // 최고 점수를 갱신했으면 true
    public static bool SubmitScore(int stageIndex, int score)
    {
        if (score <= GetBestScore(stageIndex)) return false;

        PlayerPrefs.SetInt(string.Format(BestScoreKeyFormat, stageIndex), score);
        PlayerPrefs.Save();
        return true;
    }

    // 스테이지별 최고 별 개수 (0~3)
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

    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(ClearedKey);
        for (int i = 0; i < TotalStages; i++)
        {
            PlayerPrefs.DeleteKey(string.Format(BestScoreKeyFormat, i));
            PlayerPrefs.DeleteKey(string.Format(StarsKeyFormat, i));
        }
        PlayerPrefs.Save();
        SelectedStageIndex = 0;
    }
}
