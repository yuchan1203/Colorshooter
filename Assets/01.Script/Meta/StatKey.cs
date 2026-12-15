// Stat 조건이 읽는 누적 값. 값은 GoalTracker.ReadStat 한 곳에서 읽는다.
public enum StatKey
{
    GamesPlayed,
    TotalKills,
    MixedShots,
    MaxCombo,
    TotalStars,
    ItemsCollected,
    BulletsCancelled,
    NoHitClears,
    ClearStreak,
    ShapesPopped,
    ClearedStages,  // 클리어한 캠페인 스테이지 수
    GamesCleared,   // 클리어한 판 수(같은 스테이지 반복 포함)
    StarsEarned     // 클리어한 판마다 받은 별의 누적 합
}
