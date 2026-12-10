using System;
using System.Collections.Generic;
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

public enum HitMode
{
    Safe,   // 탄 색이 있으면 제거, 없으면 무시
    Toggle  // 탄 색이 있으면 제거, 없으면 추가
}

public static class ColorTypeExtensions
{
    public static readonly IReadOnlyList<ColorType> Primaries = new[] { ColorType.Red, ColorType.Green, ColorType.Blue };

    public static bool Has(this ColorType colorType, ColorType bits) => (colorType & bits) != ColorType.None;

    // None이면 처치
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
