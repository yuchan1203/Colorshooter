using UnityEngine;

// 틀린 색을 흡수해 색이 늘어나는 적(GameDesign 6.1). 입을 다물었다 벌렸다 하며, 벌린 동안 틀린 색을 맞으면 두 비트를 삼키고
// 다문 동안은 보통 토글이다. 맞는 색은 언제나 지운다. 안전 모드·안전 효과에서는 일반 적과 같다.
public class AbsorberEnemy : NormalEnemy
{
    [SerializeField] private int _absorbBits = 2;
    [SerializeField] private float _shutTime = 1.5f;
    [SerializeField] private float _openTime = 1f;
    [Tooltip("입을 벌리기 전 볼이 부푸는 시간(입을 다문 시간 안)")]
    [SerializeField] private float _warnTime = 0.4f;

    private const float OpenAnimTime = 0.12f;   // 입이 벌어지고 닫히는 그림 시간(실제 시간)
    private const float SwirlSpeed = -300f;      // 소용돌이 회전(도/초, 실제 시간)
    private const float CheekPuff = 0.08f;       // 볼이 부풀 때 가로로 늘어나는 양

    private float _timer;
    private bool _open;
    private float _openAmount;                   // 입 그림 0(다묾)~1(벌림)
    private SpriteRenderer _mouth;
    private SpriteRenderer _swirl;
    private SpriteRenderer _shut;
    private Vector3 _mouthScale = Vector3.one;

    public bool MouthOpen => _open;

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _open = false;
        _timer = _shutTime;
        _openAmount = 0f;
        BuildMouth();
        ApplyMouth();
    }

    private void BuildMouth()
    {
        if (Look == null || _mouth != null) return;
        Look.UseFace("Face");
        _mouth = Look.NewPart("Mouth");
        _swirl = Look.NewPart("Swirl");
        _shut = Look.NewPart("MouthShut");
        if (_mouth != null) _mouthScale = _mouth.transform.localScale;
    }

    protected override void Move()
    {
        base.Move();

        _timer -= Dt;
        if (_timer <= 0f)
        {
            _open = !_open;
            _timer += _open ? _openTime : _shutTime;
        }

        float target = _open ? 1f : 0f;
        _openAmount = Mathf.MoveTowards(_openAmount, target, Time.deltaTime / OpenAnimTime);
        ApplyMouth();
    }

    // 다문 동안은 가는 입, 벌리면 입이 세로로 벌어지며 소용돌이가 돈다.
    private void ApplyMouth()
    {
        if (_mouth == null) return;
        bool showOpen = _openAmount > 0f;
        _mouth.enabled = showOpen;
        if (_swirl != null) _swirl.enabled = showOpen;
        if (_shut != null) _shut.enabled = !showOpen;
        if (!showOpen) return;

        float open = Mathf.Lerp(0.25f, 1f, _openAmount);
        _mouth.transform.localScale = new Vector3(_mouthScale.x, _mouthScale.y * open, _mouthScale.z);
        if (_swirl != null)
        {
            _swirl.transform.localScale = new Vector3(1f, open, 1f);
            _swirl.transform.Rotate(0f, 0f, SwirlSpeed * Time.deltaTime);
        }
    }

    // 입을 벌리기 직전 볼이 부푼다(다문 시간의 끝).
    protected override Vector2 ShapeScale
    {
        get
        {
            if (_open || _warnTime <= 0f || _timer >= _warnTime) return base.ShapeScale;
            float k = 1f - _timer / _warnTime;
            return Vector2.Scale(base.ShapeScale, new Vector2(1f + CheekPuff * k, 1f - CheekPuff * 0.4f * k));
        }
    }

    protected override ColorType ResolveHit(ColorType bulletColor, HitMode mode)
    {
        if (mode == HitMode.Safe || !_open) return base.ResolveHit(bulletColor, mode);

        ColorType current = CurrentColor;
        ColorType remaining = current & ~bulletColor;
        ColorType wrong = bulletColor & ~current & ColorType.White;

        if (wrong == ColorType.None) return remaining & ColorType.White;

        // 틀린 색을 우선 흡수하고, 모자라면 아직 없는 다른 색으로 채워 총 _absorbBits개를 더한다.
        ColorType absorbed = ColorType.None;
        int count = 0;
        count = Absorb(wrong, ref absorbed, count);
        count = Absorb(ColorType.White & ~remaining & ~absorbed, ref absorbed, count);

        // 틀린 색을 삼키면 "꿀꺽" 하며 크게 부풀었다 돌아온다.
        Pulse(0.24f, 0.55f);

        return (remaining | absorbed) & ColorType.White;
    }

    private int Absorb(ColorType candidates, ref ColorType absorbed, int count)
    {
        foreach (ColorType primary in ColorTypeExtensions.Primaries)
        {
            if (count >= _absorbBits) break;
            if (!candidates.Has(primary)) continue;

            absorbed |= primary;
            count++;
        }
        return count;
    }
}
