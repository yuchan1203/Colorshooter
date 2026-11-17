using System.Collections.Generic;
using UnityEngine;

// 쌍둥이. 두 마리가 선으로 이어져 있고, 한쪽이 맞은 탄이 다른 쪽에도 똑같이 적용된다.
// 같은 색 한 쌍이면 한 발에 둘 다 처치되지만, 틀린 색을 쏘면 둘 다 페널티를 받는다.
// 편대(두 칸)로만 스폰한다: 연달아 스폰된 두 마리가 자동으로 짝이 된다.
public class TwinEnemy : NormalEnemy
{
    private static readonly List<TwinEnemy> Unpaired = new List<TwinEnemy>();

    private TwinEnemy _partner;
    private SpriteRenderer _link;
    private bool _echo;

    protected override void Awake()
    {
        base.Awake();
        AttachBadge("=", new Color(0.1f, 0.1f, 0.1f));
    }

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);

        Unpaired.RemoveAll(twin => twin == null);
        if (Unpaired.Count > 0)
        {
            TwinEnemy other = Unpaired[0];
            Unpaired.RemoveAt(0);
            _partner = other;
            other._partner = this;
            CreateLink();
        }
        else
        {
            Unpaired.Add(this);
        }
    }

    private void CreateLink()
    {
        GameObject obj = new GameObject("TwinLink");
        _link = obj.AddComponent<SpriteRenderer>();
        _link.sprite = ProcSprites.Square;
        _link.sortingOrder = -1;
        _link.color = new Color(1f, 1f, 1f, 0.55f);
    }

    private void OnDestroy()
    {
        Unpaired.Remove(this);
        if (_partner != null && _partner._partner == this) _partner._partner = null;
        if (_link != null) Destroy(_link.gameObject);
    }

    protected override void Move()
    {
        base.Move();

        // 선은 짝을 만든 쪽(링크를 가진 쪽)이 그린다.
        if (_link == null) return;

        if (_partner == null)
        {
            Destroy(_link.gameObject);
            _link = null;
            return;
        }

        float pulse = 0.4f + 0.2f * Mathf.Sin(Time.time * 6f);
        _link.color = new Color(1f, 1f, 1f, pulse);
        ProcSprites.PlaceLine(_link.transform, transform.position, _partner.transform.position, 0.08f);
    }

    protected override void OnHitApplied(ColorType bulletColor, bool wild)
    {
        if (_echo || _partner == null) return;

        _partner._echo = true;
        _partner.ApplyHit(bulletColor, wild);
        _partner._echo = false;
    }
}
