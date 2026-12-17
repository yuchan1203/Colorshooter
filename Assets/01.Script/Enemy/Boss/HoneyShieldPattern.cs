using UnityEngine;

// 언덕의 수문장: 몸 앞을 좌우로 오가는 꿀방울 방패 2개(HoneyDrop).
public class HoneyShieldPattern : BossPattern
{
    private HoneyDrop[] _drops;

    public override bool Move(float dt)
    {
        if (_drops == null)
        {
            Sprite body = Boss.PartSprite("HoneyBody");
            Sprite pattern = Boss.PartSprite("HoneyPattern");
            _drops = new[] { HoneyDrop.Create(Boss, 0f, body, pattern), HoneyDrop.Create(Boss, Mathf.PI, body, pattern) };
        }
        return false;
    }

    public override void Stop()
    {
        if (_drops == null) return;
        foreach (HoneyDrop drop in _drops)
            if (drop != null) drop.Retire();
        _drops = null;
    }
}
