using UnityEngine;

public static class GameRules
{
    // 실제로 적용할 타격 모드: 안전 구역 아이템 중에는 안전 모드
    public static HitMode Effective(HitMode stageMode)
    {
        return PlayerEffects.SafeZoneActive ? HitMode.Safe : stageMode;
    }

    public static void Reset()
    {
        GameClock.Reset();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnLoad() => Reset();
}
