using System;
using System.Collections.Generic;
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
    public readonly int[] KillsByKind = new int[EnemyKindCount];
    public readonly bool[] SeenKinds = new bool[EnemyKindCount];   // 화면에 나타난 종류(도감 8.11)
    public string BossName = string.Empty;                         // 이 판의 보스. 보스가 없으면 빈 문자열
    public readonly HashSet<ItemType> SeenItems = new HashSet<ItemType>();       // 화면에 떨어진 아이템(아이템 도감 8.11.1)
    public readonly HashSet<ItemType> CollectedItems = new HashSet<ItemType>();  // 먹은 아이템

    // 업적 판정용 스테이지 정보. StageManager가 판 시작 때 채운다.
    public bool IsToggleStage;   // 틀린 색 타격이 페널티가 되는 스테이지(토글)
    public bool IsBossStage;

    public static readonly int EnemyKindCount = Enum.GetValues(typeof(EnemyKind)).Length;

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
        Enemy.Appeared += OnAppeared;
        Enemy.WrongColorHit += OnWrongColorHit;
        EnemyBullet.Cancelled += OnCancelled;
        PlayerAttack.Fired += OnFired;
        ItemPickup.Collected += OnCollected;
        ItemPickup.Appeared += OnItemAppeared;
    }

    public void Detach()
    {
        if (!_attached) return;
        _attached = false;
        Enemy.Killed -= OnKilled;
        Enemy.Appeared -= OnAppeared;
        Enemy.WrongColorHit -= OnWrongColorHit;
        EnemyBullet.Cancelled -= OnCancelled;
        PlayerAttack.Fired -= OnFired;
        ItemPickup.Collected -= OnCollected;
        ItemPickup.Appeared -= OnItemAppeared;
    }

    private void OnKilled(Enemy enemy)
    {
        if (!enemy.CountsAsKill) return;
        Kills++;
        int kind = (int)enemy.Kind;
        if (kind >= 0 && kind < KillsByKind.Length) KillsByKind[kind]++;
    }
    private void OnAppeared(Enemy enemy)
    {
        int kind = (int)enemy.Kind;
        if (kind >= 0 && kind < SeenKinds.Length) SeenKinds[kind] = true;
    }
    private void OnWrongColorHit(Enemy enemy) => WrongColorHits++;
    private void OnCancelled(EnemyBullet bullet) => BulletsCancelled++;
    private void OnCollected(ItemType type)
    {
        ItemsCollected++;
        CollectedItems.Add(type);
    }
    private void OnItemAppeared(ItemType type) => SeenItems.Add(type);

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
