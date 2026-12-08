using UnityEngine;

// 대기 → 예고(가는 선) → 발사(굵은 빔)를 반복하는 세로 레이저. 발사 중 빔 안의 플레이어만 피해를 입는다.
public class LaserLane : MonoBehaviour
{
    // 예고가 시작될 때 레이저의 x. 첫 만남 표시(FirstEncounter)가 듣는다.
    public static event System.Action<float> Warned;

    private enum Phase { Delay, Idle, Warn, Fire }

    private const float BeamHeight = 18f;
    private const float PlayerHalfWidth = 0.3f;

    private LaserData _data;
    private Transform _player;
    private SpriteRenderer _renderer;
    private Phase _phase = Phase.Delay;
    private float _timer;
    private float _originX;
    private float _sweepPhase;
    private bool _hitThisBurst;

    public void Init(LaserData data, Transform player)
    {
        _data = data;
        _player = player;
        _originX = data.X;
        _timer = Mathf.Max(0f, data.StartDelay);

        _renderer = gameObject.AddComponent<SpriteRenderer>();
        _renderer.sprite = ProcSprites.Square;
        _renderer.sortingOrder = 40;
        _renderer.enabled = false;

        transform.position = new Vector3(data.X, 0f, 0f);
    }

    private void Update()
    {
        if (_data == null) return;

        float dt = Time.deltaTime * GameClock.EnemyScale;

        if (_data.SweepRange > 0f)
        {
            _sweepPhase += dt * _data.SweepSpeed;
            Vector3 p = transform.position;
            p.x = _originX + Mathf.Sin(_sweepPhase) * _data.SweepRange;
            transform.position = p;
        }

        _timer -= dt;

        switch (_phase)
        {
            case Phase.Delay:
                if (_timer <= 0f) EnterIdle();
                break;

            case Phase.Idle:
                if (_timer <= 0f) EnterWarn();
                break;

            case Phase.Warn:
                UpdateWarn();
                if (_timer <= 0f) EnterFire();
                break;

            case Phase.Fire:
                UpdateFire();
                if (_timer <= 0f) EnterIdle();
                break;
        }
    }

    private void EnterIdle()
    {
        _phase = Phase.Idle;
        _timer = Mathf.Max(0.5f, _data.Interval);
        _renderer.enabled = false;
    }

    private void EnterWarn()
    {
        _phase = Phase.Warn;
        _timer = Mathf.Max(0.3f, _data.WarnTime);
        _renderer.enabled = true;
        Juice.Sfx(SfxId.LaserWarn);
        Warned?.Invoke(transform.position.x);
    }

    private void UpdateWarn()
    {
        float urgency = 1f - Mathf.Clamp01(_timer / Mathf.Max(0.3f, _data.WarnTime));
        float blink = Mathf.Sin(Time.time * Mathf.Lerp(10f, 45f, urgency)) > 0f ? 0.6f : 0.2f;
        _renderer.color = new Color(1f, 0.2f, 0.2f, blink);
        transform.localScale = new Vector3(0.1f, BeamHeight, 1f);
    }

    private void EnterFire()
    {
        _phase = Phase.Fire;
        _timer = Mathf.Max(0.2f, _data.ActiveTime);
        _hitThisBurst = false;
        Juice.LaserFire(transform.position.x);
    }

    private void UpdateFire()
    {
        float life = Mathf.Clamp01(_timer / Mathf.Max(0.2f, _data.ActiveTime));
        float fade = Mathf.Clamp01(life / 0.25f);
        float width = _data.Width * Mathf.Lerp(0.3f, 1f, fade);

        _renderer.color = new Color(1f, 0.35f, 0.3f, 0.35f + 0.65f * fade);
        transform.localScale = new Vector3(width, BeamHeight, 1f);

        if (_hitThisBurst || _player == null) return;

        if (Mathf.Abs(_player.position.x - transform.position.x) < width * 0.5f + PlayerHalfWidth)
        {
            _hitThisBurst = true;
            HealthComponent health = _player.GetComponentInParent<HealthComponent>();
            if (health != null) health.TakeDamage(1);
        }
    }
}
