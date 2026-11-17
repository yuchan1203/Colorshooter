using UnityEngine;

// 적과 적 탄의 진행 속도 배율. 감속 아이템이 이 값을 낮춘다. (플레이어와 탄은 영향받지 않는다)
public static class GameClock
{
    public static float EnemyScale = 1f;
}

// 스테이지 도중 바뀌는 전역 규칙. 룰 반전 기믹이 사용한다.
public static class GameRules
{
    // 켜져 있으면 스테이지 타격 모드가 반대로 적용된다. (안전 ↔ 토글)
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
