using UnityEngine;

// 색약 유저 대응용 모양 표식. 적 위에 색과 별개로 원(원색) / 마름모(2차색) / 별(흰색)을 그린다.
// 스프라이트는 실행 시 한 번만 절차적으로 만들어 공유한다. (별도 에셋 불필요)
public class ShapeMarker : MonoBehaviour
{
    private const int TextureSize = 64;

    private static Sprite _circle;
    private static Sprite _diamond;
    private static Sprite _star;

    private SpriteRenderer _renderer;

    public static ShapeMarker Attach(SpriteRenderer host)
    {
        GameObject obj = new GameObject("ShapeMarker");
        obj.transform.SetParent(host.transform, false);
        obj.transform.localScale = Vector3.one * 0.45f;

        ShapeMarker marker = obj.AddComponent<ShapeMarker>();
        marker._renderer = obj.AddComponent<SpriteRenderer>();
        marker._renderer.sharedMaterial = host.sharedMaterial;
        marker._renderer.sortingLayerID = host.sortingLayerID;
        marker._renderer.sortingOrder = host.sortingOrder + 1;
        marker._renderer.color = new Color(0f, 0f, 0f, 0.6f);
        return marker;
    }

    // 원색 1비트 ●, 2차색 2비트 ◆, 흰색 3비트 ★
    public void Refresh(int bitCount)
    {
        if (_renderer == null) return;
        _renderer.sprite = GetSprite(bitCount);
    }

    private static Sprite GetSprite(int bitCount)
    {
        if (bitCount >= 3) return _star ??= CreateSprite(InsideStar);
        if (bitCount == 2) return _diamond ??= CreateSprite(InsideDiamond);
        return _circle ??= CreateSprite(InsideCircle);
    }

    // 중심 기준 -1~1 좌표가 도형 안쪽이면 true
    private delegate bool InsideShape(float x, float y);

    private static bool InsideCircle(float x, float y) => x * x + y * y <= 0.85f * 0.85f;

    private static bool InsideDiamond(float x, float y) => Mathf.Abs(x) + Mathf.Abs(y) <= 0.95f;

    private static bool InsideStar(float x, float y)
    {
        float distance = Mathf.Sqrt(x * x + y * y);
        float angle = Mathf.Atan2(y, x);
        float spike = 0.5f + 0.5f * Mathf.Cos(5f * (angle - Mathf.PI / 2f));
        float radius = Mathf.Lerp(0.35f, 1f, Mathf.Pow(spike, 1.6f));
        return distance <= radius;
    }

    private static Sprite CreateSprite(InsideShape inside)
    {
        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color32[] pixels = new Color32[TextureSize * TextureSize];
        for (int py = 0; py < TextureSize; py++)
        {
            for (int px = 0; px < TextureSize; px++)
            {
                float x = (px + 0.5f) / TextureSize * 2f - 1f;
                float y = (py + 0.5f) / TextureSize * 2f - 1f;
                byte alpha = inside(x, y) ? (byte)255 : (byte)0;
                pixels[py * TextureSize + px] = new Color32(255, 255, 255, alpha);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize), new Vector2(0.5f, 0.5f), TextureSize);
    }
}
