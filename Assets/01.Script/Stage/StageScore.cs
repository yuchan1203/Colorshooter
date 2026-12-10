using UnityEngine;

// 판 하나의 점수와 별 평가용 피격 수를 센다. 별 3개 콤보 조건을 채우면 한 번 알리고, 피니시 연출 자리(마지막 처치)를 기억한다.
public class StageScore
{
    private readonly int _scorePerColorBit;
    private readonly int _comboGoal;
    private bool _comboGoalReached;
    private bool _lastKillBig;
    private int _lastKillFrame = -1;

    public int Score { get; private set; }
    // 별 평가용 피격 횟수(방어막으로 막은 피격은 제외)
    public int HitsTaken { get; private set; }
    // 피니시 연출 자리: 마지막으로 처치된 적. 보스가 쓰러질 때 함께 터진 졸개가 덮어쓰지 않게 보스 처치를 우선한다.
    public bool HasLastKill { get; private set; }
    public Vector2 LastKillPos { get; private set; }
    // 피니시가 큰 적(보스) 처치인가. 피니시 연출이 커지고 결과 팝업이 조금 늦게 뜬다.
    public bool FinishBig => HasLastKill && _lastKillBig;

    public StageScore(int scorePerColorBit, int comboGoal)
    {
        _scorePerColorBit = scorePerColorBit;
        _comboGoal = comboGoal;
    }

    public void AddHit() => HitsTaken++;

    public void AddKill(Enemy enemy)
    {
        Score += enemy.InitialColor.BitCount() * enemy.ScoreMultiplier * _scorePerColorBit;

        // 별 3개 콤보 조건(피격 0 + 최대 콤보)을 채운 순간을 한 번 알린다.
        if (!_comboGoalReached && HitsTaken == 0 && _comboGoal > 0 && ComboTracker.Max >= _comboGoal)
        {
            _comboGoalReached = true;
            Juice.Sfx(SfxId.ComboGoal);
        }

        bool big = enemy.ScoreMultiplier > 1;
        if (HasLastKill && _lastKillBig && !big && _lastKillFrame == Time.frameCount) return;
        HasLastKill = true;
        LastKillPos = enemy.transform.position;
        _lastKillBig = big;
        _lastKillFrame = Time.frameCount;
    }
}
