using UnityEngine;

// 지도용 절차적 그래픽(원, 별, 세로 그라데이션). 실행 시 한 번만 만들어 공유한다.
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

    // keys는 t(0~1, 아래→위) 오름차순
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

    private static float Coverage_Circle(float x, float y)
    {
        float distance = Mathf.Sqrt(x * x + y * y);
        return (0.98f - distance) * (ShapeSize * 0.5f);
    }

    private static float Coverage_Star(float x, float y)
    {
        float distance = Mathf.Sqrt(x * x + y * y);
        return (ProcSprites.StarRadius(x, y, 0.38f) - distance) * (ShapeSize * 0.5f);
    }

    private static Sprite CreateShape(System.Func<float, float, float> coverage)
    {
        return ProcSprites.Create(ShapeSize, coverage, hideAndDontSave: true);
    }
}
