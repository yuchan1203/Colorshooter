using UnityEngine;

// 돌진형. 화면 위쪽에서 멈춰 플레이어를 조준하고(붉은 예고선), 잠시 뒤 그 방향으로 빠르게 돌진한다.
// 돌진 직전 마지막 구간에서는 방향이 고정되므로, 예고선이 굳으면 옆으로 피하면 된다.
// 돌진 중에도 색을 맞춰 쏘면 처치할 수 있다.
public class DiverEnemy : Enemy
{
    [SerializeField] private float _hoverY = 3.6f;
    [SerializeField] private float _enterSpeed = 2.5f;
    [SerializeField] private float _aimTime = 1.8f;
    [SerializeField] private float _lockTime = 0.6f;
    [SerializeField] private float _dashSpeed = 9f;

    private enum State { Enter, Aim, Dash }

    private State _state = State.Enter;
    private Transform _target;
    private Vector2 _direction = Vector2.down;
    private float _timer;
    private SpriteRenderer _telegraph;

    protected override void Awake()
    {
        base.Awake();
        AttachBadge("!", new Color(0.7f, 0f, 0f));
    }

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _target = targetPlayer;
    }

    private void OnDestroy()
    {
        if (_telegraph != null) Destroy(_telegraph.gameObject);
    }

    protected override void Move()
    {
        Vector3 position = transform.position;
        float dt = Dt;

        switch (_state)
        {
            case State.Enter:
                position.y -= _enterSpeed * SpeedMultiplier * dt;
                if (position.y <= _hoverY)
                {
                    position.y = _hoverY;
                    _state = State.Aim;
                    _timer = _aimTime;
                    Juice.Sfx(SfxId.DashWarn);
                }
                transform.position = position;
                break;

            case State.Aim:
                _timer -= dt;
                if (_timer > _lockTime) UpdateAim();
                UpdateTelegraph();
                if (_timer <= 0f)
                {
                    _state = State.Dash;
                    if (_telegraph != null) _telegraph.enabled = false;
                }
                break;

            case State.Dash:
                position += (Vector3)(_direction * (_dashSpeed * SpeedMultiplier * dt));
                transform.position = position;
                // 옆이나 위로 화면을 벗어났다면 제거한다. (아래쪽은 기본 처리)
                if (Mathf.Abs(position.x) > 7f || position.y > 8f) Destroy(gameObject);
                break;
        }
    }

    private void UpdateAim()
    {
        if (_target == null) return;

        Vector2 toTarget = (Vector2)_target.position - (Vector2)transform.position;
        if (toTarget.sqrMagnitude < 0.01f) return;

        _direction = toTarget.normalized;
        // 항상 아래쪽으로만 돌진한다.
        if (_direction.y > -0.25f)
        {
            _direction.y = -0.25f;
            _direction.Normalize();
        }
    }

    private void UpdateTelegraph()
    {
        if (_telegraph == null)
        {
            GameObject obj = new GameObject("DiverTelegraph");
            _telegraph = obj.AddComponent<SpriteRenderer>();
            _telegraph.sprite = ProcSprites.Square;
            _telegraph.sortingOrder = 30;
        }

        // 고정 구간에서는 빠르게 깜빡여 곧 돌진함을 알린다.
        bool locked = _timer <= _lockTime;
        float blink = locked ? (Mathf.Sin(Time.time * 40f) > 0f ? 0.7f : 0.25f) : 0.3f;
        _telegraph.color = new Color(1f, 0.2f, 0.2f, blink);

        Vector2 origin = transform.position;
        PlaceTelegraph(origin, origin + _direction * 14f, locked ? 0.16f : 0.08f);
    }

    private void PlaceTelegraph(Vector2 a, Vector2 b, float width)
    {
        ProcSprites.PlaceLine(_telegraph.transform, a, b, width);
    }
}
