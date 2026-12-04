using System;

// 퀘스트·업적 하나의 정의. 목록은 GoalCatalog에 있다. Id는 저장 키이므로 한 번 정하면 바꾸지 않는다.
public class GoalDefinition
{
    public string Id;
    public GoalKind Kind;
    // 같은 묶음의 퀘스트는 단계로 이어진다. 목록 팝업은 아직 받지 않은 가장 앞 단계만 보여 준다. 없으면 null.
    public string Group;
    public string Title;
    public string Description;
    public int Reward;
    public bool IsHidden;

    public GoalConditionType Condition;
    public StatKey Stat;
    public int Target;

    // Run 조건: 클리어한 판의 기록을 받아 달성 여부를 돌려준다.
    public Func<RunStats, bool> RunCheck;

    // KillsByKind 조건: EnemyKind 순서의 종류별 기준 처치 수.
    public int[] KindTargets;
}
