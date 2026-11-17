using UnityEngine;

// 카멜레온. 일정 시간마다 색 비트가 한 칸씩 순환한다. (빨강 → 초록 → 파랑 → 빨강, 노랑 → 청록 → 자홍 → 노랑)
// 바뀌기 직전에는 몸이 작게 떨려서 타이밍을 읽을 수 있다. 흰색은 바뀌지 않는다.
public class ChameleonEnemy : NormalEnemy
{
    [SerializeField] private float _cycleInterval = 2.2f;
    [SerializeField] private float _warnTime = 0.45f;

    private float _timer;
    private float _baseX;
    private bool _baseXSet;

    protected override void Awake()
    {
        base.Awake();
        AttachBadge("~", new Color(0.1f, 0.1f, 0.1f));
    }

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _timer = _cycleInterval;
    }

    protected override void Move()
    {
        base.Move();

        _timer -= Dt;

        // 변신 직전 경고: 좌우로 잔떨림
        if (_timer < _warnTime && _timer > 0f)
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

    // R/G/B 3비트를 왼쪽으로 한 칸 돌린다. (B 다음은 R)
    private static ColorType Rotate(ColorType color)
    {
        int mask = (int)color & (int)ColorType.White;
        int rotated = ((mask << 1) | (mask >> 2)) & (int)ColorType.White;
        return (ColorType)rotated;
    }
}
