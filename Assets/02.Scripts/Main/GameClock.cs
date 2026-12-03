// 적 시계 배율. 적의 이동·타이머, 적 탄, 레이저 레인이 Time.deltaTime에 곱해 쓴다(플레이어는 영향 없음).
// 감속 아이템(SlowScale)과 진행 속도 보정(PaceScale)이 서로 덮어쓰지 않도록 따로 두고 곱한다.
public static class GameClock
{
    public static float SlowScale { get; set; } = 1f;
    public static float PaceScale { get; set; } = 1f;

    public static float EnemyScale => SlowScale * PaceScale;

    public static void Reset()
    {
        SlowScale = 1f;
        PaceScale = 1f;
    }
}
