using UnityEngine;

// ColorShooter 마우스 커서 그림. 그림 파일 없이 코드로 한 번 그려 PointerFx가 오버레이 캔버스에 따라다니게 한다.
// 하드웨어 커서는 32px 한도라 거칠어서, 128px로 그린 그림을 화면 크기에 맞춰 줄여 쓴다.
// 둥근 젤리 화살표: 짙은 윤곽(UIPalette.Ink) + 초록 바탕(Primary) + 위쪽 하이라이트와 반짝임 + 부드러운 그림자.
// 누르는 동안은 팁을 기준으로 조금 눌린 모양에 노란(Reward) 바탕으로 바뀐다. 색은 모두 UIPalette에서 꺼낸다(GameDesign 7.3).
public static class GameCursor
{
    // 모양을 잡는 기준 칸 수(단위). 그림 해상도와 상관없이 모양 수치는 이 단위로 적는다.
    public const int Size = 32;
    // 실제 텍스처 한 변 픽셀 수
    public const int Resolution = 128;
    // 화살표 끝점(눌림 위치, 단위). 이 자리가 실제로 눌린다.
    public static readonly Vector2 Hotspot = new Vector2(3.6f, 4.2f);

    private const float Scale = 0.85f;
    private const float PressedScale = 0.88f;
    private const float Rounding = 1.4f;
    private const float OutlineWidth = 1.6f;
    private static readonly Vector2 ShadowOffset = new Vector2(1.1f, 1.5f);

    // 모양의 기준점(이미지 좌표, y 아래쪽). 끝점이 (3, 3)이고 Scale로 늘린다.
    private static readonly Vector2 Tip = new Vector2(3f, 3f);

    private static Texture2D _normal;
    private static Texture2D _pressed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _normal = null;
        _pressed = null;
    }

    public static Texture2D Normal => _normal != null ? _normal : _normal = CreateTexture(false);
    public static Texture2D Pressed => _pressed != null ? _pressed : _pressed = CreateTexture(true);


    private static Texture2D CreateTexture(bool pressed)
    {
        Texture2D texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, true)
        {
            name = pressed ? "GameCursorPressed" : "GameCursor",
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };
        texture.SetPixels32(Pixels(pressed, GameAssets.UIPalette));
        texture.Apply(true, false);
        return texture;
    }

    // 텍스처 픽셀(행 0이 아래). 시험에서 팔레트를 바꿔 끼워 볼 수 있게 팔레트를 받는다.
    public static Color32[] Pixels(bool pressed, UIPalette palette, int resolution = Resolution)
    {
        float f = resolution / (float)Size;
        Color ink = palette.Ink;
        Color fill = pressed ? palette.Get(UIRole.Reward).Fill : palette.Get(UIRole.Primary).Fill;
        Color light = Color.Lerp(fill, Color.white, 0.42f);
        Color shade = Color.Lerp(fill, UIPalette.ToneEdge(fill), 0.4f);

        Vector2[] head =
        {
            At(0f, 0f), At(0f, 21f), At(15f, 15f)
        };
        Vector2[] roundedHead = Inset(head, Rounding);
        Vector2 tailA = At(6.4f, 16f);
        Vector2 tailB = At(11f, 21.8f);
        float tailRadius = 3.2f * Scale - 0.1f;
        Vector2 glintA = At(3.4f, 11.5f);
        Vector2 glintB = At(3.4f, 15.5f);
        float glintRadius = 0.8f;

        float scale = pressed ? PressedScale : 1f;
        float gradientTop = Tip.y;
        float gradientBottom = tailB.y + tailRadius;

        Color32[] pixels = new Color32[resolution * resolution];
        for (int y = 0; y < resolution; y++)
        {
            for (int x = 0; x < resolution; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) / f;

                float sd = Shape(ToShapeSpace(p, scale), roundedHead, tailA, tailB, tailRadius) * scale * f;
                float shadowSd = Shape(ToShapeSpace(p - ShadowOffset, scale), roundedHead, tailA, tailB, tailRadius) * scale;

                Color shadow = new Color(0f, 0f, 0f, 0.3f * Smooth(3f, -1f, shadowSd));
                Color outline = new Color(ink.r, ink.g, ink.b, Coverage(sd));
                Color body = Body(light, fill, shade, Mathf.InverseLerp(gradientTop, gradientBottom, ToShapeSpace(p, scale).y));
                body.a = Coverage(sd + OutlineWidth * f);
                Color pixel = Over(body, Over(outline, shadow));

                // 하이라이트: 위쪽 왼쪽 가장자리에 세로로 긴 흰 반짝임
                Vector2 q = ToShapeSpace(p, scale);
                float glint = Coverage((SegmentDistance(q, glintA, glintB) - glintRadius) * f) * 0.75f * body.a;
                pixel = Over(new Color(1f, 1f, 1f, glint), pixel);

                pixels[(resolution - 1 - y) * resolution + x] = pixel;
            }
        }
        return pixels;
    }

    private static Vector2 At(float x, float y) => Tip + new Vector2(x, y) * Scale;

    // 눌림 크기(팁 기준)를 되돌려 원래 모양 위의 점으로 바꾼다.
    private static Vector2 ToShapeSpace(Vector2 p, float scale) => Tip + (p - Tip) / scale;

    private static float Shape(Vector2 p, Vector2[] roundedHead, Vector2 tailA, Vector2 tailB, float tailRadius)
    {
        float head = ConvexDistance(p, roundedHead) - Rounding;
        float tail = SegmentDistance(p, tailA, tailB) - tailRadius;
        return Mathf.Min(head, tail);
    }

    private static Color Body(Color light, Color fill, Color shade, float t)
    {
        return t < 0.4f ? Color.Lerp(light, fill, t / 0.4f) : Color.Lerp(fill, shade, (t - 0.4f) / 0.6f);
    }

    // 다각형을 안쪽으로 radius만큼 줄인 꼭짓점(삼각형 전용: 내접원 중심에서 비율로 줄인다).
    private static Vector2[] Inset(Vector2[] tri, float radius)
    {
        float a = Vector2.Distance(tri[1], tri[2]);
        float b = Vector2.Distance(tri[0], tri[2]);
        float c = Vector2.Distance(tri[0], tri[1]);
        Vector2 center = (tri[0] * a + tri[1] * b + tri[2] * c) / (a + b + c);
        float area = Mathf.Abs((tri[1].x - tri[0].x) * (tri[2].y - tri[0].y) - (tri[2].x - tri[0].x) * (tri[1].y - tri[0].y)) * 0.5f;
        float inRadius = area / ((a + b + c) * 0.5f);
        float factor = Mathf.Max(0f, (inRadius - radius) / inRadius);

        Vector2[] result = new Vector2[3];
        for (int i = 0; i < 3; i++) result[i] = center + (tri[i] - center) * factor;
        return result;
    }

    // 볼록 다각형까지의 부호 있는 거리(안쪽이 음수).
    private static float ConvexDistance(Vector2 p, Vector2[] poly)
    {
        float area = 0f;
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 s = poly[i];
            Vector2 e = poly[(i + 1) % poly.Length];
            area += s.x * e.y - e.x * s.y;
        }
        float orientation = area >= 0f ? 1f : -1f;

        float distance = float.MaxValue;
        bool inside = true;
        for (int i = 0; i < poly.Length; i++)
        {
            Vector2 s = poly[i];
            Vector2 e = poly[(i + 1) % poly.Length];
            distance = Mathf.Min(distance, SegmentDistance(p, s, e));
            Vector2 edge = e - s;
            Vector2 w = p - s;
            if ((edge.x * w.y - edge.y * w.x) * orientation < 0f) inside = false;
        }
        return inside ? -distance : distance;
    }

    private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 edge = b - a;
        float t = Mathf.Clamp01(Vector2.Dot(p - a, edge) / edge.sqrMagnitude);
        return Vector2.Distance(p, a + edge * t);
    }

    // 거리 값(안쪽 음수)을 가장자리 한 칸의 부드러운 투명도로 바꾼다.
    private static float Coverage(float signedDistance) => Mathf.Clamp01(0.5f - signedDistance);

    private static float Smooth(float from, float to, float value)
    {
        float t = Mathf.Clamp01(Mathf.InverseLerp(from, to, value));
        return t * t * (3f - 2f * t);
    }

    private static Color Over(Color top, Color bottom)
    {
        float alpha = top.a + bottom.a * (1f - top.a);
        if (alpha <= 0.0001f) return Color.clear;
        Color rgb = (top * top.a + bottom * bottom.a * (1f - top.a)) / alpha;
        rgb.a = alpha;
        return rgb;
    }
}
