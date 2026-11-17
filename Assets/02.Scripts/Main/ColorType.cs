using System;
using UnityEngine;

// R/G/B 3비트 마스크로 색을 표현한다. 2차색은 원색의 합이다.
[Flags]
public enum ColorType
{
    None = 0,
    Red = 1,
    Green = 2,
    Blue = 4,
    Yellow = Red | Green,
    Magenta = Red | Blue,
    Cyan = Green | Blue,
    White = Red | Green | Blue
}

// 탄이 적에게 맞았을 때의 규칙
public enum HitMode
{
    Safe,   // 탄 색이 적에게 있으면 제거, 없으면 아무 일도 없음 (튜토리얼/초보자)
    Toggle  // 탄 색이 있으면 제거, 없으면 추가 (본 스테이지)
}

public static class ColorTypeExtensions
{
    // 적 색(target)에 탄 색(bullet)을 적용한 결과 색을 돌려준다. None이면 처치.
    public static ColorType Apply(this ColorType target, ColorType bullet, HitMode mode)
    {
        ColorType result = mode == HitMode.Toggle
            ? target ^ bullet
            : target & ~bullet;
        return result & ColorType.White;
    }

    public static string ToKoreanName(this ColorType colorType)
    {
        return colorType switch
        {
            ColorType.Red => "빨강",
            ColorType.Green => "초록",
            ColorType.Blue => "파랑",
            ColorType.Yellow => "노랑",
            ColorType.Magenta => "자홍",
            ColorType.Cyan => "청록",
            ColorType.White => "흰색",
            _ => "무색"
        };
    }

    // 색을 이루는 원색 개수 (원색 1, 2차색 2, 흰색 3)
    public static int BitCount(this ColorType colorType)
    {
        int value = (int)colorType & (int)ColorType.White;
        int count = 0;
        while (value != 0)
        {
            count += value & 1;
            value >>= 1;
        }
        return count;
    }

    public static Color ToColor(this ColorType colorType)
    {
        return colorType switch
        {
            ColorType.Red => new Color(1f, 0f, 0f),
            ColorType.Green => new Color(0f, 1f, 0f),
            ColorType.Blue => new Color(0f, 0.25f, 1f),
            ColorType.Yellow => new Color(1f, 1f, 0f),
            ColorType.Magenta => new Color(1f, 0f, 1f),
            ColorType.Cyan => new Color(0f, 1f, 1f),
            ColorType.White => Color.white,
            _ => Color.gray
        };
    }
}
