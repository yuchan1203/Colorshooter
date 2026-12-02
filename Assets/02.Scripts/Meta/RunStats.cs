using UnityEngine;

// 한 판(스테이지 1회 도전) 동안의 기록. StageManager가 만들고, 끝나면 StageSettlement로 정산한다.
public class RunStats
{
    public readonly int StageIndex;

    public int Kills;
    public int HitsTaken;
    public int MaxCombo;
    public int BulletsCancelled;
    public int ShotsFired;
    public int MixedShots;
    public int ItemsCollected;
    public int WrongColorHits;
    public int HpLeft;
    public float Duration;

    // 정산 때 채워진다.
    public bool Cleared;
    public bool FirstClear;
    public int Stars;
    public int NewStars;

    private bool _attached;

    public RunStats(int stageIndex)
    {
        StageIndex = stageIndex;
    }

    public bool NoHit => HitsTaken == 0;

    public void Attach()
    {
        if (_attached) return;
        _attached = true;
        Enemy.Killed += OnKilled;
        Enemy.WrongColorHit += OnWrongColorHit;
        EnemyBullet.Cancelled += OnCancelled;
        PlayerAttack.Fired += OnFired;
        ItemPickup.Collected += OnCollected;
    }

    public void Detach()
    {
        if (!_attached) return;
        _attached = false;
        Enemy.Killed -= OnKilled;
        Enemy.WrongColorHit -= OnWrongColorHit;
        EnemyBullet.Cancelled -= OnCancelled;
        PlayerAttack.Fired -= OnFired;
        ItemPickup.Collected -= OnCollected;
    }

    private void OnKilled(Enemy enemy) => Kills++;
    private void OnWrongColorHit(Enemy enemy) => WrongColorHits++;
    private void OnCancelled(EnemyBullet bullet) => BulletsCancelled++;
    private void OnCollected(ItemType type) => ItemsCollected++;

    private void OnFired(ColorType color)
    {
        ShotsFired++;
        if (color.BitCount() >= 2) MixedShots++;
    }

    public override string ToString()
    {
        return $"Stage {StageIndex + 1} cleared={Cleared} kills={Kills} hits={HitsTaken} combo={MaxCombo} " +
               $"cancel={BulletsCancelled} shots={ShotsFired} mixed={MixedShots} items={ItemsCollected} " +
               $"wrong={WrongColorHits} hp={HpLeft} time={Duration:F1}s stars={Stars}(+{NewStars})";
    }
}
