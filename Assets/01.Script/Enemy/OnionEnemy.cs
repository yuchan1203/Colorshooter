using UnityEngine;

// 웨이브의 속 색을 받는 적(양파). WaveRunner가 스폰 직후 넘긴다.
public interface IInnerColors
{
    void SetInner(ColorType[] colors);
}

// 양파 슬라임(GameDesign 6.1, 엘리트): 겉 색과 속 색 두 겹. 겉 색을 다 지우면 터지지 않고 겉껍질이 벗겨져
// (0.3초, 그동안 맞지 않음) 속 색이 드러난다. 속 색은 배에 비쳐 미리 보인다(부품 Core). 점수는 두 겹의 비트 수를 더한다.
public class OnionEnemy : NormalEnemy, IInnerColors
{
    [SerializeField] private float _peelTime = 0.3f;
    [SerializeField] private float _peeledSize = 0.86f;

    private ColorType _inner = ColorType.Red;
    private bool _peeled;
    private float _peelTimer;

    public ColorType Inner => _inner;
    public override int ScoreBits => InitialColor.BitCount() + _inner.BitCount();

    public void SetInner(ColorType[] colors)
    {
        _inner = colors[Random.Range(0, colors.Length)];
        RefreshCore();
    }

    protected override void Move()
    {
        base.Move();
        if (_peelTimer > 0f) _peelTimer -= Time.deltaTime;
        RefreshCore();
    }

    private void RefreshCore()
    {
        if (Look == null) return;
        SpriteRenderer core = Look.Part("Core");
        SpriteRenderer skin = Look.Part("Skin");
        if (core != null)
        {
            core.enabled = !_peeled;
            Color c = _inner.ToColor();
            c.a = 0.85f;
            core.color = c;
        }
        if (skin != null) skin.enabled = !_peeled;
    }

    protected override Vector2 ShapeScale
    {
        get
        {
            if (!_peeled) return Vector2.one;
            float t = _peelTimer > 0f ? _peelTimer / _peelTime : 0f;
            float size = Mathf.Lerp(_peeledSize, 1.15f, t);
            return new Vector2(size, size);
        }
    }

    // 껍질이 벗겨지는 동안은 맞지 않는다(헛탄 튕김).
    protected override ColorType ResolveHit(ColorType bulletColor, HitMode mode) => Peeling ? CurrentColor : base.ResolveHit(bulletColor, mode);
    protected override ColorType ResolveBomb(ColorType color) => Peeling ? CurrentColor : base.ResolveBomb(color);
    protected override ColorType ResolveWild() => Peeling ? CurrentColor : base.ResolveWild();

    private bool Peeling => _peelTimer > 0f;

    protected override bool OnDepleted()
    {
        if (_peeled) return false;
        _peeled = true;
        _peelTimer = _peelTime;
        ForceColor(_inner);
        Juice.Split(transform.position, InitialColor);
        Juice.Sfx(SfxId.ShellBreak, 1.4f, 0.7f);
        RefreshCore();
        return true;
    }
}
