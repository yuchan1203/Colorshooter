using UnityEngine;

// 등급 반짝임(GameDesign 6.2 등급)의 자리와 깜빡임. 바닥 아이템(ItemPickup)과 UI 아이템 그림(ItemIcon)이 함께 쓴다.
public static class ItemSparkles
{
    private const float Period = 1.4f;

    // 그림 한 변(1)에 대한 자리(가운데 0). 물체 윤곽 바로 바깥의 오른쪽 위, 왼쪽, 오른쪽 아래.
    private static readonly Vector2[] Spots = { new Vector2(0.36f, 0.34f), new Vector2(-0.4f, 0.02f), new Vector2(0.3f, -0.36f) };
    private static readonly float[] Sizes = { 0.3f, 0.22f, 0.18f };

    public static int Max => Spots.Length;

    public static Vector2 Spot(int index) => Spots[index % Spots.Length];

    // 그림 한 변에 대한 크기
    public static float Size(int index) => Sizes[index % Sizes.Length];

    // 0~1. 반짝임마다 때를 엇갈려 하나씩 커졌다 사라진다.
    public static float Twinkle(float time, int index)
    {
        float t = Mathf.Repeat(time / Period + index * 0.37f, 1f);
        return t < 0.5f ? Mathf.Sin(t * 2f * Mathf.PI) : 0f;
    }

    // 반짝임 색: 등급 색을 흰색 쪽으로 밝힌다.
    public static Color Tint(Color grade) => Color.Lerp(Color.white, grade, 0.35f);
}
