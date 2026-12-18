using System;
using System.Collections.Generic;

// Resources/GoalTable.json 전체. SourceHash는 변환할 때의 Docs/Data/Goals 폴더 해시로, 표 파일이 바뀌었는지 알아보는 데 쓴다.
[Serializable]
public class GoalTableData
{
    public string SourceHash;
    public List<GoalRow> Goals = new List<GoalRow>();
    public List<GoalRetired> Retired = new List<GoalRetired>();
}
