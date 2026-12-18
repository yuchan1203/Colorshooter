using UnityEngine;

// 대왕 양파 슬라임(GameDesign 6.1.1): 다음 껍질 색이 배에 비쳐 미리 보인다(부품 Core). 마지막 껍질이면 비치는 속과 겉껍질 줄이 사라진다.
// 껍질이 깨질 때마다 겉껍질 조각이 흩어진다(연출).
public class BigOnionPattern : BossPattern
{
    public override bool Move(float dt)
    {
        ColorType next = Boss.NextShellColor;
        SpriteRenderer core = Boss.Part("Core");
        if (core != null)
        {
            core.enabled = next != ColorType.None;
            Color c = next.ToColor();
            c.a = 0.85f;
            core.color = c;
        }
        SpriteRenderer skin = Boss.Part("Skin");
        if (skin != null) skin.enabled = next != ColorType.None;
        return false;
    }

    public override bool OnShellBroken()
    {
        Vector2 center = Boss.transform.position;
        float r = 0.47f * Boss.transform.lossyScale.x;
        for (int i = 0; i < 4; i++)
        {
            float angle = (i * 90f + 45f) * Mathf.Deg2Rad;
            Juice.Split(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r, Boss.CurrentColor, false);
        }
        Juice.Sfx(SfxId.OnionPeel, 0.8f);
        return false;
    }
}
