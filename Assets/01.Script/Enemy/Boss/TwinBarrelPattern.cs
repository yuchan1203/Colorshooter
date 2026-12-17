using UnityEngine;

// 대왕 사격 슬라임: 포신 둘(BarrelL·BarrelR)이 늘 플레이어를 겨누고, 번갈아 한 발씩 쏜다(탄 종류는 시트의 조준탄).
// 단계마다 간격이 짧아지는 것은 보스 기본 규칙이다. 쏜 포신은 짧게 뒤로 밀린다.
public class TwinBarrelPattern : BossPattern
{
    private const float MaxAngle = 60f;
    private const float TurnSpeed = 200f;      // 도/초(적 시계)
    private const float MuzzleLength = 0.48f;  // 포신 원점에서 포구까지(1유닛 기준, 포신이 아래를 볼 때)
    private const float KickTime = 0.18f;
    private const float KickDistance = 0.08f;

    private static readonly string[] Names = { "BarrelL", "BarrelR" };
    private readonly float[] _angles = new float[2];
    private readonly float[] _kick = new float[2];
    private Vector3[] _rest;
    private int _next;

    public override bool Move(float dt)
    {
        for (int i = 0; i < Names.Length; i++)
        {
            SpriteRenderer barrel = Boss.Part(Names[i]);
            if (barrel == null) continue;
            if (_rest == null) _rest = new Vector3[2];
            if (_rest[i] == Vector3.zero) _rest[i] = barrel.transform.localPosition;

            Vector2 from = barrel.transform.position;
            Vector2 aim = Boss.Target != null ? ((Vector2)Boss.Target.position - from).normalized : Vector2.down;
            // 보스가 굴러 기울어도 포신 각도는 몸 기준이다.
            float target = Mathf.Clamp(Vector2.SignedAngle(Vector2.down, aim) - Boss.transform.eulerAngles.z, -MaxAngle, MaxAngle);
            _angles[i] = Mathf.MoveTowardsAngle(_angles[i], target, TurnSpeed * dt);
            barrel.transform.localRotation = Quaternion.Euler(0f, 0f, _angles[i]);

            if (_kick[i] > 0f) _kick[i] -= Time.deltaTime;
            float back = Mathf.Max(0f, _kick[i]) / KickTime * KickDistance;
            barrel.transform.localPosition = _rest[i] + barrel.transform.localRotation * new Vector3(0f, back, 0f);
        }
        return false;
    }

    public override Vector2 FireOrigin()
    {
        int index = _next;
        _next = 1 - _next;
        SpriteRenderer barrel = Boss.Part(Names[index]);
        if (barrel == null) return Boss.transform.position;
        _kick[index] = KickTime;
        return barrel.transform.TransformPoint(new Vector3(0f, -MuzzleLength, 0f));
    }
}
