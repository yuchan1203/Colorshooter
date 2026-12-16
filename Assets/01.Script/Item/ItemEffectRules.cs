using System;
using System.Collections.Generic;
using UnityEngine;

// 아이템 효과의 계산 규칙(GameDesign 6.2 효과 세부). 게임 상태를 건드리지 않는 순수 함수라 ItemEffectTests가 시험한다.
public static class ItemEffectRules
{
    private static readonly ColorType[] Primaries = { ColorType.Red, ColorType.Green, ColorType.Blue };

    // 색 지우기 효과가 지울 원색: 화면의 적에게 있는 원색 중 서로 다른 amount개(있는 색이 모자라면 있는 만큼),
    // 적이 없으면 세 원색 중에서 고른다. range(n)은 0 이상 n 미만의 정수를 돌려준다. 결과는 빨강·초록·파랑 순서다.
    public static List<ColorType> PickColors(IEnumerable<ColorType> enemyColors, int amount, Func<int, int> range)
    {
        ColorType present = ColorType.None;
        foreach (ColorType color in enemyColors) present |= color;
        present &= ColorType.White;

        List<ColorType> candidates = new List<ColorType>();
        foreach (ColorType primary in Primaries)
        {
            if (present == ColorType.None || (present & primary) != 0) candidates.Add(primary);
        }

        ColorType picked = ColorType.None;
        for (int i = 0; i < amount && candidates.Count > 0; i++)
        {
            int index = Mathf.Clamp(range(candidates.Count), 0, candidates.Count - 1);
            picked |= candidates[index];
            candidates.RemoveAt(index);
        }

        List<ColorType> result = new List<ColorType>();
        foreach (ColorType primary in Primaries)
        {
            if ((picked & primary) != 0) result.Add(primary);
        }
        return result;
    }

    // 알림에 쓰는 색 목록: "빨강, 파랑"
    public static string ColorNames(IReadOnlyList<ColorType> colors)
    {
        List<string> names = new List<string>();
        foreach (ColorType color in colors) names.Add(color.ToKoreanName());
        return string.Join(", ", names);
    }

    // 같은 효과는 하나를 나눠 쓴다: 새로 먹어도 남은 시간이 짧아지지 않고, 긴 쪽을 따른다.
    public static float Extend(float remaining, float duration) => Mathf.Max(remaining, duration);

    // 최대 체력 효과: 최대 체력을 limit까지 amount 늘리고 늘어난 칸도 채운다. 이미 limit이면 amount만큼 회복만 한다.
    public static void GrowMaxHealth(int max, int current, int amount, int limit, out int newMax, out int newCurrent)
    {
        newMax = Mathf.Max(max, Mathf.Min(max + amount, limit));
        int added = newMax - max;
        newCurrent = added > 0 ? current + added : Mathf.Min(current + amount, max);
    }
}
