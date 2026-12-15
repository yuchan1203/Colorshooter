// 목표 조건의 형태. 새 형태는 맨 뒤에 더하고 GoalTracker·GoalCatalog와 에디터 GoalSheet·GoalSheetMarkdown에 함께 더한다(meta-goals.md).
public enum GoalConditionType
{
    Stat,       // 누적 값 >= 목표값 (StatKey로 값을 고른다. 클리어 스테이지 수도 여기에 든다)
    Run,        // 클리어한 한 판의 기록 판정
    KillsByKind, // 모든 적 종류의 누적 처치 수가 각각 목표 이상 (보스는 목표의 1/10)
    Repeat      // 누적 값(StatKey)이 목표(배수)만큼 늘 때마다 한 단계. 끝없이 이어지는 반복 퀘스트
}
