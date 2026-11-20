using UnityEngine;

// 탄으로 연속 처치한 콤보를 센다. 최대 콤보는 별 평가에 쓰인다.
public static class ComboTracker
{
    private const float Window = 2f;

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
        if (Time.time - _lastKillTime > Window) Current = 0;

        _lastKillTime = Time.time;
        Current++;
        if (Current > Max) Max = Current;
        return Current;
    }

    public static void Break()
    {
        Current = 0;
    }
}
