using UnityEngine;

// 순간이동 슬라임(GameDesign 6.1): 맞는 색에 맞아 색이 줄었지만 남아 있으면 0.3초(적 시계) 뒤
// 반경 1.5 안의 다른 자리(게임 영역 위쪽 70% 안)로 뿅 옮긴다. 틀린 색에는 옮기지 않는다.
public class TeleportEnemy : NormalEnemy
{
    [SerializeField] private float _delay = 0.3f;
    [SerializeField] private float _radius = 1.5f;
    private const float MaxX = 1.9f;
    private const float PopTime = 0.18f;

    private ColorType _before;
    private float _timer = -1f;
    private float _popTimer;

    protected override ColorType ResolveHit(ColorType bulletColor, HitMode mode)
    {
        _before = CurrentColor;
        return base.ResolveHit(bulletColor, mode);
    }

    protected override void OnHitApplied(ColorType bulletColor, bool wild)
    {
        if (wild || !IsInPlay) return;
        if (CurrentColor.BitCount() < _before.BitCount()) _timer = _delay;
    }

    // 옮기기 직전에는 오그라들고, 옮긴 뒤에는 톡 튀어나온다.
    protected override Vector2 ShapeScale
    {
        get
        {
            if (_timer > 0f)
            {
                float t = 1f - _timer / _delay;
                return new Vector2(1f - 0.5f * t, 1f + 0.3f * t);
            }
            if (_popTimer > 0f)
            {
                float t = _popTimer / PopTime;
                return Vector2.one * (1f - 0.4f * t);
            }
            return Vector2.one;
        }
    }

    protected override void Move()
    {
        if (_popTimer > 0f) _popTimer -= Time.deltaTime;
        if (_timer > 0f)
        {
            _timer -= Dt;
            if (_timer <= 0f) Jump();
            return;
        }
        base.Move();
    }

    private void Jump()
    {
        float top = PlayfieldCamera.FieldTop - 0.5f;
        float bottom = PlayfieldCamera.FieldBottom + (PlayfieldCamera.FieldTop - PlayfieldCamera.FieldBottom) * 0.3f;
        Vector2 from = transform.position;
        Vector2 to = from;
        for (int i = 0; i < 12; i++)
        {
            Vector2 candidate = from + Random.insideUnitCircle.normalized * Random.Range(_radius * 0.6f, _radius);
            candidate.x = Mathf.Clamp(candidate.x, -MaxX, MaxX);
            candidate.y = Mathf.Clamp(candidate.y, bottom, top);
            if (Vector2.Distance(candidate, from) < _radius * 0.5f) continue;
            to = candidate;
            break;
        }
        Juice.Split(from, CurrentColor, false);
        transform.position = new Vector3(to.x, to.y, transform.position.z);
        Juice.Split(to, CurrentColor, false);
        Juice.Sfx(SfxId.Teleport);
        _popTimer = PopTime;
    }
}
