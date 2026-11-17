using UnityEngine;

// 힐러. 주기적으로 가까운 다른 적에게 색 한 비트를 되돌려준다. 우선 처치 대상.
// 자신은 느리게 내려오고, 보스와 다른 힐러는 치료하지 않는다.
public class MedicEnemy : NormalEnemy
{
    [SerializeField] private float _healInterval = 3f;
    [SerializeField] private float _healRadius = 3.2f;

    private float _timer;

    protected override void Awake()
    {
        base.Awake();
        AttachBadge("+", new Color(0.05f, 0.45f, 0.1f));
    }

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _timer = _healInterval;
    }

    protected override void Move()
    {
        base.Move();

        _timer -= Dt;
        if (_timer > 0f) return;

        _timer = _healInterval;
        TryHeal();
    }

    private void TryHeal()
    {
        Enemy best = null;
        float bestDistance = _healRadius * _healRadius;

        Enemy[] enemies = FindObjectsByType<Enemy>(FindObjectsSortMode.None);
        foreach (Enemy enemy in enemies)
        {
            if (enemy == this || enemy is MedicEnemy || enemy is BossEnemy) continue;
            if (enemy.CurrentColor == ColorType.White) continue;

            float distance = ((Vector2)enemy.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (distance > bestDistance) continue;

            best = enemy;
            bestDistance = distance;
        }

        if (best == null) return;

        // 빠져 있는 원색 중 하나를 무작위로 되돌린다.
        ColorType missing = ColorType.White & ~best.CurrentColor;
        ColorType[] primaries = { ColorType.Red, ColorType.Green, ColorType.Blue };
        ColorType pick = ColorType.None;
        int seen = 0;
        foreach (ColorType primary in primaries)
        {
            if ((missing & primary) == ColorType.None) continue;
            seen++;
            if (Random.Range(0, seen) == 0) pick = primary;
        }

        if (pick == ColorType.None) return;

        best.Heal(pick);
        Juice.MedicHeal(transform.position, best.transform.position);
    }
}
