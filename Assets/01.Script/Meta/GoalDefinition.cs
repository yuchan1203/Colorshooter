using System;

// 퀘스트·업적 하나의 정의. 목록은 GoalCatalog에 있다. Id는 저장 키이므로 한 번 정하면 바꾸지 않는다.
public class GoalDefinition
{
    public string Id;
    public GoalKind Kind;
    public string Title;
    public string Description;
    public int Reward;
    public bool IsHidden;

    public GoalConditionType Condition;
    public StatKey Stat;
    // Repeat 조건에서는 배수다. N단계의 목표는 Target × N이다.
    public int Target;

    // Run 조건: 클리어한 판의 기록을 받아 달성 여부를 돌려준다.
    public Func<RunStats, bool> RunCheck;

    // KillsByKind 조건: EnemyKind 순서의 종류별 기준 처치 수.
    public int[] KindTargets;

    public bool IsRepeat => Condition == GoalConditionType.Repeat;

    // 화면은 Title·Description을 직접 읽지 않고 이 함수를 쓴다. 업적은 step을 무시한다.
    public string TitleAt(int step) => IsRepeat ? $"{Title} {step:N0}" : Title;

    // 반복 퀘스트의 설명은 "적 처치 {0}마리"처럼 목표 자리를 비워 둔 틀이다.
    public string DescriptionAt(int step) => IsRepeat ? string.Format(Description, (Target * (long)step).ToString("N0")) : Description;
}
