using UnityEngine;

// 감속 아이템용 적/적 탄 속도 배율 (플레이어는 영향 없음)
public static class GameClock
{
    public static float EnemyScale = 1f;
}

public static class GameRules
{
    // 켜지면 스테이지 타격 모드가 반대로 적용된다. (룰 반전 기믹)
    public static bool Flipped;

    public static HitMode Resolve(HitMode mode)
    {
        if (!Flipped) return mode;
        return mode == HitMode.Safe ? HitMode.Toggle : HitMode.Safe;
    }

    public static void Reset()
    {
        Flipped = false;
        GameClock.EnemyScale = 1f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnLoad() => Reset();
}
