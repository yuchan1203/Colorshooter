using UnityEngine;
using UnityEngine.EventSystems;

// 메인 화면 배경에 떠다니는 색 슬라임 하나(GameDesign 7.3·8.8). MainSceneAmbient가 만들고 색·자리·속도를 정해 준다.
// 천천히 떠다니며 옆으로 흔들리다가 좌우로 완전히 나가면 반대편 바깥에서 다시 들어온다. 몇 초마다 눈을 깜빡인다.
// 위·아래 가장자리에서는 잘리지 않도록 말랑한 벽을 만난 듯 가장자리 구간(EdgeZone)에서 감속하며 납작해지고 흐려진 뒤 되돌아온다.
// 누르면 주인에게 알리고, 터진 뒤에는 숨어 있다가 주인이 정해 준 모습으로 다시 튀어나온다.
[RequireComponent(typeof(SlimeGraphic))]
public class AmbientShape : MonoBehaviour, IPointerDownHandler
{
    private const float SpawnDuration = 0.5f;
    private const float PopDuration = 0.16f;
    private const float PopScale = 1.4f;
    private const float BreathAmount = 0.03f;
    private const float BreathSpeed = 1.6f;
    private const float VisualRatio = 1.1f;  // 눈에 보이는 반지름 / 몸 반지름(그림자·윤곽 흐림까지)
    private const float BlinkIntervalMin = 2.5f;
    private const float BlinkIntervalMax = 4.5f;
    private const float BlinkDuration = 0.12f;
    private const float MaxStep = 0.1f;   // 앱이 백그라운드에서 돌아온 첫 프레임에 멀리 튀지 않게 한 프레임 시간을 자른다

    // 위·아래 가장자리(말랑한 벽). 몸이 영역 끝에 닿기 전 EdgeZone 구간에서 감속해 끝에서 멈추고 되돌아온다.
    public const float EdgeZone = 64f;
    public const float MaxWobble = 18f;          // 옆 흔들림 최대 폭. 위·아래로 흔들릴 때도 잘리지 않게 한계에서 뺀다
    private const float EdgeAlpha = 0.5f;        // 한계에서 되돌아설 때의 투명도(1 = 불투명)
    private const float EdgeSquashX = 0.08f;     // 한계에서 가로로 퍼지는 정도
    private const float EdgeSquashY = 0.12f;     // 한계에서 세로로 눌리는 정도
    private const float TurnSpeed = 3f;          // 멈춘 뒤 돌아서는 첫 속도
    private const float ReturnAccel = 45f;       // 돌아서서 원래 속도를 되찾는 가속도(초당 속도 변화)

    private enum State
    {
        Spawning,
        Floating,
        Popping,
        Hidden
    }

    private MainSceneAmbient _owner;
    private SlimeGraphic _graphic;
    private SlimeEyes _eyes;
    private RectTransform _rect;
    private State _state = State.Hidden;
    private float _timer;
    private float _popFromScale;
    private Vector2 _center;   // 흔들림을 뺀 기준 위치
    private Vector2 _velocity;
    private float _cruiseY;         // 가장자리 구간 밖에서의 세로 속력(돌아올 때 되찾을 속도)
    private float _edge;            // 가장자리 구간 안으로 들어간 정도 0 ~ 1
    private float _popFromAlpha = 1f;
    private float _wobbleAmplitude;
    private float _wobbleSpeed;
    private float _phase;
    private float _untilBlink;      // 다음 깜빡임까지 남은 시간
    private float _blinkTime = -1f; // 깜빡이는 중이면 0 ~ BlinkDuration

    public ColorType ColorType { get; private set; }
    public bool IsPoppable => (_state == State.Spawning && _timer >= 0f) || _state == State.Floating;
    public bool IsVisible => _state != State.Hidden;
    public Vector2 Position => _rect.anchoredPosition;
    public float BodyRadius => _graphic.BodyRadius;
    public float VisualRadius => _graphic.BodyRadius * VisualRatio;

    public void Init(MainSceneAmbient owner)
    {
        _owner = owner;
        _rect = (RectTransform)transform;
        _graphic = GetComponent<SlimeGraphic>();

        // 눈은 몸과 함께 커지고 사라지도록 자식으로 둔다. 누름은 몸이 받는다.
        GameObject eyes = new GameObject("Eyes", typeof(RectTransform), typeof(SlimeEyes));
        eyes.transform.SetParent(_rect, false);
        _eyes = eyes.GetComponent<SlimeEyes>();
        _eyes.raycastTarget = false;
        SetVisible(false);
    }

    // delay초 뒤에 position에서 튀어나온다. 윤곽은 바탕색의 짙은 톤이다.
    public void Spawn(ColorType colorType, Color color, Vector2 position, float size, Vector2 velocity, float delay)
    {
        ColorType = colorType;
        _graphic.SetColors(color, UIPalette.ToneEdge(color));
        _rect.sizeDelta = new Vector2(size, size);
        SlimeUi.PlaceEyes(_graphic, _eyes);
        _center = position;
        _velocity = velocity;
        _cruiseY = Mathf.Abs(velocity.y);
        _edge = 0f;
        _popFromAlpha = 1f;
        _wobbleAmplitude = Random.Range(8f, MaxWobble);
        _wobbleSpeed = Random.Range(0.6f, 1.2f);
        _phase = Random.value * Mathf.PI * 2f;
        _untilBlink = Random.Range(BlinkIntervalMin, BlinkIntervalMax);
        _blinkTime = -1f;
        _eyes.Blink = 0f;

        _state = State.Spawning;
        _timer = -delay;
        ApplyTransform(0f);
        SetVisible(true);
        SetAlpha(0f);
    }

    public void Pop()
    {
        if (!IsPoppable) return;

        _state = State.Popping;
        _timer = 0f;
        _popFromScale = _rect.localScale.x;
        _popFromAlpha = EdgeFade();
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
                ApplyTransform(JellyMotion.Pop(p));
                SetAlpha(Mathf.Clamp01(p * 4f) * EdgeFade());
                if (p >= 1f) _state = State.Floating;
                break;

            case State.Floating:
                Drift(dt);
                ApplyTransform(1f + BreathAmount * Mathf.Sin(Time.unscaledTime * BreathSpeed + _phase));
                SetAlpha(EdgeFade());
                UpdateBlink(dt);
                break;

            case State.Popping:
                // 부풀면서 사라진다. 조각은 주인이 AmbientBurst로 따로 뿌린다.
                float q = Mathf.Clamp01(_timer / PopDuration);
                _rect.localScale = Vector3.one * Mathf.Lerp(_popFromScale, PopScale, 1f - (1f - q) * (1f - q));
                SetAlpha((1f - q) * _popFromAlpha);
                if (q >= 1f)
                {
                    _state = State.Hidden;
                    SetVisible(false);
                    if (_owner != null) _owner.OnShapeHidden(this);
                }
                break;
        }
    }

    // 기준 위치를 옮긴다. 좌우는 그림자까지 완전히 나가면 반대편 바깥으로 보내고, 위·아래는 말랑한 벽(SoftWallY)으로 되돌린다.
    // 세로 Wrap은 화면 크기가 바뀌어 영역 한참 밖으로 밀려난 경우를 위한 안전장치다.
    private void Drift(float dt)
    {
        SoftWallY(dt);
        _center += _velocity * dt;

        Vector2 half = _owner.HalfSize;
        float margin = VisualRadius * 1.1f + _wobbleAmplitude;
        _center.x = Wrap(_center.x, half.x + margin);
        _center.y = Wrap(_center.y, half.y + margin);
    }

    // 위·아래 한계(몸·그림자·흔들림이 영역 안에 남는 자리) 앞 EdgeZone 구간에 들어서면 남은 거리에 맞춰 감속해 한계에서 멈춘 뒤
    // 되돌아서 원래 속도를 되찾는다. 구간 안에서는 _edge(0 ~ 1)로 납작해지고 흐려진다.
    private void SoftWallY(float dt)
    {
        float limit = _owner.HalfSize.y - VisualRadius - _wobbleAmplitude;
        float sign = _center.y >= 0f ? 1f : -1f;
        float depth = Mathf.Abs(_center.y) - (limit - EdgeZone);

        if (depth <= 0f)
        {
            _edge = 0f;
            _cruiseY = Mathf.Abs(_velocity.y);
            return;
        }

        _edge = Mathf.Clamp01(depth / EdgeZone);
        float remain = limit - Mathf.Abs(_center.y);
        float vy = _velocity.y * sign;   // 양수면 가장자리 쪽으로 간다

        if (vy > 0f)
        {
            // 지금 속도로 남은 거리에서 딱 멈추는 감속도. 멈췄거나 한계에 닿았으면 돌아선다.
            vy -= vy * vy / (2f * Mathf.Max(remain, 1f)) * dt;
            if (remain <= 1f || vy <= TurnSpeed) vy = -TurnSpeed;
        }
        else
        {
            vy = Mathf.MoveTowards(vy, -Mathf.Max(_cruiseY, TurnSpeed), ReturnAccel * dt);
        }
        _velocity.y = vy * sign;
    }

    // 가장자리에서 흐려진 정도(1 = 불투명).
    private float EdgeFade() => Mathf.Lerp(1f, EdgeAlpha, EdgeEase());

    private float EdgeEase() => _edge * _edge * (3f - 2f * _edge);

    // -limit ~ limit 밖으로 나가면 반대편으로 감는다. 화면 크기가 바뀌어 멀리 벗어난 경우도 한 번에 돌아온다.
    private static float Wrap(float value, float limit)
    {
        if (value >= -limit && value <= limit) return value;
        return Mathf.Repeat(value + limit, limit * 2f) - limit;
    }

    // 진행 방향의 옆으로 천천히 흔들린다. 슬라임은 바닥이 평평해 기울이지 않는다.
    private void ApplyTransform(float scale)
    {
        Vector2 dir = _velocity.sqrMagnitude > 0.0001f ? _velocity.normalized : Vector2.up;
        Vector2 side = new Vector2(-dir.y, dir.x);
        _rect.anchoredPosition = _center + side * (Mathf.Sin(Time.unscaledTime * _wobbleSpeed + _phase) * _wobbleAmplitude);

        // 가장자리에 다가갈수록 벽에 눌린 듯 세로로 납작해지고 가로로 퍼진다.
        float squash = EdgeEase();
        _rect.localScale = new Vector3(scale * (1f + EdgeSquashX * squash), scale * (1f - EdgeSquashY * squash), 1f);
    }

    // 감았다가 다시 뜬다. 깜빡임 사이는 2.5~4.5초 무작위다(SlimeIdle과 같다).
    private void UpdateBlink(float dt)
    {
        if (_blinkTime < 0f)
        {
            _untilBlink -= dt;
            if (_untilBlink <= 0f) _blinkTime = 0f;
            return;
        }

        _blinkTime += dt;
        if (_blinkTime >= BlinkDuration)
        {
            _blinkTime = -1f;
            _eyes.Blink = 0f;
            _untilBlink = Random.Range(BlinkIntervalMin, BlinkIntervalMax);
            return;
        }
        _eyes.Blink = Mathf.Sin(_blinkTime / BlinkDuration * Mathf.PI);
    }

    private void SetVisible(bool visible)
    {
        _graphic.enabled = visible;
        _eyes.enabled = visible;
    }

    private void SetAlpha(float alpha)
    {
        _graphic.canvasRenderer.SetAlpha(alpha);
        _eyes.canvasRenderer.SetAlpha(alpha);
    }
}
