using UnityEngine;

// 보스의 졸개 소환. 2마리씩 부르고, 종류를 고를 수 있으며, 쌍둥이는 둘이 짝이 되도록 같은 색으로 부른다. 시간은 적 시계다.
public class BossSummoner
{
    private const int GroupSize = 2;

    private readonly BossEnemy _boss;
    private float _interval;
    private int _maxMinions;
    private GameObject[] _minions;
    private float _timer;

    public BossSummoner(BossEnemy boss, float interval, int maxMinions)
    {
        _boss = boss;
        _interval = interval;
        _maxMinions = maxMinions;
    }

    // interval이 0이면 부르지 않는다. minions(졸개 프리팹)가 비면 일반 적을 부른다.
    public void Configure(float interval, int maxMinions, GameObject[] minions)
    {
        _interval = interval;
        _maxMinions = maxMinions;
        _minions = minions;
        Restart();
    }

    // 첫 소환은 간격의 절반 만에 한다.
    public void Restart() => _timer = _interval * 0.5f;

    public void Tick(float dt, BossPattern pattern)
    {
        if (_boss.Spawner == null || _interval <= 0f) return;

        _timer -= dt;
        if (_timer > 0f) return;

        _timer = _interval;
        if (EnemyRegistry.All.Count >= _maxMinions) return;

        GameObject prefab = _minions != null && _minions.Length > 0 ? _minions[Random.Range(0, _minions.Length)] : null;
        Enemy minion = prefab != null ? prefab.GetComponent<Enemy>() : null;
        EnemyKind kind = minion != null ? minion.Kind : EnemyKind.Normal;
        ColorType shared = BossEnemy.RandomColor();
        for (int i = 0; i < GroupSize; i++)
        {
            ColorType color = kind == EnemyKind.Elite ? ColorType.White
                : kind == EnemyKind.Twin ? shared
                : BossEnemy.RandomColor();
            if (pattern != null) color = pattern.MinionColor(kind, color);
            Enemy spawned = _boss.Spawner.Spawn(kind, color, _boss.HitMode, 1f, prefab);
            if (spawned != null && pattern != null) pattern.OnMinionSpawned(spawned, i);
        }
    }
}
