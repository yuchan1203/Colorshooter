using UnityEngine;
using UnityEngine.Serialization;

// 스테이지 정산 골드 수치. 03.Data/GoldRewardConfig.asset(GameAssets에서 참조)에서 조정한다. 에셋이 없으면 기본값을 쓴다.
[CreateAssetMenu(menuName = "ColorShooter/Gold Reward Config", fileName = "GoldRewardConfig")]
public class GoldRewardConfig : ScriptableObject
{
    [Header("플레이")]
    [SerializeField, FormerlySerializedAs("PerKill")] private int _perKill = 1;

    [Header("클리어 (스테이지 번호는 1부터)")]
    [SerializeField, FormerlySerializedAs("FirstClearBase")] private int _firstClearBase = 40;
    [SerializeField, FormerlySerializedAs("FirstClearPerStage")] private int _firstClearPerStage = 10;
    [SerializeField, FormerlySerializedAs("ReplayClearBase")] private int _replayClearBase = 10;
    [SerializeField, FormerlySerializedAs("ReplayClearPerStage")] private int _replayClearPerStage = 2;

    [Header("별")]
    [SerializeField, FormerlySerializedAs("PerNewStar")] private int _perNewStar = 20;

    [Header("도감")]
    [SerializeField] private int _codexReward = 100;

    public int PerKill => _perKill;
    public int FirstClearBase => _firstClearBase;
    public int FirstClearPerStage => _firstClearPerStage;
    public int ReplayClearBase => _replayClearBase;
    public int ReplayClearPerStage => _replayClearPerStage;
    public int PerNewStar => _perNewStar;
    public int CodexReward => _codexReward;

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
