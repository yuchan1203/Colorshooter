using UnityEngine;
using UnityEngine.EventSystems;

// 메인 화면 배경에 떠다니는 도형 하나. MainSceneAmbient가 만들고 색·자리·속도를 정해 준다.
// 천천히 떠다니며 옆으로 흔들리다가 화면 밖으로 완전히 나가면 반대편 바깥에서 다시 들어온다.
// 누르면 주인에게 알리고, 터진 뒤에는 숨어 있다가 주인이 정해 준 모습으로 다시 튀어나온다.
[RequireComponent(typeof(ShapeGraphic))]
public class AmbientShape : MonoBehaviour, IPointerDownHandler
{
    private const float SpawnDuration = 0.5f;
    private const float PopDuration = 0.16f;
    private const float PopScale = 1.4f;
    private const float SwayDegrees = 12f;
    private const float SwaySpeed = 0.7f;
    private const float BreathAmount = 0.03f;
    private const float BreathSpeed = 1.6f;
    private const float MaxStep = 0.1f;   // 앱이 백그라운드에서 돌아온 첫 프레임에 멀리 튀지 않게 한 프레임 시간을 자른다

    private enum State
    {
        Spawning,
        Floating,
        Popping,
        Hidden
    }

    private MainSceneAmbient _owner;
    private ShapeGraphic _graphic;
    private RectTransform _rect;
    private State _state = State.Hidden;
    private float _timer;
    private float _popFromScale;
    private Vector2 _center;   // 흔들림을 뺀 기준 위치
    private Vector2 _velocity;
    private float _wobbleAmplitude;
    private float _wobbleSpeed;
    private float _phase;

    public ColorType ColorType { get; private set; }
    public bool IsDiamond => _graphic.ShapeType == ShapeGraphic.Shape.Diamond;
    public bool IsPoppable => (_state == State.Spawning && _timer >= 0f) || _state == State.Floating;
    public bool IsVisible => _state != State.Hidden;
    public Vector2 Position => _rect.anchoredPosition;
    public float BodyRadius => _graphic.BodyRadius;
    public float VisualRadius => _graphic.VisualRadius;

    public void Init(MainSceneAmbient owner)
    {
        _owner = owner;
        _rect = (RectTransform)transform;
        _graphic = GetComponent<ShapeGraphic>();
        _graphic.enabled = false;
    }

    // delay초 뒤에 position에서 튀어나온다. 원색은 원, 2차색은 마름모다(적의 모양 표식과 같은 규칙).
    public void Spawn(ColorType colorType, Color color, Vector2 position, float size, Vector2 velocity, float delay)
    {
        ColorType = colorType;
        _graphic.ShapeType = colorType.BitCount() >= 2 ? ShapeGraphic.Shape.Diamond : ShapeGraphic.Shape.Circle;
        _graphic.color = color;
        _rect.sizeDelta = new Vector2(size, size);
        _rect.localRotation = Quaternion.identity;
        _center = position;
        _velocity = velocity;
        _wobbleAmplitude = Random.Range(8f, 18f);
        _wobbleSpeed = Random.Range(0.6f, 1.2f);
        _phase = Random.value * Mathf.PI * 2f;

        _state = State.Spawning;
        _timer = -delay;
        ApplyTransform(0f);
        _graphic.enabled = true;
        _graphic.canvasRenderer.SetAlpha(0f);
    }

    public void Pop()
    {
        if (!IsPoppable) return;

        _state = State.Popping;
        _timer = 0f;
        _popFromScale = _rect.localScale.x;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsPoppable && _owner != null) _owner.OnShapePressed(this);
    }

    private void Update()
    {
        if (_state == State.Hidden) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, MaxStep);
        _timer += dt;

        switch (_state)
        {
            case State.Spawning:
                // 나타나기 전에는 정해진 자리에서 기다린다.
                if (_timer < 0f) break;
                float p = Mathf.Clamp01(_timer / SpawnDuration);
                Drift(dt);
                ApplyTransform(StageResultPanel.StarPopScale(p));
                _graphic.canvasRenderer.SetAlpha(Mathf.Clamp01(p * 4f));
                if (p >= 1f) _state = State.Floating;
                break;

            case State.Floating:
                Drift(dt);
                ApplyTransform(1f + BreathAmount * Mathf.Sin(Time.unscaledTime * BreathSpeed + _phase));
                break;

            case State.Popping:
                // 부풀면서 사라진다. 조각은 주인이 AmbientBurst로 따로 뿌린다.
                float q = Mathf.Clamp01(_timer / PopDuration);
                _rect.localScale = Vector3.one * Mathf.Lerp(_popFromScale, PopScale, 1f - (1f - q) * (1f - q));
                _graphic.canvasRenderer.SetAlpha(1f - q);
                if (q >= 1f)
                {
                    _state = State.Hidden;
                    _graphic.enabled = false;
                    if (_owner != null) _owner.OnShapeHidden(this);
                }
                break;
        }
    }

    // 기준 위치를 옮기고, 빛번짐까지 화면 밖으로 완전히 나가면 반대편 바깥으로 보낸다.
    private void Drift(float dt)
    {
        _center += _velocity * dt;

        Vector2 half = _owner.HalfSize;
        float margin = VisualRadius * 1.1f + _wobbleAmplitude;
        _center.x = Wrap(_center.x, half.x + margin);
        _center.y = Wrap(_center.y, half.y + margin);
    }

    // -limit ~ limit 밖으로 나가면 반대편으로 감는다. 화면 크기가 바뀌어 멀리 벗어난 경우도 한 번에 돌아온다.
    private static float Wrap(float value, float limit)
    {
        if (value >= -limit && value <= limit) return value;
        return Mathf.Repeat(value + limit, limit * 2f) - limit;
    }

    // 진행 방향의 옆으로 천천히 흔들리고, 마름모는 좌우로 살짝 기울어진다.
    private void ApplyTransform(float scale)
    {
        float time = Time.unscaledTime;
        Vector2 dir = _velocity.sqrMagnitude > 0.0001f ? _velocity.normalized : Vector2.up;
        Vector2 side = new Vector2(-dir.y, dir.x);
        _rect.anchoredPosition = _center + side * (Mathf.Sin(time * _wobbleSpeed + _phase) * _wobbleAmplitude);
        _rect.localScale = new Vector3(scale, scale, 1f);
        if (IsDiamond) _rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * SwaySpeed + _phase) * SwayDegrees);
    }
}
