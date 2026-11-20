using UnityEngine;

// 색약 대응 모양 표식: 원색 ●, 2차색 ◆, 흰색 ★. 스프라이트는 실행 시 한 번만 만들어 공유한다.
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

    // 중심 기준 -1~1 좌표가 도형 안쪽이면 1
    private static float InsideCircle(float x, float y) => x * x + y * y <= 0.85f * 0.85f ? 1f : 0f;

    private static float InsideDiamond(float x, float y) => Mathf.Abs(x) + Mathf.Abs(y) <= 0.95f ? 1f : 0f;

    private static float InsideStar(float x, float y) => Mathf.Sqrt(x * x + y * y) <= ProcSprites.StarRadius(x, y, 0.35f) ? 1f : 0f;

    private static Sprite CreateSprite(System.Func<float, float, float> inside) => ProcSprites.Create(TextureSize, inside);
}
