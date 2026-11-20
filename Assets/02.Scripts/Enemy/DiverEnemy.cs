using UnityEngine;

// 플레이어를 조준(예고선)한 뒤 돌진하는 적. 돌진 직전 구간에서는 방향이 고정된다.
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
                // 옆이나 위로 벗어난 경우만 처리한다. (아래쪽은 기본 처리)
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
