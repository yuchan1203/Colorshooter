using System.Collections.Generic;
using UnityEngine;

// 분열형. 처치되면 처음 색을 이루는 원색 개수만큼 작은 적으로 쪼개진다. (노랑 → 빨강 + 초록)
// 폭탄 같은 아이템으로 처치되면 쪼개지지 않는다. (연쇄 방지)
public class SplitterEnemy : NormalEnemy
{
    [SerializeField] private float _childSpeedBoost = 1.15f;
    [SerializeField] private float _childSpread = 0.7f;

    protected override void Awake()
    {
        base.Awake();
        AttachBadge("÷", new Color(0.1f, 0.1f, 0.1f));
    }

    protected override void HandleDeath()
    {
        Vector3 position = transform.position;
        ColorType initial = InitialColor;
        bool byItem = KilledByItem;
        float speed = SpeedMultiplier;
        HitMode mode = HitMode;

        base.HandleDeath();

        if (byItem || initial.BitCount() < 2) return;

        EnemySpawner spawner = FindFirstObjectByType<EnemySpawner>();
        if (spawner == null) return;

        List<ColorType> parts = new List<ColorType>(3);
        if ((initial & ColorType.Red) != ColorType.None) parts.Add(ColorType.Red);
        if ((initial & ColorType.Green) != ColorType.None) parts.Add(ColorType.Green);
        if ((initial & ColorType.Blue) != ColorType.None) parts.Add(ColorType.Blue);

        float limit = spawner.MaxPositionX + 0.5f;
        for (int i = 0; i < parts.Count; i++)
        {
            float offset = (i - (parts.Count - 1) * 0.5f) * _childSpread;
            float x = Mathf.Clamp(position.x + offset, -limit, limit);
            spawner.SpawnWorld(EnemyKind.Normal, parts[i], mode, speed * _childSpeedBoost, new Vector2(x, position.y));
        }

        Juice.Split(position, initial);
    }
}
