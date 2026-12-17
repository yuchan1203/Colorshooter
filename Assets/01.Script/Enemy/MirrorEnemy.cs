using UnityEngine;

// 거울 슬라임(GameDesign 6.1, 엘리트): 틀린 색 탄을 맞으면 색이 바뀌지 않고, 그 탄을 같은 색의 적 탄으로 바꿔
// 플레이어 쪽으로 튕겨 보낸다. 튕긴 탄은 같은 색으로 상쇄된다(6.3). 맞는 색은 보통처럼 지운다.
// 안전 모드·안전 효과에서는 틀린 탄이 그냥 사라진다(보통 헛탄과 같다).
public class MirrorEnemy : NormalEnemy
{
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private float _bulletSpeed = 4.2f;

    private Transform _target;

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _target = targetPlayer;
    }

    protected override ColorType ResolveHit(ColorType bulletColor, HitMode mode)
    {
        ColorType next = base.ResolveHit(bulletColor, mode);
        if (next.BitCount() <= CurrentColor.BitCount()) return next;

        // 틀린 색(토글 페널티): 색은 그대로 두고 탄을 튕겨 보낸다.
        Vector2 origin = (Vector2)transform.position + Vector2.down * 0.45f * transform.lossyScale.y;
        Vector2 aim = _target != null ? ((Vector2)_target.position - origin).normalized : Vector2.down;
        FireBullet(_bulletPrefab, bulletColor, aim * _bulletSpeed, origin);
        Juice.Sfx(SfxId.Deflect, 0.8f);
        SpriteRenderer glass = Look != null ? Look.Part("Mirror") : null;
        if (glass != null) _flash = 0.25f;
        return CurrentColor;
    }

    private float _flash;

    protected override void Move()
    {
        base.Move();
        SpriteRenderer glass = Look != null ? Look.Part("Mirror") : null;
        if (glass == null) return;
        _flash = Mathf.Max(0f, _flash - Time.deltaTime);
        float k = 1f + _flash * 4f;
        glass.color = new Color(k, k, k, 1f);
    }
}
