// 스테이지 클리어 결과(별, 점수)
public readonly struct StageResult
{
    public readonly int Stars;
    public readonly int Score;
    public readonly int HitsTaken;
    public readonly int MaxCombo;
    public readonly int ComboGoal;
    public readonly bool IsNewBest;
    public readonly int BestScore;

    // 별: 클리어 1, 피격 0회 +1, 피격 0회이면서 최대 콤보가 목표 이상 +1
    public StageResult(int score, int hitsTaken, int maxCombo, int comboGoal, bool isNewBest, int bestScore)
    {
        Score = score;
        HitsTaken = hitsTaken;
        MaxCombo = maxCombo;
        ComboGoal = comboGoal;
        IsNewBest = isNewBest;
        BestScore = bestScore;

        Stars = 1;
        if (hitsTaken == 0) Stars++;
        if (hitsTaken == 0 && maxCombo >= comboGoal) Stars++;
    }
}
