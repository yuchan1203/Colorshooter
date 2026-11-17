using UnityEngine;

// 스테이지 지도용 절차적 그래픽. 별도 에셋 없이 원, 별, 세로 그라데이션을 실행 시 한 번만 만들어 공유한다.
public static class MapArt
{
    private const int ShapeSize = 128;

    private static Sprite _circle;
    private static Sprite _star;

    public static Sprite Circle
    {
        get
        {
            if (_circle == null) _circle = CreateShape(Coverage_Circle);
            return _circle;
        }
    }

    public static Sprite Star
    {
        get
        {
            if (_star == null) _star = CreateShape(Coverage_Star);
            return _star;
        }
    }

    // 위치(y)에 따라 색이 변하는 세로 그라데이션 스프라이트. keys는 t(0~1, 아래→위) 오름차순.
    public static Sprite CreateGradient(params (float t, Color color)[] keys)
    {
        const int height = 256;
        Texture2D texture = new Texture2D(2, height, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        for (int y = 0; y < height; y++)
        {
            Color color = SampleKeys(keys, y / (float)(height - 1));
            texture.SetPixel(0, y, color);
            texture.SetPixel(1, y, color);
        }
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 2, height), new Vector2(0.5f, 0.5f), 100f);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    public static Color SampleKeys((float t, Color color)[] keys, float t)
    {
        if (keys.Length == 0) return Color.white;
        if (t <= keys[0].t) return keys[0].color;

        for (int i = 1; i < keys.Length; i++)
        {
            if (t > keys[i].t) continue;

            float span = keys[i].t - keys[i - 1].t;
            float k = span > 0f ? (t - keys[i - 1].t) / span : 1f;
            return Color.Lerp(keys[i - 1].color, keys[i].color, k);
        }
        return keys[keys.Length - 1].color;
    }

    // x, y는 중심 기준 -1~1. 반환값은 0~1 (가장자리 안티앨리어싱 포함)
    private delegate float Coverage(float x, float y);

    private static float Coverage_Circle(float x, float y)
    {
        float distance = Mathf.Sqrt(x * x + y * y);
        return Mathf.Clamp01((0.98f - distance) * (ShapeSize * 0.5f));
    }

    private static float Coverage_Star(float x, float y)
    {
        float distance = Mathf.Sqrt(x * x + y * y);
        float angle = Mathf.Atan2(y, x);
        float spike = 0.5f + 0.5f * Mathf.Cos(5f * (angle - Mathf.PI / 2f));
        float radius = Mathf.Lerp(0.38f, 1f, Mathf.Pow(spike, 1.6f));
        return Mathf.Clamp01((radius - distance) * (ShapeSize * 0.5f));
    }

    private static Sprite CreateShape(Coverage coverage)
    {
        Texture2D texture = new Texture2D(ShapeSize, ShapeSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave
        };

        Color32[] pixels = new Color32[ShapeSize * ShapeSize];
        for (int py = 0; py < ShapeSize; py++)
        {
            for (int px = 0; px < ShapeSize; px++)
            {
                float x = (px + 0.5f) / ShapeSize * 2f - 1f;
                float y = (py + 0.5f) / ShapeSize * 2f - 1f;
                byte alpha = (byte)Mathf.RoundToInt(coverage(x, y) * 255f);
                pixels[py * ShapeSize + px] = new Color32(255, 255, 255, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, ShapeSize, ShapeSize), new Vector2(0.5f, 0.5f), ShapeSize);
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
