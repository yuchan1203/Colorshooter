using UnityEngine;

public static class GameRules
{
    // 혼합탄(여러 키를 함께 눌러 섞은 색을 쏘기)을 쓰는가. 지금은 쓰지 않는다(GameDesign 3.1).
    // 업그레이드로 되살리면 StageUpgrades가 판마다 켠다(GameDesign 10장 열린 질문).
    public static bool MixedShots { get; set; }

    // 실제로 적용할 타격 모드: 안전 구역 아이템 중에는 안전 모드
    public static HitMode Effective(HitMode stageMode)
    {
        return PlayerEffects.SafeZoneActive ? HitMode.Safe : stageMode;
    }

    public static void Reset()
    {
        GameClock.Reset();
        MixedShots = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnLoad() => Reset();
}
