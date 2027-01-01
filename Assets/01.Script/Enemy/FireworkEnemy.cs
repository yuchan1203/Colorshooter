using System.Collections.Generic;
using UnityEngine;

// 폭죽 슬라임(GameDesign 6.1): 처치되면 반경 1.5 안의 다른 적에게서 자기 처음 색에 든 원색을 지운다(틀린 색은 더하지 않는다).
// 이렇게 처치된 적은 점수·콤보를 주고 아이템은 떨어뜨리지 않는다(Enemy.ApplyBlast). 터진 폭죽이 다른 폭죽을 처치하면 이어서 터진다.
public class FireworkEnemy : NormalEnemy
{
    [SerializeField] private float _blastRadius = 1.5f;

    private Transform _spark;

    protected override void Move()
    {
        base.Move();
        if (_spark == null)
        {
            SpriteRenderer part = Look != null ? Look.Part("Spark") : null;
            if (part == null) return;
            _spark = part.transform;
        }
        // 심지 불꽃이 타닥거린다(연출이라 실제 시간).
        float flicker = 1f + Mathf.Sin(Time.time * 37f) * 0.15f + Mathf.Sin(Time.time * 23f + 1f) * 0.1f;
        _spark.localScale = Vector3.one * flicker;
        _spark.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 19f) * 20f);
    }

    protected override void HandleDeath()
    {
        Vector2 center = transform.position;
        ColorType blast = InitialColor;
        base.HandleDeath();

        Juice.ShellBreak(center);
        Juice.Split(center, blast, false);
        Juice.Sfx(SfxId.Firework);

        float radius = _blastRadius;
        foreach (Enemy other in new List<Enemy>(EnemyRegistry.All))
        {
            if (other == null || other == this || !other.IsInPlay) continue;
            if (Vector2.Distance(center, other.transform.position) > radius) continue;
            other.ApplyBlast(blast);
        }
    }
}
