// 목표 조건의 형태. 새 형태를 추가하면 GoalTracker의 판정·진행도 함수에만 손댄다.
public enum GoalConditionType
{
    Stat,       // 누적 값 >= 목표값 (StatKey로 값을 고른다)
    Campaign,   // 클리어 스테이지 수 >= 목표값
    Run,        // 클리어한 한 판의 기록 판정
    KillsByKind // 모든 적 종류의 누적 처치 수가 각각 기준 이상
}
