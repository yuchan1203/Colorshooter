using System;

// 더 이상 쓰지 않는 목표 Id. To가 있으면 저장된 상태를 그 Id로 옮긴다(MetaProfile 불러올 때).
[Serializable]
public class GoalRetired
{
    public string Id;
    public string To;
}
