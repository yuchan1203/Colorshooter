using UnityEngine;

// 보스 탄 모양: 부채꼴(단계마다 1 → 3 → 5발), 조준탄(늘 한 발). 데이터에 숫자로 저장된다.
public enum BossShot { Fan = 0, Aimed = 1 }

// 보스의 탄 발사. 껍질이 줄수록 간격이 짧아지고 부채꼴 탄이 1 → 3 → 5발로 늘어난다. 시간은 적 시계다.
public class BossGun
{
    private const int MaxPhase = 2;

    private readonly BossEnemy _boss;
    private readonly GameObject _bulletPrefab;
    private readonly float _bulletSpeed;
    private readonly float _fanAngle;
    private float _interval;
    private BossShot _shot = BossShot.Fan;
    private float _timer;

    public BossGun(BossEnemy boss, GameObject bulletPrefab, float interval, float bulletSpeed, float fanAngle)
    {
        _boss = boss;
        _bulletPrefab = bulletPrefab;
        _interval = interval;
        _bulletSpeed = bulletSpeed;
        _fanAngle = fanAngle;
    }

    // interval이 0이면 쏘지 않는다.
    public void Configure(float interval, BossShot shot)
    {
        _interval = interval;
        _shot = shot;
        Restart();
    }

    public void Restart() => _timer = _interval;

    // 껍질이 깨진 뒤에는 오래 기다리지 않고 쏜다.
    public void Hurry() => _timer = Mathf.Min(_timer, 1f);

    public void Tick(float dt, BossPattern pattern)
    {
        if (_bulletPrefab == null || _interval <= 0f) return;

        _timer -= dt;
        if (_timer > 0f) return;

        int phase = Mathf.Min(_boss.Phase, MaxPhase);
        _timer = _interval * (1f - 0.2f * phase);

        int bulletCount = _shot == BossShot.Aimed ? 1 : 1 + phase * 2;
        Vector2 origin = pattern != null ? pattern.FireOrigin() : (Vector2)_boss.transform.position;
        Transform target = _boss.Target;
        Vector2 aim = target != null && ((Vector2)target.position - origin).sqrMagnitude > 0.01f
            ? ((Vector2)target.position - origin).normalized : Vector2.down;
        float baseAngle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;

        for (int i = 0; i < bulletCount; i++)
        {
            float offset = (i - (bulletCount - 1) * 0.5f) * _fanAngle;
            float rad = (baseAngle + offset) * Mathf.Deg2Rad;
            Vector2 velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * _bulletSpeed;
            EnemyBullet.Fire(_bulletPrefab, BossEnemy.RandomColor(), velocity, origin, _boss.HitMode);
        }
        Juice.Sfx(SfxId.EnemyShot, 0.85f);
    }
}
