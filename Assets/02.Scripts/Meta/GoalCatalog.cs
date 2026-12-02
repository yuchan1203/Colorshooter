using System.Collections.Generic;

// 퀘스트·업적 목록(GameDesign 8.3, 8.4). 목록 순서가 팝업의 표시 순서다.
// 수치를 바꾸면 GameDesign 표도 함께 고친다. Id는 저장 키이므로 바꾸거나 재사용하지 않는다.
public static class GoalCatalog
{
    private static List<GoalDefinition> _all;

    public static IReadOnlyList<GoalDefinition> All => _all ??= Create();

    public static GoalDefinition Find(string id)
    {
        foreach (GoalDefinition goal in All)
        {
            if (goal.Id == id) return goal;
        }
        return null;
    }

    private static List<GoalDefinition> Create()
    {
        return new List<GoalDefinition>
        {
            Stat("Q01", "첫 출격", "게임 1회 플레이", StatKey.GamesPlayed, 1, 30),
            Campaign("Q02", "첫 승리", "스테이지 1 클리어", 1, 50),
            Stat("Q03", "색 지우개", "적 50마리 처치", StatKey.TotalKills, 50, 50),
            Stat("Q04", "섞어 쏘기", "혼합탄 20발 발사", StatKey.MixedShots, 20, 50),
            Campaign("Q05", "순조로운 출발", "스테이지 5 클리어", 5, 100),
            Stat("Q06", "리듬 타기", "한 판 최대 콤보 5 달성", StatKey.MaxCombo, 5, 80),
            Stat("Q07", "별 수집가", "별 15개 모으기", StatKey.TotalStars, 15, 100),
            Stat("Q08", "주워 담기", "아이템 10개 획득", StatKey.ItemsCollected, 10, 80),
            Campaign("Q09", "중간 보스 격파", "스테이지 10 클리어", 10, 200),
            Stat("Q11", "숙련 사수", "적 300마리 처치", StatKey.TotalKills, 300, 100),
            Stat("Q12", "흠집 없이", "스테이지 1개를 피격 0회로 클리어", StatKey.NoHitClears, 1, 100),
            Campaign("Q13", "막바지", "스테이지 15 클리어", 15, 200),
            // 탄 상쇄는 15번 스테이지부터 나오므로 Q13 뒤에 보여 준다.
            Stat("Q10", "맞불", "적 탄 30개 상쇄", StatKey.BulletsCancelled, 30, 100),
            Stat("Q14", "별 모으기", "별 30개 모으기", StatKey.TotalStars, 30, 150),
            Stat("Q15", "단골", "게임 30회 플레이", StatKey.GamesPlayed, 30, 150),
            Stat("Q16", "백전노장", "적 1,000마리 처치", StatKey.TotalKills, 1000, 200),
            Campaign("Q17", "색을 되찾다", "스테이지 20 클리어", 20, 500),

            // 업적. 한 판 조건은 스테이지를 클리어한 판에서만 판정한다. StageIndex는 0부터 센다.
            Stat("A01", "완벽주의자", "모든 스테이지 별 3개 (60개)", StatKey.TotalStars, CampaignProgress.TotalStages * 3, 1000, GoalKind.Achievement),
            Run("A02", "무결점 피날레", "스테이지 20을 피격 0회로 클리어", 600, r => r.StageIndex == 19 && r.HitsTaken == 0),
            Run("A03", "오발 금지", "스테이지 11 이상을 틀린 색 타격 0회로 클리어", 500,
                r => r.StageIndex >= 10 && r.IsToggleStage && r.WrongColorHits == 0),
            Run("A04", "콤보 장인", "한 판 최대 콤보 20", 500, r => r.MaxCombo >= 20),
            Run("A05", "순수한 빛", "혼합탄 없이 스테이지 15 이상 클리어", 400,
                r => r.StageIndex >= 14 && r.MixedShots == 0 && r.ShotsFired > 0),
            Run("A06", "맨손", "아이템 없이 스테이지 15 이상 클리어", 400, r => r.StageIndex >= 14 && r.ItemsCollected == 0),
            Run("A07", "벼랑 끝", "남은 HP 1로 보스 스테이지 클리어", 300, r => r.IsBossStage && r.HpLeft == 1, hidden: true),
            Run("A08", "탄막 파괴자", "한 판에 적 탄 50개 상쇄", 400, r => r.BulletsCancelled >= 50),
            Stat("A09", "무패 행진", "게임오버 없이 연속 10번 클리어", StatKey.ClearStreak, 10, 500, GoalKind.Achievement),
            Stat("A10", "색의 지배자", "적 10,000마리 처치", StatKey.TotalKills, 10000, 500, GoalKind.Achievement),
            new GoalDefinition
            {
                Id = "A11", Kind = GoalKind.Achievement, Title = "만물 박사",
                Description = "모든 적 종류 각 100마리 처치 (보스 10)", Reward = 500,
                Condition = GoalConditionType.KillsByKind, KindTargets = KindTargets(100, boss: 10)
            },
            // 메인 화면 배경 도형 놀이(GameDesign 8.8). 터뜨린 수는 메인 화면에서 바로 저장된다.
            Stat("A12", "딴짓의 달인", "메인 화면의 도형 100개 터뜨리기", StatKey.ShapesPopped, 100, 300,
                GoalKind.Achievement, hidden: true),
        };
    }

    private static int[] KindTargets(int each, int boss)
    {
        int[] targets = new int[RunStats.EnemyKindCount];
        for (int i = 0; i < targets.Length; i++) targets[i] = each;
        targets[(int)EnemyKind.Boss] = boss;
        return targets;
    }

    private static GoalDefinition Run(string id, string title, string description, int reward,
        System.Func<RunStats, bool> check, bool hidden = false)
    {
        return new GoalDefinition
        {
            Id = id, Kind = GoalKind.Achievement, Title = title, Description = description, Reward = reward,
            IsHidden = hidden, Condition = GoalConditionType.Run, RunCheck = check
        };
    }

    private static GoalDefinition Stat(string id, string title, string description, StatKey key, int target, int reward,
        GoalKind kind = GoalKind.Quest, bool hidden = false)
    {
        return new GoalDefinition
        {
            Id = id, Kind = kind, Title = title, Description = description, Reward = reward, IsHidden = hidden,
            Condition = GoalConditionType.Stat, Stat = key, Target = target
        };
    }

    private static GoalDefinition Campaign(string id, string title, string description, int stages, int reward)
    {
        return new GoalDefinition
        {
            Id = id, Kind = GoalKind.Quest, Title = title, Description = description, Reward = reward,
            Condition = GoalConditionType.Campaign, Target = stages
        };
    }
}
