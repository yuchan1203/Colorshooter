using System;
using UnityEngine;

// 실행 시 만들어 공유하는 절차적 스프라이트
public static class ProcSprites
{
    private static Sprite _square;
    private static Sprite _disc;

    // 1×1 유닛 흰색 사각형 (레이저, 연결선, 예고선용)
    public static Sprite Square => _square != null ? _square : _square = Create(4, (x, y) => 1f, 4f);

    // 지름 1유닛 흰 원(가장자리 부드럽게). 사격형 포구 빛 등
    public static Sprite Disc => _disc != null ? _disc : _disc = Create(64, (x, y) => (1f - Mathf.Sqrt(x * x + y * y)) * 24f, 64f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnLoad()
    {
        _square = null;
        _disc = null;
    }

    // 알파 함수로 흰색 정사각 스프라이트를 만든다. x, y는 중심 기준 -1~1, 반환값은 0~1.
    // pixelsPerUnit을 생략하면 1유닛 크기가 된다. 에디터 미리보기용은 hideAndDontSave를 켠다.
    public static Sprite Create(int size, Func<float, float, float> alpha, float pixelsPerUnit = 0f, bool hideAndDontSave = false)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };
        if (hideAndDontSave) texture.hideFlags = HideFlags.HideAndDontSave;

        Color32[] pixels = new Color32[size * size];
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float x = (px + 0.5f) / size * 2f - 1f;
                float y = (py + 0.5f) / size * 2f - 1f;
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha(x, y)) * 255f);
                pixels[py * size + px] = new Color32(255, 255, 255, a);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();

        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
            pixelsPerUnit > 0f ? pixelsPerUnit : size);
        if (hideAndDontSave) sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    // 밝기와 알파를 함께 주는 회색조 스프라이트. 색을 곱하면 밝기 1은 그 색, 낮은 곳은 같은 색의 짙은 톤이 된다.
    // shade는 (밝기 0~1, 알파 0~1)을 돌려준다.
    public static Sprite CreateShaded(int size, Func<float, float, Vector2> shade, float pixelsPerUnit = 0f)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color32[] pixels = new Color32[size * size];
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float x = (px + 0.5f) / size * 2f - 1f;
                float y = (py + 0.5f) / size * 2f - 1f;
                Vector2 va = shade(x, y);
                byte v = (byte)Mathf.RoundToInt(Mathf.Clamp01(va.x) * 255f);
                byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(va.y) * 255f);
                pixels[py * size + px] = new Color32(v, v, v, a);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), pixelsPerUnit > 0f ? pixelsPerUnit : size);
    }

    // 5각 별의 각도별 반지름. inner는 골짜기 반지름(0~1).
    public static float StarRadius(float x, float y, float inner)
    {
        float angle = Mathf.Atan2(y, x);
        float spike = 0.5f + 0.5f * Mathf.Cos(5f * (angle - Mathf.PI / 2f));
        return Mathf.Lerp(inner, 1f, Mathf.Pow(spike, 1.6f));
    }

    public static void PlaceLine(Transform t, Vector2 a, Vector2 b, float width)
    {
        Vector2 delta = b - a;
        float length = delta.magnitude;
        t.position = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0f);
        t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        t.localScale = new Vector3(Mathf.Max(0.01f, length), width, 1f);
    }

    // 타일 점선은 크기 대신 그림 크기(size)로 길이를 맞춰 한 칸이 늘어나지 않게 한다.
    // 부모가 늘어나 있으면 parentScale로 되돌린다.
    public static void SizeTiledDash(SpriteRenderer renderer, float length, float width, Vector2 parentScale)
    {
        float dashHeight = renderer.sprite.bounds.size.y;
        float scale = width / dashHeight;
        renderer.transform.localScale = new Vector3(scale / parentScale.x, scale / parentScale.y, 1f);
        renderer.size = new Vector2(length / scale, dashHeight);
    }
}
