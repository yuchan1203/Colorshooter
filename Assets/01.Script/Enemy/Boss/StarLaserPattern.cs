using UnityEngine;

// 밤하늘의 수문장: 일정 간격(적 시계)으로 별 2개(단계가 오르면 3개)를 띄워 그 아래로 세로 레이저를 쏜다.
public class StarLaserPattern : BossPattern
{
    private const float FirstDelay = 2.5f;
    private const float Interval = 5f;
    private const float StarY = 1.7f;
    private const float MinGap = 1.1f;

    private float _timer = FirstDelay;

    public override bool Move(float dt)
    {
        _timer -= dt;
        if (_timer > 0f) return false;
        _timer = Interval;

        int count = Boss.Phase >= 1 ? 3 : 2;
        float[] xs = new float[count];
        for (int i = 0; i < count; i++)
        {
            // 서로 MinGap 이상 떨어진 자리를 고른다(몇 번 다시 굴린다).
            for (int tries = 0; tries < 12; tries++)
            {
                xs[i] = Random.Range(-1.9f, 1.9f);
                bool ok = true;
                for (int j = 0; j < i; j++) ok &= Mathf.Abs(xs[i] - xs[j]) >= MinGap;
                if (ok) break;
            }
            StarLaser.Create(Boss, Boss.Target, new Vector2(xs[i], StarY + Random.Range(-0.3f, 0.3f)), Boss.PartSprite("Star"));
        }
        Juice.Sfx(SfxId.ShapePop, 1.4f, 0.7f);
        return false;
    }
}
