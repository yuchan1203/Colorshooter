using UnityEngine;

// 보스 껍질의 규칙 상태: 남은 수와 색(겉 → 속), 깨진 직후의 무적, 한동안 맞지 않았을 때의 색 재생. 시간은 모두 적 시계다.
public class BossShells
{
    private readonly float _regenDelay;
    private readonly float _regenInterval;
    private ColorType[] _colors;
    private float _invulnerableTimer;
    private float _sinceLastHit;
    private float _regenTimer;

    public int Count { get; private set; }
    public int Left { get; private set; }
    public bool Invulnerable => _invulnerableTimer > 0f;

    // 지금 단계(첫 껍질이 0). 껍질이 깨질 때마다 하나씩 오른다.
    public int Phase => Mathf.Clamp(Count - Left, 0, Count - 1);

    // 지금 껍질의 처음 색. 색 재생은 여기까지만 되살린다.
    public ColorType Color => ColorAt(Phase);

    // 다음 껍질의 색. 마지막 껍질이면 None.
    public ColorType NextColor
    {
        get
        {
            int next = Count - Left + 1;
            return next >= Count ? ColorType.None : ColorAt(next);
        }
    }

    public BossShells(int count, float regenDelay, float regenInterval)
    {
        Count = count;
        _regenDelay = regenDelay;
        _regenInterval = regenInterval;
    }

    public void Configure(int count, ColorType[] colors)
    {
        Count = count;
        _colors = colors;
        Refill();
    }

    public void Refill() => Left = Count;

    // 껍질 한 겹을 깬다. 남은 껍질이 있으면 true.
    public bool Break()
    {
        Left--;
        return Left > 0;
    }

    public void Guard(float seconds) => _invulnerableTimer = seconds;

    public void NoteHit() => _sinceLastHit = 0f;

    public void TickGuard(float dt)
    {
        if (_invulnerableTimer > 0f) _invulnerableTimer -= dt;
    }

    // 이번에 되살릴 원색을 돌려준다(없으면 None).
    public ColorType TickRegen(float dt, bool regen, ColorType current)
    {
        _sinceLastHit += dt;
        if (!regen) return ColorType.None;

        ColorType shell = Color;
        if (_sinceLastHit < _regenDelay || (current & shell) == shell) return ColorType.None;

        _regenTimer -= dt;
        if (_regenTimer > 0f) return ColorType.None;

        _regenTimer = _regenInterval;
        foreach (ColorType primary in ColorTypeExtensions.Primaries)
        {
            if (!current.Has(primary) && shell.Has(primary)) return primary;
        }
        return ColorType.None;
    }

    private ColorType ColorAt(int index)
    {
        return _colors != null && index < _colors.Length && _colors[index] != ColorType.None ? _colors[index] : ColorType.White;
    }
}
