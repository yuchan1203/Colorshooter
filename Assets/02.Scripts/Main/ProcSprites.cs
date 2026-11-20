using UnityEngine;

// 실행 시 한 번만 만들어 공유하는 절차적 스프라이트
public static class ProcSprites
{
    private static Sprite _square;

    // 1×1 유닛 흰색 사각형 (레이저, 연결선, 예고선용)
    public static Sprite Square
    {
        get
        {
            if (_square != null) return _square;

            Texture2D texture = new Texture2D(4, 4, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color32[] pixels = new Color32[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
            _square = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            return _square;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnLoad() => _square = null;

    public static void PlaceLine(Transform t, Vector2 a, Vector2 b, float width)
    {
        Vector2 delta = b - a;
        float length = delta.magnitude;
        t.position = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0f);
        t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        t.localScale = new Vector3(Mathf.Max(0.01f, length), width, 1f);
    }
}
