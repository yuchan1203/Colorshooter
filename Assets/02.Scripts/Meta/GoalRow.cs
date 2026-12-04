using System;

// GoalTable.json의 목표 한 줄. Goals.xlsx를 에디터 임포터(GoalSheetImporter)가 변환해 만든다.
// 조건 종류·통계 키는 enum 이름으로, Detail에는 업적의 한 판 조건식이 들어 있다. Group은 퀘스트 묶음(통계 키 이름)이다.
[Serializable]
public class GoalRow
{
    public string Id;
    public string Kind;
    public string Group;
    public string Title;
    public string Description;
    public int Reward;
    public bool Hidden;
    public string Condition;
    public string Stat;
    public int Target;
    public string Detail;
}
