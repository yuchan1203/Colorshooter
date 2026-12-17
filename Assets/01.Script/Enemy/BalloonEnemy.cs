using UnityEngine;

// 풍선 슬라임(GameDesign 6.1): 4초마다(적 시계) 아직 없는 원색 하나를 삼키며 조금 커진다. 흰색이 되면 멈춘다.
// 삼키기 0.5초 전부터 볼을 부풀린다. 맞아서 생기는 변화가 아니라 안전 효과 중에도 삼킨다.
public class BalloonEnemy : NormalEnemy
{
    [SerializeField] private float _swallowInterval = 4f;
    [SerializeField] private float _warnTime = 0.5f;
    [SerializeField] private float _growPerColor = 0.12f;

    private float _timer;

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _timer = _swallowInterval;
    }

    protected override Vector2 ShapeScale
    {
        get
        {
            float size = 1f + _growPerColor * Mathf.Max(0, CurrentColor.BitCount() - 1);
            if (CanSwallow && _timer < _warnTime)
            {
                float t = 1f - _timer / _warnTime;
                float puff = t * 0.12f + Mathf.Sin(Time.time * 40f) * 0.02f * t;
                return new Vector2(size * (1f + puff), size * (1f + puff * 0.6f));
            }
            return new Vector2(size, size);
        }
    }

    private bool CanSwallow => CurrentColor != ColorType.None && CurrentColor != ColorType.White;

    protected override void Move()
    {
        base.Move();
        if (!CanSwallow) return;

        _timer -= Dt;
        if (_timer > 0f) return;
        _timer = _swallowInterval;

        ColorType missing = ColorType.White & ~CurrentColor;
        int count = missing.BitCount();
        int pick = Random.Range(0, count);
        foreach (ColorType primary in ColorTypeExtensions.Primaries)
        {
            if ((missing & primary) == 0) continue;
            if (pick-- > 0) continue;
            ForceColor(CurrentColor | primary);
            Juice.EnemyHit(transform.position, CurrentColor);
            Juice.Sfx(SfxId.Split, 1.5f, 0.7f);
            break;
        }
    }
}
