// 무지개의 주인(최종 보스): 껍질 단계마다 막 보스의 패턴을 하나씩 쓴다.
// 첫 껍질은 씨앗 심기, 둘째는 꿀방울 방패, 셋째(그 뒤)는 별 레이저와 색 재생(시트와 상관없이 켠다).
public class RainbowPattern : BossPattern
{
    private readonly BossPattern[] _stages = { new SeedPlantPattern(), new HoneyShieldPattern(), new StarLaserPattern() };
    private int _current = -1;

    private BossPattern Current
    {
        get
        {
            int index = UnityEngine.Mathf.Clamp(Boss.Phase, 0, _stages.Length - 1);
            if (index != _current)
            {
                if (_current >= 0) _stages[_current].Stop();
                _current = index;
                _stages[index].Attach(Boss);
            }
            return _stages[_current];
        }
    }

    public override bool Move(float dt) => Current.Move(dt);
    public override ColorType MinionColor(EnemyKind kind, ColorType planned) => Current.MinionColor(kind, planned);
    public override void OnMinionSpawned(Enemy minion, int index) => Current.OnMinionSpawned(minion, index);
    public override bool Regen(bool sheet) => Current is StarLaserPattern;
}
