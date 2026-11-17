using UnityEngine;

// 세로 레이저 레인. 대기 → 예고(가는 붉은 선) → 발사(굵은 빔) 순서를 반복한다.
// 발사 중 플레이어가 빔 안에 있으면 한 번 피해를 입는다. 적과 탄에는 영향이 없다.
public class LaserLane : MonoBehaviour
{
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

        // 좌우로 왕복하는 레이저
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
    }

    private void UpdateWarn()
    {
        // 발사가 가까울수록 빠르게 깜빡이는 가는 선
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
        // 발사 끝 무렵에는 빔이 가늘어지며 사라진다.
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
