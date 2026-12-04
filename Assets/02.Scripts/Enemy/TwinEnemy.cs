using System.Collections.Generic;
using UnityEngine;

// 선으로 이어진 쌍둥이. 한쪽이 맞은 탄이 짝에게도 똑같이 적용된다.
// 연달아 스폰된 두 마리가 자동으로 짝이 되므로 2칸 편대로만 스폰한다.
public class TwinEnemy : NormalEnemy
{
    private static readonly List<TwinEnemy> Unpaired = new List<TwinEnemy>();

    // 연결선은 하트 반쪽의 평평한 쪽(몸통 중심에서 이만큼, 1유닛 기준)끼리 잇는다.
    private const float LinkInset = 0.3f;
    private const float LinkWidth = 0.1f;
    private const float DashWidth = 0.04f;
    private static readonly Color LinkInk = new Color(0.08f, 0.11f, 0.19f);

    private TwinEnemy _partner;
    private SpriteRenderer _link;
    private SpriteRenderer _linkDash;
    private bool _echo;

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

    // 짙은 띠 위에 흰 점선(GameDesign 7.2). 몸통 밑에 그린다.
    private void CreateLink()
    {
        GameObject obj = new GameObject("TwinLink");
        _link = obj.AddComponent<SpriteRenderer>();
        _link.sprite = ProcSprites.Square;
        _link.sortingOrder = -2;
        _link.color = LinkInk;

        Sprite dash = Look != null && Look.Entry != null ? Look.Entry.FindPart("Dash")?.Sprite : null;
        if (dash == null) return;

        GameObject dashObj = new GameObject("TwinLinkDash");
        dashObj.transform.SetParent(obj.transform, false);
        _linkDash = dashObj.AddComponent<SpriteRenderer>();
        _linkDash.sprite = dash;
        _linkDash.drawMode = SpriteDrawMode.Tiled;
        _linkDash.sortingOrder = -1;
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

        // 평평한 쪽이 짝을 본다. 짝이 왼쪽에 있으면 뒤집는다.
        if (Look != null && _partner != null) Look.SetFlip(_partner.transform.position.x < transform.position.x);

        // 선은 링크를 가진 쪽이 그린다.
        if (_link == null) return;

        if (_partner == null)
        {
            Destroy(_link.gameObject);
            _link = null;
            return;
        }

        PlaceLink();
    }

    // 두 몸의 평평한 쪽을 잇고, 꾸밈으로 위아래로 출렁인다(실제 시간).
    private void PlaceLink()
    {
        Vector2 a = transform.position;
        Vector2 b = _partner.transform.position;
        Vector2 dir = (b - a).sqrMagnitude > 0.0001f ? (b - a).normalized : Vector2.right;
        float inset = LinkInset * Mathf.Abs(transform.lossyScale.x);
        if ((b - a).magnitude > inset * 2.5f)
        {
            a += dir * inset;
            b -= dir * inset;
        }
        Vector2 bob = Vector2.up * (0.04f * Mathf.Sin(Time.time * Mathf.PI / 1.1f) - 0.03f);
        a += bob;
        b += bob;

        ProcSprites.PlaceLine(_link.transform, a, b, LinkWidth);
        if (_linkDash == null) return;

        // 부모(띠)의 늘린 크기를 되돌려 점선 한 칸이 늘어나지 않게 한다.
        float length = (b - a).magnitude;
        float dashHeight = _linkDash.sprite.bounds.size.y;
        float scale = DashWidth / dashHeight;
        Vector3 parent = _link.transform.localScale;
        _linkDash.transform.localScale = new Vector3(scale / parent.x, scale / parent.y, 1f);
        _linkDash.size = new Vector2(length / scale, dashHeight);
    }

    protected override void OnHitApplied(ColorType bulletColor, bool wild)
    {
        if (_echo || _partner == null) return;

        _partner._echo = true;
        _partner.ApplyHit(bulletColor, wild);
        _partner._echo = false;
    }
}
