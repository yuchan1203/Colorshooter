using UnityEngine;

// 플레이어를 조준(예고선)한 뒤 돌진하는 적. 돌진 직전 구간에서는 방향이 고정된다.
public class DiverEnemy : Enemy
{
    [SerializeField] private float _hoverY = 3.6f;
    [SerializeField] private float _enterSpeed = 2.5f;
    [SerializeField] private float _aimTime = 1.8f;
    [SerializeField] private float _lockTime = 0.6f;
    [SerializeField] private float _dashSpeed = 9f;
    [SerializeField] private float _exitHalfWidth = 7f;
    [SerializeField] private float _exitTopY = 8f;

    private enum State { Enter, Aim, Dash }

    private State _state = State.Enter;
    private Transform _target;
    private Vector2 _direction = Vector2.down;
    private float _timer;
    private SpriteRenderer _telegraph;
    private SpriteRenderer _telegraphBase;

    // 조준할 때 웅크리고(가로로 퍼짐), 돌진할 때 앞뒤로 늘어난다. 몸은 돌리지 않는다.
    protected override Vector2 ShapeScale
    {
        get
        {
            switch (_state)
            {
                case State.Aim:
                    float t = Mathf.Clamp01(1f - _timer / _aimTime);
                    return Vector2.Lerp(Vector2.one, new Vector2(1.13f, 0.82f), Mathf.SmoothStep(0f, 1f, t));
                case State.Dash:
                    return new Vector2(0.82f, 1.28f);
                default:
                    return Vector2.one;
            }
        }
    }

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _target = targetPlayer;
    }

    private void OnDestroy()
    {
        if (_telegraph != null) Destroy(_telegraph.gameObject);
        if (_telegraphBase != null) Destroy(_telegraphBase.gameObject);
    }

    protected override void Move()
    {
        float dt = Dt;

        switch (_state)
        {
            case State.Enter:
                if (DescendTo(_hoverY, _enterSpeed, dt))
                {
                    _state = State.Aim;
                    _timer = _aimTime;
                    Juice.Sfx(SfxId.DashWarn);
                }
                break;

            case State.Aim:
                _timer -= dt;
                if (_timer > _lockTime) UpdateAim();
                UpdateTelegraph();
                if (_timer <= 0f)
                {
                    _state = State.Dash;
                    Juice.Sfx(SfxId.DiveStart);
                    if (_telegraph != null) _telegraph.enabled = false;
                    if (_telegraphBase != null) _telegraphBase.enabled = false;
                }
                break;

            case State.Dash:
                Vector3 position = transform.position + (Vector3)(_direction * (_dashSpeed * SpeedMultiplier * dt));
                transform.position = position;
                // 옆이나 위로 벗어난 경우만 처리한다. (아래쪽은 기본 처리)
                if (Mathf.Abs(position.x) > _exitHalfWidth || position.y > _exitTopY) Destroy(gameObject);
                break;
        }
    }

    private void UpdateAim()
    {
        _direction = DirectionTo(_target, _direction);
        // 항상 아래쪽으로만 돌진한다.
        if (_direction.y > -0.25f)
        {
            _direction.y = -0.25f;
            _direction.Normalize();
        }
    }

    // 예고선: 짙은 바탕 띠 위에 붉은 점선. 방향이 고정되면 굵어지며 깜빡인다.
    private void UpdateTelegraph()
    {
        if (_telegraph == null)
        {
            GameObject baseObj = new GameObject("DiverTelegraphBase");
            _telegraphBase = baseObj.AddComponent<SpriteRenderer>();
            _telegraphBase.sprite = ProcSprites.Square;
            _telegraphBase.sortingOrder = 29;

            GameObject obj = new GameObject("DiverTelegraph");
            _telegraph = obj.AddComponent<SpriteRenderer>();
            Sprite dash = Look != null && Look.Entry != null ? Look.Entry.FindPart("Dash")?.Sprite : null;
            if (dash != null)
            {
                _telegraph.sprite = dash;
                _telegraph.drawMode = SpriteDrawMode.Tiled;
            }
            else
            {
                _telegraph.sprite = ProcSprites.Square;
            }
            _telegraph.sortingOrder = 30;
        }

        bool locked = _timer <= _lockTime;
        float blink = locked ? (Mathf.Sin(Time.time * 40f) > 0f ? 0.9f : 0.35f) : 0.55f;
        _telegraph.color = new Color(1f, 0.25f, 0.25f, blink);
        _telegraphBase.color = new Color(0.05f, 0.07f, 0.13f, blink * 0.45f);

        Vector2 origin = transform.position;
        Vector2 end = origin + _direction * 14f;
        float width = locked ? 0.14f : 0.08f;
        ProcSprites.PlaceLine(_telegraphBase.transform, origin, end, width * 1.9f);
        PlaceDashed(_telegraph, origin, end, width);
    }

    // 타일 점선은 크기 대신 그림 크기(size)로 길이를 맞춘다.
    private static void PlaceDashed(SpriteRenderer renderer, Vector2 a, Vector2 b, float width)
    {
        if (renderer.drawMode != SpriteDrawMode.Tiled)
        {
            ProcSprites.PlaceLine(renderer.transform, a, b, width);
            return;
        }

        Vector2 delta = b - a;
        Transform t = renderer.transform;
        t.position = new Vector3((a.x + b.x) * 0.5f, (a.y + b.y) * 0.5f, 0f);
        t.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        float dashHeight = renderer.sprite.bounds.size.y;
        float scale = width / dashHeight;
        t.localScale = new Vector3(scale, scale, 1f);
        renderer.size = new Vector2(delta.magnitude / scale, dashHeight);
    }
}
