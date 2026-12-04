using UnityEngine;

// 일정 시간마다 색이 한 칸씩 순환하는 적 (R→G→B, Y→C→M). 흰색은 그대로다.
public class ChameleonEnemy : NormalEnemy
{
    [SerializeField] private float _cycleInterval = 2.2f;
    [SerializeField] private float _warnTime = 0.45f;

    private const float StripeAlpha = 0.45f;

    private float _timer;
    private float _baseX;
    private bool _baseXSet;

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _timer = _cycleInterval;
    }

    protected override void Move()
    {
        base.Move();

        _timer -= Dt;

        bool warning = _timer < _warnTime && _timer > 0f;
        UpdateStripes(warning);

        if (warning)
        {
            if (!_baseXSet)
            {
                _baseX = transform.position.x;
                _baseXSet = true;
            }
            Vector3 p = transform.position;
            p.x = _baseX + Mathf.Sin(Time.time * 80f) * 0.05f;
            transform.position = p;
        }
        else if (_baseXSet)
        {
            _baseXSet = false;
        }

        if (_timer > 0f) return;

        _timer = _cycleInterval;
        ColorType rotated = Rotate(CurrentColor);
        if (rotated == CurrentColor) return;

        ForceColor(rotated);
        Juice.Chameleon(transform.position, rotated);
    }

    // 물결 줄무늬는 평소 반투명이고, 바뀌기 전 떨림 동안 번쩍인다.
    private void UpdateStripes(bool warning)
    {
        SpriteRenderer stripes = Look != null ? Look.Part("Stripes") : null;
        if (stripes == null) return;

        float alpha = warning ? (Mathf.Sin(Time.time * 45f) > 0f ? 1f : 0.3f) : StripeAlpha;
        stripes.color = new Color(1f, 1f, 1f, alpha);
    }

    // R/G/B 3비트를 왼쪽으로 한 칸 돌린다. (B 다음은 R)
    private static ColorType Rotate(ColorType color)
    {
        int mask = (int)color & (int)ColorType.White;
        int rotated = ((mask << 1) | (mask >> 2)) & (int)ColorType.White;
        return (ColorType)rotated;
    }
}
