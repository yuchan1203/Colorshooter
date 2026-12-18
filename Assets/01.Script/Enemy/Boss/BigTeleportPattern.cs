using UnityEngine;

// 대왕 순간이동 슬라임(GameDesign 6.1.1): 4초마다(적 시계), 그리고 껍질이 깨질 때 다른 자리로 순간이동한다.
// 옮기기 0.4초 전부터 몸이 떨리고, 옮긴 자리를 가운데로 다시 흔든다.
public class BigTeleportPattern : BossPattern
{
    private const float Interval = 4f;
    private const float WarnTime = 0.4f;
    private const float MinJump = 1.2f;

    private float _timer = Interval;
    private bool _jumpNow;

    public override bool OnShellBroken()
    {
        _jumpNow = true;
        return false;
    }

    public override bool Move(float dt)
    {
        if (!Boss.Entered) return false;
        _timer -= dt;
        if (_timer < WarnTime && _timer > 0f) Boss.Squint();
        if (!_jumpNow && _timer > 0f) return false;

        _jumpNow = false;
        _timer = Interval;
        Vector2 from = Boss.transform.position;
        Vector2 to = from;
        for (int i = 0; i < 12; i++)
        {
            to = new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(2.4f, 3.6f));
            if (Vector2.Distance(to, from) >= MinJump) break;
        }
        Juice.Split(from, Boss.CurrentColor, false);
        Boss.Teleport(to);
        Juice.Split(to, Boss.CurrentColor, false);
        Juice.Sfx(SfxId.Teleport, 0.8f);
        return false;
    }
}
