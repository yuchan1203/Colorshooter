using UnityEngine;

// 탄으로 연속 처치한 콤보를 센다. 최대 콤보는 별 평가에 쓰인다.
// 판정 시간은 스테이지 시간(StageClock)으로 재서, 진행 속도가 느려져 적이 늦게 나와도 콤보가 더 쉽게 끊기지 않는다.
public static class ComboTracker
{
    private const float Window = 2f;

    private static float Now => StagePacingConfig.Instance.ScaleComboWindow ? StageClock.Time : Time.time;

    private static float _lastKillTime;

    public static int Current { get; private set; }
    public static int Max { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetStage()
    {
        Current = 0;
        Max = 0;
        _lastKillTime = float.NegativeInfinity;
    }

    // 처치를 기록하고 갱신된 콤보를 돌려준다. 마지막 처치 후 Window초가 지났으면 1부터 다시 센다.
    public static int RegisterKill()
    {
        float now = Now;
        if (now - _lastKillTime > Window) Current = 0;

        _lastKillTime = now;
        Current++;
        if (Current > Max) Max = Current;
        return Current;
    }

    public static void Break()
    {
        Current = 0;
    }
}
