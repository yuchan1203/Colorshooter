using UnityEngine;

// 클릭 원 이펙트의 곡선과 수치(1080×1920 기준 px). 진행도 t는 0~1이다.
// 고리가 점에서 퍼져 나가며 가늘어지고 사라진다. 가운데 점은 고리보다 빨리 줄어든다.
public static class ClickRippleMath
{
    public const float Duration = 0.5f;
    public const float MaxRadius = 56f;
    public const float StartRadiusRatio = 0.2f;
    public const float StartThickness = 13f;
    public const float EndThickness = 3.5f;
    public const float DotRadiusStart = 14f;
    public const float DotLife = 0.5f;
    // 고리 뒤 윤곽이 고리보다 더 두꺼운 양(바탕이 밝아도 보이게)
    public const float ShadowExtra = 4f;

    // 가장 크게 그릴 때의 지름(윤곽 포함). 오브젝트 크기로 쓴다.
    public static float FieldSize => (MaxRadius + StartThickness * 0.5f + ShadowExtra) * 2f;

    public static float Ease(float t)
    {
        float inv = 1f - Mathf.Clamp01(t);
        return 1f - inv * inv * inv;
    }

    public static float Radius(float t) => Mathf.Lerp(MaxRadius * StartRadiusRatio, MaxRadius, Ease(t));

    public static float Thickness(float t) => Mathf.Lerp(StartThickness, EndThickness, Ease(t));

    public static float RingAlpha(float t) => Mathf.Pow(1f - Mathf.Clamp01(t), 1.1f);

    public static float DotRadius(float t) => DotRadiusStart * (1f - Ease(Mathf.Clamp01(t / DotLife)));

    public static float DotAlpha(float t) => 1f - Mathf.Clamp01(t / DotLife);
}
