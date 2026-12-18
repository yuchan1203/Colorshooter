using System.Collections.Generic;

// 목표 표 파일(Docs/Data/Goals)에 쓰는 한국어 통계 키 이름과 자동 설명 문구. 뜻은 Docs/Data/README.md에 적는다(GameNamesTests가 이름이 빠졌는지 본다).
// 통계 키는 enum 이름(TotalKills)을 그대로 써도 된다.
public static class GoalSheetLabels
{
    // 통계 키가 아니라 종류별 처치 조건(GoalConditionType.KillsByKind)을 고르는 이름
    public const string AllKinds = "모든 적 종류 처치";

    public static readonly Dictionary<string, StatKey> Stats = new Dictionary<string, StatKey>
    {
        { "클리어 스테이지", StatKey.ClearedStages },
        { "플레이 횟수", StatKey.GamesPlayed },
        { "누적 처치", StatKey.TotalKills },
        { "혼합탄 발사", StatKey.MixedShots },
        { "최고 콤보", StatKey.MaxCombo },
        { "별 합계", StatKey.TotalStars },
        { "아이템 획득", StatKey.ItemsCollected },
        { "적 탄 상쇄", StatKey.BulletsCancelled },
        { "노피격 클리어", StatKey.NoHitClears },
        { "연속 클리어", StatKey.ClearStreak },
        { "도형 터뜨리기", StatKey.ShapesPopped },
        { "클리어 횟수", StatKey.GamesCleared },
        { "별 획득", StatKey.StarsEarned },
    };

    // 퀘스트(반복)에 쓸 수 있는 통계 키. 계속 늘기만 하고 끝이 없는 값이다.
    // 최고 기록(최고 콤보)이거나 끝이 있거나(별 합계, 클리어 스테이지) 줄어드는(연속 클리어) 값은 끝없이 이어지지 않아 뺀다.
    public static readonly StatKey[] RepeatStats =
    {
        StatKey.GamesPlayed, StatKey.GamesCleared, StatKey.NoHitClears, StatKey.TotalKills,
        StatKey.BulletsCancelled, StatKey.StarsEarned, StatKey.ItemsCollected,
    };

    // 설명 칸이 비었을 때 쓰는 문구. {0}은 목표.
    private static readonly Dictionary<StatKey, string> Descriptions = new Dictionary<StatKey, string>
    {
        { StatKey.ClearedStages, "스테이지 {0} 클리어" },
        { StatKey.GamesPlayed, "게임 {0}회 플레이" },
        { StatKey.TotalKills, "적 {0}마리 처치" },
        { StatKey.MixedShots, "혼합탄 {0}발 발사" },
        { StatKey.MaxCombo, "한 판 최대 콤보 {0} 달성" },
        { StatKey.TotalStars, "별 {0}개 모으기" },
        { StatKey.ItemsCollected, "아이템 {0}개 획득" },
        { StatKey.BulletsCancelled, "적 탄 {0}개 상쇄" },
        { StatKey.NoHitClears, "피격 0회로 {0}번 클리어" },
        { StatKey.ClearStreak, "게임오버 없이 연속 {0}번 클리어" },
        { StatKey.ShapesPopped, "메인 화면의 도형 {0}개 터뜨리기" },
        { StatKey.GamesCleared, "스테이지 {0}번 클리어" },
        { StatKey.StarsEarned, "별 {0}개 획득" },
    };

    // 한국어 이름 또는 enum 이름(TotalKills). 숫자("3")나 정의되지 않은 값은 받지 않는다.
    public static bool TryStat(string text, out StatKey key)
    {
        if (Stats.TryGetValue(text, out key)) return true;
        return EnumNames.TryParse(text, out key);
    }

    public static string Label(StatKey key)
    {
        foreach (KeyValuePair<string, StatKey> pair in Stats)
        {
            if (pair.Value == key) return pair.Key;
        }
        return key.ToString();
    }

    public static string AutoDescription(StatKey key, int target)
    {
        return Descriptions.TryGetValue(key, out string format) ? string.Format(format, target.ToString("N0")) : $"{Label(key)} {target:N0}";
    }

    // 설명 문구의 틀(N = 목표). 표 파일에 쓸 수 있는 이름 문서(Goals.md)에 보인다.
    public static string Template(StatKey key) => Descriptions.TryGetValue(key, out string format) ? format.Replace("{0}", "N") : $"{Label(key)} N";

    public static string AllKindsDescription(int target)
    {
        return $"모든 적 종류 처치 (일반 각 {target:N0}마리, 엘리트 각 {GoalCatalog.EliteTarget(target):N0}마리, 보스 {GoalCatalog.BossTarget(target):N0}번)";
    }
}
