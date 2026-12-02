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
        };
    }

    private static GoalDefinition Stat(string id, string title, string description, StatKey key, int target, int reward)
    {
        return new GoalDefinition
        {
            Id = id, Kind = GoalKind.Quest, Title = title, Description = description, Reward = reward,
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
