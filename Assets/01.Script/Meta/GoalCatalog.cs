using System;
using System.Collections.Generic;
using UnityEngine;

// 퀘스트·업적 목록. 원본은 Docs/Data/Goals의 표 파일이고, 에디터 임포터(GoalSheetImporter)가 만든
// 03.Data/GoalTable.json(GameAssets에서 참조)을 읽는다. 목록 순서가 팝업의 표시 순서다. Id는 저장 키이므로 바꾸거나 재사용하지 않는다.
public static class GoalCatalog
{
    private static List<GoalDefinition> _all;
    private static List<GoalRetired> _retired;

    public static IReadOnlyList<GoalDefinition> All
    {
        get
        {
            if (_all == null) Load();
            return _all;
        }
    }

    // 지우거나 옮긴 Id. 옮긴 것은 저장된 상태를 새 Id로 넘긴다(MetaProfile).
    public static IReadOnlyList<GoalRetired> Retired
    {
        get
        {
            if (_retired == null) Load();
            return _retired;
        }
    }

    public static GoalDefinition Find(string id)
    {
        foreach (GoalDefinition goal in All)
        {
            if (goal.Id == id) return goal;
        }
        return null;
    }

    // 표 파일을 다시 변환한 뒤 부른다. 도메인 리로드가 꺼져 있어 캐시가 남기 때문이다. 플레이를 시작할 때도 부른다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reload()
    {
        _all = null;
        _retired = null;
    }

    // JSON 한 줄을 목표 정의로 바꾼다. 임포터도 검증에 같은 함수를 쓴다.
    public static bool TryCreate(GoalRow row, out GoalDefinition goal, out string error)
    {
        goal = null;
        error = null;

        if (!EnumNames.TryParse(row.Kind, out GoalKind kind))
        {
            error = $"종류 '{row.Kind}'를 알 수 없습니다.";
            return false;
        }
        if (!EnumNames.TryParse(row.Condition, out GoalConditionType condition))
        {
            error = $"조건 종류 '{row.Condition}'를 알 수 없습니다.";
            return false;
        }

        goal = new GoalDefinition
        {
            Id = row.Id, Kind = kind,
            Title = row.Title, Description = row.Description, Reward = row.Reward, IsHidden = row.Hidden,
            Condition = condition, Target = row.Target
        };

        switch (condition)
        {
            case GoalConditionType.Stat:
                if (!EnumNames.TryParse(row.Stat, out StatKey stat))
                {
                    error = $"통계 키 '{row.Stat}'를 알 수 없습니다.";
                    return false;
                }
                goal.Stat = stat;
                break;
            case GoalConditionType.Repeat:
                if (!EnumNames.TryParse(row.Stat, out StatKey repeatStat))
                {
                    error = $"통계 키 '{row.Stat}'를 알 수 없습니다.";
                    return false;
                }
                if (row.Target < 1)
                {
                    error = $"반복 퀘스트의 배수는 1 이상이어야 합니다(지금 {row.Target}).";
                    return false;
                }
                goal.Stat = repeatStat;
                break;
            case GoalConditionType.Run:
                if (!RunCondition.TryParse(row.Detail, out Func<RunStats, bool> check, out error)) return false;
                goal.RunCheck = check;
                break;
            case GoalConditionType.KillsByKind:
                goal.KindTargets = KindTargets(row.Target);
                break;
        }
        return true;
    }

    // 등급마다 목표가 다르다(GameDesign 8.4). 시트의 목표는 일반 종류 한 종류당 처치 수이고,
    // 엘리트는 그 2/5(50마리면 20), 보스는 한 판에 한 마리라 1/5(50마리면 10번)다. 폐기한 종류는 0(대상 아님)이다.
    // 종류 수는 실행할 때 정하므로 나중에 적 종류가 늘어도 새 종류에 목표가 붙는다.
    public static int EliteTarget(int each) => Mathf.Max(1, each * 2 / 5);

    public static int BossTarget(int each) => Mathf.Max(1, each / 5);

    private static int[] KindTargets(int each)
    {
        int[] targets = new int[RunStats.EnemyKindCount];
        for (int i = 0; i < targets.Length; i++)
        {
            switch (((EnemyKind)i).Grade())
            {
                case EnemyGrade.Boss: targets[i] = BossTarget(each); break;
                case EnemyGrade.Elite: targets[i] = EliteTarget(each); break;
                default: targets[i] = each; break;
            }
        }
        foreach (EnemyKind retired in GameNames.RetiredEnemies) targets[(int)retired] = 0;
        return targets;
    }

    private static void Load()
    {
        _all = new List<GoalDefinition>();
        _retired = new List<GoalRetired>();

        TextAsset asset = GameAssets.GoalTable;
        if (asset == null)
        {
            Debug.LogError("[GoalCatalog] GameAssets에 목표 표(GoalTable.json)가 연결돼 있지 않습니다. Docs/Data/Goals를 변환하세요(메뉴 ColorShooter/Import Goals).");
            return;
        }

        GoalTableData data = JsonUtility.FromJson<GoalTableData>(asset.text);
        if (data == null) return;

        foreach (GoalRow row in data.Goals)
        {
            if (TryCreate(row, out GoalDefinition goal, out string error)) _all.Add(goal);
            else Debug.LogError($"[GoalCatalog] {row.Id}: {error}");
        }
        if (data.Retired != null) _retired.AddRange(data.Retired);
    }
}
