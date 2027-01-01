using UnityEngine;

// 물들이기 슬라임(GameDesign 6.1, 엘리트): 2.5초마다 반경 3.2 안의 가장 가까운 다른 적에게, 자기 색에 든 원색 중
// 그 적에 없는 것 하나를 더한다(힐러의 반대: 힐러는 아무 원색이나 되돌리고, 물들이기는 제 색만 옮긴다).
// 보스·다른 물들이기·흰색 적은 건드리지 않는다. 느리게 내려온다(프리팹 속도).
public class DyeEnemy : NormalEnemy
{
    [SerializeField] private float _dyeInterval = 2.5f;
    [SerializeField] private float _dyeRadius = 3.2f;

    private float _timer;
    private float _brushTimer;

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _timer = _dyeInterval;
    }

    protected override void Move()
    {
        base.Move();
        UpdateBrush();

        _timer -= Dt;
        if (_timer > 0f) return;
        _timer = _dyeInterval;
        TryDye();
    }

    private void TryDye()
    {
        Enemy best = null;
        ColorType bestPick = ColorType.None;
        float bestDistance = _dyeRadius * _dyeRadius;

        foreach (Enemy enemy in EnemyRegistry.All)
        {
            if (enemy == this || enemy is DyeEnemy || enemy.IsBoss || !enemy.IsInPlay) continue;
            if (enemy.CurrentColor == ColorType.White) continue;

            ColorType pick = PickMissing(enemy.CurrentColor);
            if (pick == ColorType.None) continue;

            float distance = ((Vector2)enemy.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (distance > bestDistance) continue;

            best = enemy;
            bestPick = pick;
            bestDistance = distance;
        }

        if (best == null) return;

        best.Heal(bestPick);
        Juice.Dye(transform.position, best.transform.position, bestPick);
        _brushTimer = 0.35f;
    }

    // 자기 색에 들었고 상대에 없는 원색 하나(여럿이면 무작위).
    private ColorType PickMissing(ColorType target)
    {
        ColorType pick = ColorType.None;
        int seen = 0;
        foreach (ColorType primary in ColorTypeExtensions.Primaries)
        {
            if (!CurrentColor.Has(primary) || target.Has(primary)) continue;
            seen++;
            if (Random.Range(0, seen) == 0) pick = primary;
        }
        return pick;
    }

    // 물들일 때 머리 위 붓이 까딱인다(실제 시간).
    private void UpdateBrush()
    {
        SpriteRenderer brush = Look != null ? Look.Part("Brush") : null;
        if (brush == null) return;
        _brushTimer = Mathf.Max(0f, _brushTimer - Time.deltaTime);
        float angle = Mathf.Sin(_brushTimer / 0.35f * Mathf.PI) * 28f;
        brush.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
