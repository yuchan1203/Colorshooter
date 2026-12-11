using UnityEngine;

// 젤리 움직임 곡선(GameDesign 7.3): 누른 버튼을 놓을 때의 출렁임, 팝업이 납작한 젤리처럼 부풀며 열리고 쪼그라들며 닫히는 배율.
// 반환값은 (가로, 세로) 배율이고 p(0~1)는 범위 밖이면 자른다. 시간은 부르는 쪽이 실제 시간으로 잰다.
public static class JellyMotion
{
    public const float ReleaseDuration = 0.35f;
    public const float OpenDuration = 0.4f;
    public const float CloseDuration = 0.2f;

    private const float CloseFadeFrom = 0.3f; // 닫을 때 이만큼 지난 뒤부터 흐려진다

    // 놓음: 가로로 퍼졌다가 세로로 늘고, 조금 다시 퍼진 뒤 멈춘다.
    private static readonly float[] ReleaseTimes = { 0f, 0.3f, 0.55f, 0.8f, 1f };
    private static readonly Vector2[] ReleaseKeys =
    {
        Vector2.one, new Vector2(1.13f, 0.85f), new Vector2(0.94f, 1.08f), new Vector2(1.03f, 0.98f), Vector2.one
    };

    // 열기: 납작한 젤리가 부풀어 조금 넘쳤다가 출렁이고 멈춘다.
    private static readonly float[] OpenTimes = { 0f, 0.45f, 0.7f, 1f };
    private static readonly Vector2[] OpenKeys =
    {
        new Vector2(0.2f, 0.1f), new Vector2(1.08f, 0.92f), new Vector2(0.97f, 1.04f), Vector2.one
    };

    private static readonly Vector2 CloseEnd = new Vector2(0.6f, 0.2f);

    public static Vector2 Release(float p) => Keyed(ReleaseTimes, ReleaseKeys, p);

    public static Vector2 Open(float p) => Keyed(OpenTimes, OpenKeys, p);

    // 닫기: 점점 빨라지며 납작하게 작아진다.
    public static Vector2 Close(float p)
    {
        p = Mathf.Clamp01(p);
        return Vector2.LerpUnclamped(Vector2.one, CloseEnd, p * p);
    }

    // 닫을 때의 불투명도: 앞 30%는 그대로 보이고 그 뒤로 사라진다.
    public static float CloseAlpha(float p)
    {
        return 1f - Mathf.Clamp01((p - CloseFadeFrom) / (1f - CloseFadeFrom));
    }

    // 튀어나오기: 0에서 시작해 약 20% 넘쳤다가 자리를 잡는다(결과 별, 최고 기록, HUD 하트·칩, 알림, 메인 화면 슬라임).
    public static float Pop(float p)
    {
        return 1f - Mathf.Exp(-4f * p) * Mathf.Cos(2.5f * Mathf.PI * p);
    }

    // 살짝 넘쳤다가 돌아오는 증가 곡선(back ease-out). 인트로의 이름 글자와 GO! 글자가 튀어나올 때 쓴다.
    public static float BackOut(float p)
    {
        const float c = 1.70158f;
        float q = p - 1f;
        return 1f + (c + 1f) * q * q * q + c * q * q;
    }

    // 키 사이를 smoothstep으로 잇는다. 키는 가장 크게 늘거나 준 순간이라 거기서 잠깐 멈췄다가 돌아선다.
    private static Vector2 Keyed(float[] times, Vector2[] keys, float p)
    {
        p = Mathf.Clamp01(p);
        int i = 1;
        while (i < times.Length - 1 && p > times[i]) i++;
        float t = Mathf.InverseLerp(times[i - 1], times[i], p);
        return Vector2.LerpUnclamped(keys[i - 1], keys[i], t * t * (3f - 2f * t));
    }
}
