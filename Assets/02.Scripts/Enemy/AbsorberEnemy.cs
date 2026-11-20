using UnityEngine;

// 틀린 색을 흡수해 색이 늘어나는 적. 안전 모드에서는 일반 적과 같다.
public class AbsorberEnemy : NormalEnemy
{
    [SerializeField] private int _absorbBits = 2;

    protected override ColorType ResolveHit(ColorType bulletColor, HitMode mode)
    {
        if (mode == HitMode.Safe) return base.ResolveHit(bulletColor, mode);

        ColorType current = CurrentColor;
        ColorType remaining = current & ~bulletColor;
        ColorType wrong = bulletColor & ~current & ColorType.White;

        if (wrong == ColorType.None) return remaining & ColorType.White;

        // 틀린 색을 우선 흡수하고, 모자라면 아직 없는 다른 색으로 채워 총 _absorbBits개를 더한다.
        ColorType absorbed = ColorType.None;
        int count = 0;
        count = Absorb(wrong, ref absorbed, count);
        count = Absorb(ColorType.White & ~remaining & ~absorbed, ref absorbed, count);

        return (remaining | absorbed) & ColorType.White;
    }

    private int Absorb(ColorType candidates, ref ColorType absorbed, int count)
    {
        ColorType[] primaries = { ColorType.Red, ColorType.Green, ColorType.Blue };
        foreach (ColorType primary in primaries)
        {
            if (count >= _absorbBits) break;
            if ((candidates & primary) == ColorType.None) continue;

            absorbed |= primary;
            count++;
        }
        return count;
    }
}
