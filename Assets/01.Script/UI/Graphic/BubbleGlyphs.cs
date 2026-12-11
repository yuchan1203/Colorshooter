using System.Collections.Generic;
using UnityEngine;

// 메인 로고의 버블 글자 뼈대(GameDesign 8.1). 글꼴 없이 뼈대 선을 굵고 둥글게(둥근 끝·둥근 이음) 그려
// 통통한 버블 글자를 만든다. 좌표는 글자 높이를 1로 본 단위이고 원점은 글자 왼쪽 아래다.
// 뼈대는 위아래로 선 반굵기(StrokeHalf)만큼 들여 두어 굵게 그린 글자가 0~1 높이를 채운다.
public static class BubbleGlyphs
{
    public const float StrokeHalf = 0.13f;

    private const float Top = 1f - StrokeHalf;
    private const float Bottom = StrokeHalf;
    private const int ArcSegments = 20;

    public sealed class Glyph
    {
        public readonly float Width;
        public readonly List<Vector2[]> Strokes;
        public readonly bool[] Closed;

        public Glyph(float width, List<Vector2[]> strokes, bool[] closed)
        {
            Width = width;
            Strokes = strokes;
            Closed = closed;
        }
    }

    private static readonly Dictionary<char, Glyph> Cache = new Dictionary<char, Glyph>();

    // 로고에 쓰는 글자만 있다(C, O, L, R, S, H, T, E). 없는 글자는 null.
    public static Glyph Get(char ch)
    {
        if (Cache.TryGetValue(ch, out Glyph glyph)) return glyph;
        glyph = Build(ch);
        if (glyph != null) Cache[ch] = glyph;
        return glyph;
    }

    private static Glyph Build(char ch)
    {
        switch (ch)
        {
            case 'O':
                return One(0.86f, Ellipse(new Vector2(0.43f, 0.5f), 0.3f, 0.37f, 0f, 360f), true);
            case 'C':
                return One(0.8f, Ellipse(new Vector2(0.43f, 0.5f), 0.3f, 0.37f, 48f, 312f), false);
            case 'L':
                return One(0.71f, new[] { new Vector2(Bottom, Top), new Vector2(Bottom, Bottom), new Vector2(0.58f, Bottom) }, false);
            case 'H':
                return Many(0.73f,
                    new[] { new Vector2(Bottom, Bottom), new Vector2(Bottom, Top) },
                    new[] { new Vector2(0.6f, Bottom), new Vector2(0.6f, Top) },
                    new[] { new Vector2(Bottom, 0.5f), new Vector2(0.6f, 0.5f) });
            case 'T':
                return Many(0.8f,
                    new[] { new Vector2(Bottom, Top), new Vector2(0.67f, Top) },
                    new[] { new Vector2(0.4f, Top), new Vector2(0.4f, Bottom) });
            case 'E':
                return Many(0.69f,
                    new[] { new Vector2(0.56f, Top), new Vector2(Bottom, Top), new Vector2(Bottom, Bottom), new Vector2(0.56f, Bottom) },
                    new[] { new Vector2(Bottom, 0.5f), new Vector2(0.5f, 0.5f) });
            case 'R':
            {
                // 기둥 + 위쪽 둥근 배 + 비스듬한 다리
                // 배 높이(0.44)가 윤곽까지 포함한 선 굵기보다 커야 배 안 구멍이 보인다.
                List<Vector2> bowl = new List<Vector2> { new Vector2(Bottom, Bottom), new Vector2(Bottom, Top), new Vector2(0.36f, Top) };
                bowl.AddRange(Ellipse(new Vector2(0.36f, 0.65f), 0.22f, 0.22f, 90f, -90f));
                bowl.Add(new Vector2(Bottom, 0.43f));
                return Many(0.74f, bowl.ToArray(), new[] { new Vector2(0.32f, 0.43f), new Vector2(0.6f, Bottom) });
            }
            case 'S':
            {
                // 위 반원은 오른쪽 위에서 시작해 왼쪽으로 돌아 가운데로, 아래 반원은 가운데에서 오른쪽으로 돌아 왼쪽 아래로.
                float r = (Top - Bottom) * 0.25f;
                List<Vector2> s = new List<Vector2>(Ellipse(new Vector2(0.32f, Top - r), r, r, 25f, 270f));
                s.AddRange(Ellipse(new Vector2(0.32f, Bottom + r), r, r, 90f, -155f));
                return One(0.64f, s.ToArray(), false);
            }
            default:
                return null;
        }
    }

    private static Glyph One(float width, Vector2[] stroke, bool closed) =>
        new Glyph(width, new List<Vector2[]> { stroke }, new[] { closed });

    private static Glyph Many(float width, params Vector2[][] strokes) =>
        new Glyph(width, new List<Vector2[]>(strokes), new bool[strokes.Length]);

    // 각도는 도 단위. from에서 to로(작아지면 시계 방향) 점을 찍는다. 360도 닫힌 고리는 끝점을 빼 둔다.
    private static Vector2[] Ellipse(Vector2 center, float rx, float ry, float from, float to)
    {
        bool full = Mathf.Approximately(Mathf.Abs(to - from), 360f);
        int count = full ? ArcSegments * 2 : Mathf.Max(4, Mathf.CeilToInt(Mathf.Abs(to - from) / 360f * ArcSegments * 2) + 1);
        Vector2[] points = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            float t = full ? (float)i / count : (float)i / (count - 1);
            float a = Mathf.Lerp(from, to, t) * Mathf.Deg2Rad;
            points[i] = center + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry);
        }
        return points;
    }
}
