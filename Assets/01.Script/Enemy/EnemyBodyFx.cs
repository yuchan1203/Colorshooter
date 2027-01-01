using UnityEngine;

// 적 몸(루트)의 크기·색 반응: 등장 팝인, 숨쉬기, 색 변경 펀치, 헛탄 찌그러짐, 부풂, 페널티 플래시.
// 언제 반응할지는 Enemy가 정하고 여기서는 그리기만 한다. 꾸밈이라 실제 시간으로 돈다.
public class EnemyBodyFx
{
    private const float SpawnPopDuration = 0.22f;
    private const float FlashDuration = 0.18f;
    private const float DeflectDuration = 0.12f;
    private static readonly Color PenaltyFlashColor = new Color(0.12f, 0.12f, 0.12f);

    private readonly Transform _transform;
    private readonly SpriteRenderer _renderer;
    private readonly float _punchDuration;
    private readonly float _punchScale;
    private readonly float _bobPhase;
    private Vector3 _baseScale;
    private float _spawnTimer = SpawnPopDuration;
    private float _punchTimer;
    private float _deflectTimer;
    private float _flashTimer;
    private float _pulseTimer;
    private float _pulseDuration;
    private float _pulseAmount;

    public EnemyBodyFx(Transform transform, SpriteRenderer renderer, float punchDuration, float punchScale)
    {
        _transform = transform;
        _renderer = renderer;
        _punchDuration = punchDuration;
        _punchScale = punchScale;
        _baseScale = transform.localScale;
        _bobPhase = Random.value * Mathf.PI * 2f;
    }

    public void ScaleBase(float factor) => _baseScale *= factor;

    public void PopIn() => _spawnTimer = SpawnPopDuration;

    public void Punch() => _punchTimer = _punchDuration;

    public void Deflect() => _deflectTimer = DeflectDuration;

    public void PenaltyFlash() => _flashTimer = FlashDuration;

    // 잠깐 크게 부풀었다 돌아온다.
    public void Pulse(float amount, float duration)
    {
        _pulseAmount = amount;
        _pulseDuration = duration;
        _pulseTimer = duration;
    }

    // shape는 종류별 모양 변형(가로·세로 배율), color는 플래시가 돌아갈 지금 색이다.
    public void Tick(Vector2 shape, ColorType color)
    {
        UpdateScale(shape);
        UpdateFlash(color);
    }

    // 스케일 = 등장 팝인 × 색 변경 펀치 × 헛탄 찌그러짐 × 숨쉬기 × 부풂 × 모양 변형
    private void UpdateScale(Vector2 shape)
    {
        float scale = 1f;

        if (_spawnTimer > 0f)
        {
            _spawnTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(_spawnTimer / SpawnPopDuration);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            scale *= Mathf.Lerp(0.2f, 1f, eased) * (1f + 0.15f * Mathf.Sin(t * Mathf.PI));
        }

        scale *= 1f + 0.035f * Mathf.Sin(Time.time * 5f + _bobPhase);

        if (_punchTimer > 0f)
        {
            _punchTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(_punchTimer / _punchDuration);
            scale *= Mathf.Lerp(1f, _punchScale, t);
        }

        float squashX = 1f;
        if (_deflectTimer > 0f)
        {
            _deflectTimer -= Time.deltaTime;
            float t = Mathf.Clamp01(_deflectTimer / DeflectDuration);
            squashX = Mathf.Lerp(1f, 0.78f, t);
        }

        if (_pulseTimer > 0f)
        {
            _pulseTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(_pulseTimer / _pulseDuration);
            // 빠르게 부풀고(앞 30%) 살짝 줄었다가 돌아온다.
            scale *= 1f + _pulseAmount * (t < 0.3f ? t / 0.3f : Mathf.Cos((t - 0.3f) / 0.7f * Mathf.PI * 1.5f) * (1f - t));
        }

        _transform.localScale = new Vector3(_baseScale.x * scale * squashX * shape.x, _baseScale.y * scale * shape.y, _baseScale.z);
    }

    private void UpdateFlash(ColorType color)
    {
        if (_flashTimer <= 0f || _renderer == null) return;

        _flashTimer -= Time.deltaTime;
        float t = Mathf.Clamp01(_flashTimer / FlashDuration);
        _renderer.color = Color.Lerp(color.ToColor(), PenaltyFlashColor, t);
    }
}
