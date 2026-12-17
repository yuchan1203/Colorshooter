using UnityEngine;

// 해변의 수문장: 껍질이 깨지면 무적 대신 소라 속에 숨어 2초 동안 좌우로 빠르게 굴러간다. 구르는 동안에도 맞힐 수 있다.
public class BeachRollPattern : BossPattern
{
    private const float RollTime = 2f;
    private const float RollSpeed = 4.6f;     // 유닛/초(적 시계)
    private const float Edge = 1.9f;           // 이 x에서 벽에 튕긴다
    private const float Radius = 0.47f;        // 구르는 바퀴 반지름(1유닛 기준, 보스 크기를 곱한다)

    private float _rollTimer;
    private float _direction = 1f;

    public override bool OnShellBroken()
    {
        _rollTimer = RollTime;
        // 플레이어에게서 먼 쪽으로 먼저 구른다(바로 앞을 막지 않게).
        _direction = Boss.transform.position.x >= 0f ? -1f : 1f;
        Juice.Sfx(SfxId.DashWarn, 1.3f);
        return true;
    }

    public override bool Move(float dt)
    {
        Transform t = Boss.transform;
        if (_rollTimer <= 0f)
        {
            if (t.rotation != Quaternion.identity) t.rotation = Quaternion.RotateTowards(t.rotation, Quaternion.identity, 720f * dt);
            return false;
        }

        _rollTimer -= dt;
        Vector3 p = t.position;
        p.x += _direction * RollSpeed * dt;
        if (Mathf.Abs(p.x) > Edge)
        {
            p.x = Mathf.Sign(p.x) * Edge;
            _direction = -_direction;
        }
        t.position = p;

        float radius = Radius * t.lossyScale.x;
        t.Rotate(0f, 0f, -_direction * RollSpeed * dt / radius * Mathf.Rad2Deg);
        Boss.Squint();
        return true;
    }
}
