using UnityEngine;

// 슬라임 버튼·노드가 살아 있게 보이는 움직임(GameDesign 7.3): 숨쉬듯 약 3% 출렁이고 몇 초마다 눈을 깜빡인다.
// 지금 갈 수 있는 지도 노드는 통통 뛴다(Bounce). 감은 눈이면 깜빡이지 않고 숨을 천천히 쉰다.
// 몸(SlimeGraphic)의 Squash·Lift와 눈(SlimeEyes)의 Blink만 바꾸고, 실제 시간으로 돌아 일시정지 중에도 움직인다.
public class SlimeIdle : MonoBehaviour
{
    private const float BreathPeriod = 2.4f;
    private const float BreathAmount = 0.03f;
    private const float SleepBreathSlowdown = 1.5f; // 감은 눈이면 숨쉬기 주기를 이만큼 늘린다
    private const float HopPeriod = 1.1f;
    private const float HopAirTime = 0.75f;         // 한 번 뛰는 동안 공중에 있는 비율. 나머지는 땅에서 쉰다
    private const float HopRatio = 0.1f;            // 뛰는 높이 / rect 높이
    private const float BlinkIntervalMin = 2.5f;
    private const float BlinkIntervalMax = 4.5f;
    private const float BlinkDuration = 0.12f;

    [SerializeField] private SlimeGraphic _body;
    [SerializeField] private SlimeEyes _eyes;
    [Tooltip("지금 갈 수 있는 지도 노드처럼 통통 뛴다")]
    [SerializeField] private bool _bounce;

    private float _breath;          // 숨쉬기 시계. 여럿이 같이 움직이지 않게 무작위로 시작한다
    private float _hop;             // 뛰기 시계
    private float _untilBlink;      // 다음 깜빡임까지 남은 시간
    private float _blinkTime = -1f; // 깜빡이는 중이면 0 ~ BlinkDuration

    public bool Bounce
    {
        get => _bounce;
        set => _bounce = value;
    }

    // 숨쉬기 배율. 주기 2.4초로 가로·세로가 반대로 최대 3%씩 늘고 줄어 넓이는 거의 그대로다.
    public static Vector2 BreathScale(float t)
    {
        float amount = BreathAmount * Mathf.Sin(t * Mathf.PI * 2f / BreathPeriod);
        return new Vector2(1f + amount, 1f - amount);
    }

    // 뛰는 높이(0~1). 주기 1.1초 중 앞 75%는 포물선으로 떴다 내려오고 나머지는 땅에 있다.
    public static float HopHeight(float t)
    {
        float phase = Mathf.Repeat(t, HopPeriod) / HopPeriod;
        if (phase >= HopAirTime) return 0f;
        float q = phase / HopAirTime;
        return 4f * q * (1f - q);
    }

    private void Awake()
    {
        if (_body == null) _body = GetComponent<SlimeGraphic>();
        if (_eyes == null) _eyes = GetComponentInChildren<SlimeEyes>(true);
    }

    private void OnEnable()
    {
        _breath = Random.value * BreathPeriod;
        _hop = 0f;
        _untilBlink = Random.Range(BlinkIntervalMin, BlinkIntervalMax);
        _blinkTime = -1f;
    }

    private void OnDisable()
    {
        if (_body != null)
        {
            _body.Squash = Vector2.one;
            _body.Lift = 0f;
        }
        if (_eyes != null) _eyes.Blink = 0f;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        bool asleep = _eyes != null && _eyes.Style == SlimeEyeStyle.Closed;
        _breath += asleep ? dt / SleepBreathSlowdown : dt;
        _hop = _bounce ? _hop + dt : 0f;

        if (_body != null)
        {
            _body.Squash = BreathScale(_breath);
            _body.Lift = _bounce ? _body.rectTransform.rect.height * HopRatio * HopHeight(_hop) : 0f;
        }
        if (_eyes != null && !asleep) UpdateBlink(dt);
    }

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
        // 감았다가 다시 뜬다.
        _eyes.Blink = Mathf.Sin(_blinkTime / BlinkDuration * Mathf.PI);
    }
}
