using UnityEngine;

// 주기적으로 가까운 적에게 색 한 비트를 되돌려주는 적. 보스와 다른 힐러는 치료하지 않는다.
public class MedicEnemy : NormalEnemy
{
    [SerializeField] private float _healInterval = 3f;
    [SerializeField] private float _healRadius = 3.2f;

    private const float HaloBounceTime = 0.35f;

    private float _timer;
    private float _haloTimer;
    private Vector3 _haloBase;
    private bool _haloBaseSet;

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _timer = _healInterval;
    }

    protected override void Move()
    {
        base.Move();
        UpdateHalo();

        _timer -= Dt;
        if (_timer > 0f) return;

        _timer = _healInterval;
        TryHeal();
    }

    private void TryHeal()
    {
        Enemy best = null;
        float bestDistance = _healRadius * _healRadius;

        foreach (Enemy enemy in EnemyRegistry.All)
        {
            if (enemy == this || enemy is MedicEnemy || enemy.IsBoss) continue;
            if (enemy.CurrentColor == ColorType.White) continue;

            float distance = ((Vector2)enemy.transform.position - (Vector2)transform.position).sqrMagnitude;
            if (distance > bestDistance) continue;

            best = enemy;
            bestDistance = distance;
        }

        if (best == null) return;

        ColorType pick = ColorType.None;
        int seen = 0;
        foreach (ColorType primary in ColorTypeExtensions.Primaries)
        {
            if (best.CurrentColor.Has(primary)) continue;
            seen++;
            if (Random.Range(0, seen) == 0) pick = primary;
        }

        if (pick == ColorType.None) return;

        best.Heal(pick);
        Juice.MedicHeal(transform.position, best.transform.position);
        _haloTimer = HaloBounceTime;
    }

    // 회복할 때 머리 위 고리가 들썩인다(실제 시간).
    private void UpdateHalo()
    {
        SpriteRenderer halo = Look != null ? Look.Part("Halo") : null;
        if (halo == null) return;

        if (!_haloBaseSet)
        {
            _haloBase = halo.transform.localPosition;
            _haloBaseSet = true;
        }

        float bump = 0f;
        if (_haloTimer > 0f)
        {
            _haloTimer -= Time.deltaTime;
            bump = Mathf.Sin(Mathf.Clamp01(1f - _haloTimer / HaloBounceTime) * Mathf.PI);
        }
        halo.transform.localPosition = _haloBase + Vector3.up * (0.05f * bump);
        halo.transform.localScale = Vector3.one * (1f + 0.18f * bump);
    }
}
