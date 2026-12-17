// 보스 종류마다의 고유 패턴(GameDesign 6.1.1). BossEnemy가 Configure에서 보스 종류로 하나 만들고,
// 매 프레임(Move)과 껍질이 깨질 때(OnShellBroken) 부른다. 패턴이 없는 보스는 기본 규칙(흔들기·탄·소환·무적)만 쓴다.
public abstract class BossPattern
{
    protected BossEnemy Boss { get; private set; }

    public static BossPattern Create(BossType type, BossEnemy boss)
    {
        BossPattern pattern = type switch
        {
            BossType.Beach => new BeachRollPattern(),
            BossType.BigShooter => new TwinBarrelPattern(),
            BossType.Meadow => new SeedPlantPattern(),
            BossType.Hill => new HoneyShieldPattern(),
            BossType.Night => new StarLaserPattern(),
            _ => null
        };
        if (pattern != null) pattern.Boss = boss;
        return pattern;
    }

    // 껍질이 깨졌다(남은 껍질이 있을 때만). true를 돌려주면 껍질 직후의 무적을 주지 않는다.
    public virtual bool OnShellBroken() => false;

    // 이번 프레임의 움직임을 패턴이 맡으면 true(그동안 흔들기·색 재생·탄·소환을 쉰다). dt는 적 시계.
    public virtual bool Move(float dt) => false;

    // 졸개의 색을 바꾼다(씨앗은 원색). planned는 기본 규칙이 고른 색이다.
    public virtual ColorType MinionColor(EnemyKind kind, ColorType planned) => planned;

    // 졸개를 부른 직후(자리·씨앗 등).
    public virtual void OnMinionSpawned(Enemy minion, int index) { }

    // 탄이 나가는 자리(월드). 기본은 보스 가운데다.
    public virtual UnityEngine.Vector2 FireOrigin() => Boss.transform.position;
}
