using UnityEngine;
using UnityEngine.SceneManagement;

// 게임 화면에서 다른 씬으로 옮긴다(결과 팝업·일시정지 팝업의 버튼과 키가 함께 쓴다).
// 일시정지·게임오버로 멈춘 시간을 되돌린 뒤 연다.
public static class StageNavigation
{
    public static void Retry() => Load(SceneManager.GetActiveScene().name);

    public static void ToStageSelect() => Load(CampaignProgress.StageSelectSceneName);

    public static void ToStage(int stageIndex)
    {
        CampaignProgress.SelectedStageIndex = stageIndex;
        Load(CampaignProgress.GameSceneName);
    }

    public static void ToEnding() => Load(CampaignProgress.EndingSceneName);

    private static void Load(string sceneName)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
    }
}
