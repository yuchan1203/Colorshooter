using UnityEngine;

// 스테이지 정산 골드 수치. 03.Data/GoldRewardConfig.asset(GameAssets에서 참조)에서 조정한다. 에셋이 없으면 기본값을 쓴다.
[CreateAssetMenu(menuName = "ColorShooter/Gold Reward Config", fileName = "GoldRewardConfig")]
public class GoldRewardConfig : ScriptableObject
{
    [Header("플레이")]
    public int PerKill = 1;

    [Header("클리어 (스테이지 번호는 1부터)")]
    public int FirstClearBase = 40;
    public int FirstClearPerStage = 10;
    public int ReplayClearBase = 10;
    public int ReplayClearPerStage = 2;

    [Header("별")]
    public int PerNewStar = 20;

    private static GoldRewardConfig _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _instance = null;

    public static GoldRewardConfig Instance
    {
        get
        {
            if (_instance == null) _instance = GameAssets.GoldReward;
            if (_instance == null) _instance = CreateInstance<GoldRewardConfig>();
            return _instance;
        }
    }

    public int ClearReward(int stageIndex, bool firstClear)
    {
        int stageNumber = stageIndex + 1;
        return firstClear
            ? FirstClearBase + FirstClearPerStage * stageNumber
            : ReplayClearBase + ReplayClearPerStage * stageNumber;
    }
}
