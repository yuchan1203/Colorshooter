using UnityEngine;

// 스테이지 진행 시간. 실제 시간에 진행 속도(GameClock.PaceScale)를 곱해 쌓는다. StageManager가 매 프레임 Advance를 부른다.
// 웨이브 간격·룰 반전 주기처럼 "스테이지가 얼마나 빨리 흘러가나"에 속하는 대기는 WaitForSeconds 대신 Wait를 쓴다.
public static class StageClock
{
    public static float Time { get; private set; }

    public static void Advance(float deltaTime)
    {
        Time += deltaTime * GameClock.PaceScale;
    }

    public static void Reset()
    {
        Time = 0f;
    }

    // 스테이지 시간으로 seconds초 기다린다.
    public static CustomYieldInstruction Wait(float seconds)
    {
        float until = Time + seconds;
        return new WaitUntil(() => Time >= until);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnLoad() => Reset();
}
