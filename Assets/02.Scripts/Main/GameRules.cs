using UnityEngine;

public static class GameRules
{
    // 켜지면 스테이지 타격 모드가 반대로 적용된다. (룰 반전 기믹)
    public static bool Flipped;

    public static HitMode Resolve(HitMode mode)
    {
        if (!Flipped) return mode;
        return mode == HitMode.Safe ? HitMode.Toggle : HitMode.Safe;
    }

    // 실제로 적용할 타격 모드: 안전 구역 아이템 중에는 안전 모드, 룰 반전 중에는 반대 모드
    public static HitMode Effective(HitMode stageMode)
    {
        return PlayerEffects.SafeZoneActive ? HitMode.Safe : Resolve(stageMode);
    }

    public static void Reset()
    {
        Flipped = false;
        GameClock.Reset();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnLoad() => Reset();
}
