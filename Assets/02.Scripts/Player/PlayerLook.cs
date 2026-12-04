using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 플레이어 그림(GameDesign 7.2): 부품 스프라이트로 사람과 색 대포를 만들고 코드로 움직인다.
// 부품 자리는 확정 시안(Docs/InGameArtDraft.html)의 player() 좌표를 그대로 쓴다(94 = 1유닛, y 아래가 +).
// 꾸밈 동작이라 실제 시간(Time.deltaTime)으로 돌고, 일시정지 때 멈춘다.
public class PlayerLook : MonoBehaviour
{
    private const float U = 94f;
    private const float StepHalf = 0.34f;        // 다리 한쪽이 접혔다 펴지는 데 걸리는 시간
    private const float ScarfHalf = 0.42f;
    private const float TiltDegrees = 10f;
    private const float PoseRate = 12f;          // 기울기·숙이기가 목표를 따라가는 빠르기(1/초)
    private const float RecoilTime = 0.42f;
    private const float RecoilKick = 9f / U;
    private const float FlashTime = 0.17f;
    private const float HurtTime = 0.56f;
    private const float BubblePopTime = 0.2f;
    private const float PierceLength = 26f;

    private static readonly Color TankOff = new Color32(0x3e, 0x46, 0x59, 0xff);
    private static readonly Color BandOff = new Color32(0x59, 0x62, 0x7a, 0xff);
    private static readonly float[] TankX = { -13f, -1.7f, 9.6f };
    private static readonly ColorType[] TankColors = { ColorType.Red, ColorType.Green, ColorType.Blue };

    // 피격 동작: 시간(초), 기울기(도, 반시계 +), 옆 밀림(시안 좌표), 밝기 배수
    private static readonly float[] HurtKeys = { 0f, 0.042f, 0.112f, 0.196f, 0.28f, 0.378f, HurtTime };
    private static readonly float[] HurtAngle = { 0f, 4f, 9f, -7f, 4f, -2f, 0f };
    private static readonly float[] HurtShift = { 0f, -2f, -4f, 3f, 0f, 0f, 0f };
    private static readonly float[] HurtBright = { 1f, 3f, 2.2f, 1f, 2.2f, 1f, 1f };

    [Header("부품 그림 (04.Images/Player)")]
    [SerializeField] private Sprite _shadow;
    [SerializeField] private Sprite _leg;
    [SerializeField] private Sprite _torso;
    [SerializeField] private Sprite _tank;
    [SerializeField] private Sprite _tankLine;
    [SerializeField] private Sprite _tankShine;
    [SerializeField] private Sprite _scarf;
    [SerializeField] private Sprite _head;
    [SerializeField] private Sprite _barrel;
    [SerializeField] private Sprite _barrelLong;
    [SerializeField] private Sprite _band;
    [SerializeField] private Sprite _bandLine;
    [SerializeField] private Sprite _muzzle;
    [SerializeField] private Sprite _muzzleSpread;
    [SerializeField] private Sprite _grip;
    [SerializeField] private Sprite _glow;
    [SerializeField] private Sprite _spark;
    [SerializeField] private Sprite _flash;
    [SerializeField] private Sprite _flashLine;
    [SerializeField] private Sprite _bubble;

    [Header("배치")]
    [SerializeField] private int _sortingOrder = 1;
    [SerializeField] private Transform _firePoint;
    [Tooltip("이 속도(유닛/초)로 움직이면 가장 크게 기울인다")]
    [SerializeField] private float _fullPoseSpeed = 5f;

    // 밝기(피격 번쩍임)를 곱하기 전 색을 함께 들고 있다.
    private sealed class Layer
    {
        public SpriteRenderer Renderer;
        public Color Base = Color.white;
    }

    private readonly List<Layer> _layers = new List<Layer>();
    private PlayerColor _playerColor;
    private PlayerAttack _attack;
    private HealthComponent _health;

    private Transform _figure;
    private Transform _upper;
    private Transform _gun;
    private Transform _muzzleAnchor;
    private Transform _legL;
    private Transform _legR;
    private Transform _scarfT;
    private Layer _shadowLayer;
    private Layer[] _tanks;
    private Layer[] _shines;
    private Layer _barrelLayer;
    private Layer _bandLayer;
    private Layer _muzzleLayer;
    private Layer _glowLayer;
    private Layer _sparkLayer;
    private Layer _flashLayer;
    private Layer _flashLineLayer;
    private Layer _bubbleLayer;

    private float _runTime;
    private Vector3 _lastPosition;
    private float _tilt;
    private float _lean;
    private float _recoilAge = RecoilTime;
    private float _hurtAge = HurtTime;
    private float _bubbleAge;
    private float _bubblePopAge = BubblePopTime;
    private bool _bubbleShown;
    private bool _spread;
    private bool _pierce;
    private float _brightness = 1f;

    // 인트로·끝 전환 동작(GameDesign 7.2): 달려 들어오기, 달려 나가기, 쓰러지기.
    private const float RunInDistance = 3f;
    private const float RunOutTop = PlayfieldCamera.FieldTop + 2f;
    private PlayerMovement _movement;
    private Coroutine _motion;
    private Vector3 _home;
    private bool _runningIn;
    private bool _fallen;

    public Transform Muzzle => _muzzleAnchor;

    private void Awake()
    {
        _playerColor = GetComponent<PlayerColor>();
        _attack = GetComponent<PlayerAttack>();
        _health = GetComponent<HealthComponent>();
        _movement = GetComponent<PlayerMovement>();
        Build();
        _lastPosition = transform.position;
    }

    private void OnEnable()
    {
        PlayerAttack.Fired += HandleFired;
        if (_health != null)
        {
            _health.OnDamaged += HandleDamaged;
            _health.OnShieldBroken += HandleShieldBroken;
        }
    }

    private void OnDisable()
    {
        PlayerAttack.Fired -= HandleFired;
        if (_health != null)
        {
            _health.OnDamaged -= HandleDamaged;
            _health.OnShieldBroken -= HandleShieldBroken;
        }
    }

    private static Vector3 At(float x, float y) => new Vector3(x / U, -y / U, 0f);

    private void Build()
    {
        // 예전 사각형 그림이 남아 있으면 끈다.
        if (TryGetComponent<SpriteRenderer>(out var old)) old.enabled = false;

        SortingGroup group = GetComponent<SortingGroup>();
        if (group == null) group = gameObject.AddComponent<SortingGroup>();
        group.sortingOrder = _sortingOrder;

        _shadowLayer = Add("Shadow", transform, _shadow, At(4f, 64f), -10);
        _figure = Node("Figure", transform, Vector3.zero);
        _legL = Add("LegL", _figure, _leg, At(-10.5f, 24f), -5).Renderer.transform;
        _legR = Add("LegR", _figure, _leg, At(10.5f, 24f), -5).Renderer.transform;

        _upper = Node("Upper", _figure, Vector3.zero);
        Add("Torso", _upper, _torso, At(0f, 6f), 0);
        _tanks = new Layer[3];
        _shines = new Layer[3];
        for (int i = 0; i < 3; i++)
        {
            _tanks[i] = Add("Tank" + i, _upper, _tank, At(TankX[i], 4f), 1);
            Add("TankLine" + i, _upper, _tankLine, At(TankX[i], 4f), 2);
            _shines[i] = Add("TankShine" + i, _upper, _tankShine, At(TankX[i], 4f), 3);
        }
        _scarfT = Add("Scarf", _upper, _scarf, At(-12f, -18f), 4).Renderer.transform;
        Add("Head", _upper, _head, At(0f, -26f), 5);

        _gun = Node("Gun", _upper, Vector3.zero);
        _barrelLayer = Add("Barrel", _gun, _barrel, At(28f, -31f), 6);
        _bandLayer = Add("Band", _gun, _band, At(28f, -54.5f), 7);
        Add("BandLine", _gun, _bandLine, At(28f, -54.5f), 8);
        _muzzleAnchor = Node("Muzzle", _gun, At(28f, -92f));
        _muzzleLayer = Add("MuzzleCap", _muzzleAnchor, _muzzle, Vector3.zero, 9);
        Add("Grip", _gun, _grip, At(28f, 7f), 10);
        _glowLayer = Add("Glow", _muzzleAnchor, _glow, At(0f, -2f), 11);
        _sparkLayer = Add("Spark", _muzzleAnchor, _spark, At(0f, -6f), 12);
        _flashLayer = Add("Flash", _muzzleAnchor, _flash, At(0f, -14f), 13);
        _flashLineLayer = Add("FlashLine", _muzzleAnchor, _flashLine, At(0f, -14f), 14);
        _bubbleLayer = Add("Bubble", _figure, _bubble, At(2f, -14f), 20);

        _sparkLayer.Renderer.enabled = false;
        _flashLayer.Renderer.enabled = false;
        _flashLineLayer.Renderer.enabled = false;
        _bubbleLayer.Renderer.enabled = false;

        // 탄은 포구 빛 자리에서 나간다. 대포가 기울고 튕기면 함께 따라간다.
        if (_firePoint != null)
        {
            _firePoint.SetParent(_muzzleAnchor, false);
            _firePoint.localPosition = _glowLayer.Renderer.transform.localPosition;
        }
    }

    private static Transform Node(string name, Transform parent, Vector3 localPosition)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = localPosition;
        return t;
    }

    private Layer Add(string name, Transform parent, Sprite sprite, Vector3 localPosition, int order)
    {
        Transform t = Node(name, parent, localPosition);
        SpriteRenderer renderer = t.gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        Layer layer = new Layer { Renderer = renderer };
        _layers.Add(layer);
        return layer;
    }

    private void HandleFired(ColorType color)
    {
        _recoilAge = 0f;
        Color c = color.ToColor();
        _flashLayer.Base = c;
    }

    private void HandleDamaged(int amount) => _hurtAge = 0f;

    private void HandleShieldBroken() => _bubblePopAge = 0f;

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        UpdateRun(dt);
        if (!_fallen) UpdatePose(dt);
        UpdateItems();
        UpdateColors();
        UpdateRecoil(dt);
        UpdateHurt(dt);
        UpdateBubble(dt);
        ApplyColors();
    }

    // 달리기: 다리가 번갈아 접히고 윗몸이 들썩인다. 목도리 꼬리가 바람에 흔들린다.
    private void UpdateRun(float dt)
    {
        _runTime += dt;
        float step = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * _runTime / StepHalf);
        _legL.localScale = new Vector3(1f, 1f - 0.26f * step, 1f);
        _legR.localScale = new Vector3(1f, 0.74f + 0.26f * step, 1f);
        _upper.localPosition = new Vector3(0f, 3f / U * step, 0f);

        float flutter = 0.5f - 0.5f * Mathf.Cos(Mathf.PI * _runTime / ScarfHalf);
        _scarfT.localRotation = Quaternion.Euler(0f, 0f, -10f * flutter);
    }

    // 좌우로 가면 그쪽으로 기울고, 위로 가면 앞으로 숙이고, 아래로 가면 몸을 젖힌다.
    private void UpdatePose(float dt)
    {
        Vector3 position = transform.position;
        Vector2 velocity = (position - _lastPosition) / dt;
        _lastPosition = position;

        float k = 1f - Mathf.Exp(-PoseRate * dt);
        _tilt = Mathf.Lerp(_tilt, Mathf.Clamp(velocity.x / _fullPoseSpeed, -1f, 1f), k);
        _lean = Mathf.Lerp(_lean, Mathf.Clamp(velocity.y / _fullPoseSpeed, -1f, 1f), k);

        Vector3 scale;
        float y;
        if (_lean >= 0f)
        {
            scale = Vector3.Lerp(Vector3.one, new Vector3(1.03f, 0.9f, 1f), _lean);
            y = 4f / U * _lean;
        }
        else
        {
            scale = Vector3.Lerp(Vector3.one, new Vector3(0.98f, 1.06f, 1f), -_lean);
            y = -3f / U * -_lean;
        }

        float hurtAngle = 0f;
        float hurtShift = 0f;
        if (_hurtAge < HurtTime)
        {
            hurtAngle = Sample(HurtAngle, _hurtAge);
            hurtShift = Sample(HurtShift, _hurtAge) / U;
        }

        _figure.localScale = scale;
        _figure.localPosition = new Vector3(hurtShift, y, 0f);
        _figure.localRotation = Quaternion.Euler(0f, 0f, -TiltDegrees * _tilt + hurtAngle);
    }

    // 아이템 효과 중 대포: 분광은 포구 3갈래, 관통은 긴 포신, 필살탄은 포구의 별빛.
    private void UpdateItems()
    {
        bool spread = PlayerEffects.SpreadActive;
        bool pierce = PlayerEffects.PierceActive;
        if (spread != _spread || pierce != _pierce)
        {
            _spread = spread;
            _pierce = pierce;
            _barrelLayer.Renderer.sprite = pierce ? _barrelLong : _barrel;
            _barrelLayer.Renderer.transform.localPosition = pierce ? At(28f, -44f) : At(28f, -31f);
            _muzzleAnchor.localPosition = At(28f, -92f - (pierce ? PierceLength : 0f));
            _muzzleLayer.Renderer.sprite = spread ? _muzzleSpread : _muzzle;
            Vector3 glow = At(0f, spread ? -14f : -2f);
            _glowLayer.Renderer.transform.localPosition = glow;
            if (_firePoint != null && _firePoint.parent == _muzzleAnchor) _firePoint.localPosition = glow;
        }

        bool wild = PlayerEffects.WildCharges > 0;
        _sparkLayer.Renderer.enabled = wild;
        if (wild)
        {
            float pulse = Mathf.PingPong(_runTime / 0.7f, 1f);
            pulse = pulse * pulse * (3f - 2f * pulse);
            _sparkLayer.Renderer.transform.localScale = Vector3.one * Mathf.Lerp(0.3f, 1f, pulse);
            _sparkLayer.Base = new Color(1f, 1f, 1f, Mathf.Lerp(0.2f, 1f, pulse));
        }
    }

    // 누른 색의 통이 켜지고 대포 띠와 포구가 섞인 색으로 빛난다. 손을 떼면 마지막으로 쏜 색이 은은하게 남는다.
    private void UpdateColors()
    {
        ColorType held = _attack != null && _attack.enabled ? FireInput.Held : ColorType.None;
        for (int i = 0; i < 3; i++)
        {
            bool on = held.Has(TankColors[i]);
            _tanks[i].Base = on ? TankColors[i].ToColor() : TankOff;
            _shines[i].Renderer.enabled = on;
        }

        bool dim = held == ColorType.None;
        ColorType shown = dim ? _playerColor.CurrentColor : held;
        if (shown == ColorType.None)
        {
            _bandLayer.Base = BandOff;
            _glowLayer.Renderer.enabled = false;
            return;
        }

        Color color = shown.ToColor();
        _bandLayer.Base = dim ? Color.Lerp(color, BandOff, 0.45f) : color;
        _glowLayer.Renderer.enabled = true;
        _glowLayer.Base = new Color(color.r, color.g, color.b, dim ? 0.5f : 0.95f);
        _glowLayer.Renderer.transform.localScale = dim ? new Vector3(8f / 13f, 4.5f / 7.5f, 1f) : Vector3.one;
    }

    // 발사: 대포만 뒤로 튕기고 포구에 쏜 색의 섬광이 터진다.
    private void UpdateRecoil(float dt)
    {
        _recoilAge += dt;
        float kick = 0f;
        if (_recoilAge < 0.05f) kick = _recoilAge / 0.05f;
        else if (_recoilAge < RecoilTime)
        {
            float t = (_recoilAge - 0.05f) / (RecoilTime - 0.05f);
            kick = (1f - t) * (1f - t);
        }
        _gun.localPosition = new Vector3(0f, -RecoilKick * kick, 0f);

        bool flash = _recoilAge < FlashTime;
        _flashLayer.Renderer.enabled = flash;
        _flashLineLayer.Renderer.enabled = flash;
        if (!flash) return;

        float f = _recoilAge / FlashTime;
        Vector3 scale = Vector3.one * Mathf.Lerp(1.3f, 0.6f, f);
        _flashLayer.Renderer.transform.localScale = scale;
        _flashLineLayer.Renderer.transform.localScale = scale;
        Color fill = _flashLayer.Base;
        fill.a = 1f - f;
        _flashLayer.Base = fill;
        _flashLineLayer.Base = new Color(1f, 1f, 1f, 1f - f);
    }

    // 피격: 하얗게 번쩍이며 비틀거린다(기울기는 UpdatePose에서 더한다).
    private void UpdateHurt(float dt)
    {
        _brightness = 1f;
        if (_hurtAge >= HurtTime) return;

        _brightness = Sample(HurtBright, _hurtAge);
        _hurtAge += dt;
    }

    // 방어막: 몸 둘레의 반투명 방울이 천천히 출렁이고, 깨지면 부풀며 사라진다.
    private void UpdateBubble(float dt)
    {
        bool shield = _health != null && _health.HasShield;
        Transform t = _bubbleLayer.Renderer.transform;

        if (shield)
        {
            if (!_bubbleShown) _bubbleAge = 0f;
            _bubbleShown = true;
            _bubblePopAge = BubblePopTime;
            _bubbleAge += dt;
            float s = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * _bubbleAge / 1.8f);
            t.localScale = new Vector3(1f + 0.04f * s, 1f - 0.03f * s, 1f);
            _bubbleLayer.Base = Color.white;
            _bubbleLayer.Renderer.enabled = true;
            return;
        }

        _bubbleShown = false;
        if (_bubblePopAge < BubblePopTime)
        {
            _bubblePopAge += dt;
            float p = Mathf.Clamp01(_bubblePopAge / BubblePopTime);
            t.localScale = Vector3.one * Mathf.Lerp(1f, 1.3f, p);
            _bubbleLayer.Base = new Color(1f, 1f, 1f, 1f - p);
            _bubbleLayer.Renderer.enabled = p < 1f;
            return;
        }
        _bubbleLayer.Renderer.enabled = false;
    }

    private void ApplyColors()
    {
        foreach (Layer layer in _layers)
        {
            Color c = layer.Base;
            if (layer != _shadowLayer && layer != _bubbleLayer)
            {
                c.r *= _brightness;
                c.g *= _brightness;
                c.b *= _brightness;
            }
            layer.Renderer.color = c;
        }
    }

    // 인트로: 지금 자리(시작 자리)보다 아래, 조작 띠 뒤에서 달려 들어와 선다. 그동안은 움직일 수 없다. 게임 시간으로 돈다.
    public void RunIn(float duration)
    {
        StopMotion();
        _home = transform.position;
        _runningIn = true;
        _motion = StartCoroutine(RunInRoutine(duration));
    }

    private IEnumerator RunInRoutine(float duration)
    {
        SetMovement(false);
        Vector3 from = _home + Vector3.down * RunInDistance;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float p = 1f - t / duration;
            transform.position = Vector3.Lerp(from, _home, 1f - p * p * p);
            yield return null;
        }
        EndRunIn();
    }

    private void EndRunIn()
    {
        if (!_runningIn) return;
        _runningIn = false;
        transform.position = _home;
        SetMovement(true);
        _motion = null;
    }

    // 달려 들어오는 중이면 바로 시작 자리에 세운다(인트로를 끊을 때).
    public void FinishRunIn()
    {
        if (_motion != null && _runningIn) StopCoroutine(_motion);
        EndRunIn();
    }

    // 클리어: 화면 위로 달려 나간다. 게임 시간으로 돈다.
    public void RunOut(float duration)
    {
        StopMotion();
        _motion = StartCoroutine(RunOutRoutine(duration));
    }

    private IEnumerator RunOutRoutine(float duration)
    {
        SetMovement(false);
        Vector3 from = transform.position;
        Vector3 to = new Vector3(from.x, RunOutTop, from.z);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float p = t / duration;
            transform.position = Vector3.Lerp(from, to, p * p);
            yield return null;
        }
        transform.position = to;
        _motion = null;
    }

    // 게임오버: 비틀거리다 옆으로 쓰러진다. 게임오버는 시간을 멈추므로 실제 시간(unscaled)으로 돈다.
    public void Fall()
    {
        StopMotion();
        _fallen = true;
        _motion = StartCoroutine(FallRoutine());
    }

    private IEnumerator FallRoutine()
    {
        SetMovement(false);
        const float wobble = 0.15f;
        const float drop = 0.45f;
        Vector3 lying = new Vector3(18f / U, -34f / U, 0f);
        for (float t = 0f; t < wobble + drop; t += Time.unscaledDeltaTime)
        {
            float angle;
            Vector3 offset;
            if (t < wobble)
            {
                angle = Mathf.Lerp(0f, 8f, t / wobble);
                offset = Vector3.zero;
            }
            else
            {
                float p = (t - wobble) / drop;
                p *= p;
                angle = Mathf.Lerp(8f, -84f, p);
                offset = Vector3.Lerp(Vector3.zero, lying, p);
            }
            _figure.localRotation = Quaternion.Euler(0f, 0f, angle);
            _figure.localPosition = offset;
            _figure.localScale = Vector3.one;
            yield return null;
        }
        _figure.localRotation = Quaternion.Euler(0f, 0f, -84f);
        _figure.localPosition = lying;
        _motion = null;
    }

    private void StopMotion()
    {
        FinishRunIn();
        if (_motion != null) StopCoroutine(_motion);
        _motion = null;
    }

    private void SetMovement(bool enabled)
    {
        if (_movement != null) _movement.enabled = enabled;
    }

    // HurtKeys 시간표에서 선형 보간한다.
    private static float Sample(float[] values, float time)
    {
        for (int i = 1; i < HurtKeys.Length; i++)
        {
            if (time > HurtKeys[i]) continue;
            float t = Mathf.InverseLerp(HurtKeys[i - 1], HurtKeys[i], time);
            return Mathf.Lerp(values[i - 1], values[i], t);
        }
        return values[values.Length - 1];
    }
}
