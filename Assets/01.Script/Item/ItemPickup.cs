using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 바닥에 떨어진 아이템(GameDesign 6.2). 루트가 땅의 자리이고, 그림자는 루트에, 몸통은 높이만큼 위로 띄워 그린다.
// 처치 자리에서 톡 튀어나와 말랑 착지하고, 보급품은 그림자가 먼저 커진 뒤 하늘에서 떨어진다.
// 놓이면 길과 같은 속도로 흐르고(배경이 멈추면 함께 멈춘다), 플레이어 가까이 오면 살짝 끌려간다.
public class ItemPickup : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _body;
    [SerializeField] private SpriteRenderer _shadow;

    public static event System.Action<ItemType> Collected;
    // 떨어지거나 보급품으로 내려오기 시작할 때(아이템 도감의 만남, GameDesign 8.11.1)
    public static event System.Action<ItemType> Appeared;

    private static readonly List<ItemPickup> _all = new List<ItemPickup>();
    private static StageBackground _background;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _all.Clear();
        _background = null;
    }

    private const float DespawnMargin = 0.6f;
    private const float PopTime = 0.38f;            // 처치 자리에서 튀어 떨어지기까지
    private const float PopHeight = 0.55f;
    private const float SupplyTime = 0.55f;         // 보급품이 하늘에서 떨어지기까지
    private const float SupplyHeight = 4f;
    private const float LandTime = 0.32f;
    public const float DefaultAttractRadius = 1.1f; // 플레이어 판정 끝에서 약 0.6유닛. 끌림 범위 업그레이드로 넓어진다(GameDesign 8.10)
    private const float AttractSpeed = 1.6f;
    private const float VanishTime = 0.35f;

    private float _height;
    private float _air = -1f;        // 공중 시간(0부터). 음수면 놓여 있다
    private float _airTime;
    private float _airHeight;
    private bool _fromSky;
    private float _landed = -1f;
    private float _idlePhase;
    private bool _vanishing;
    private Transform _player;
    private SpriteRenderer _edge;
    private SpriteRenderer[] _sparkles = new SpriteRenderer[0];

    public ItemType Type { get; private set; }

    // 플레이어 중심에서 이 거리 안에 오면 끌려간다. ItemDropper가 만들 때 정한다.
    public float AttractRadius { get; set; } = DefaultAttractRadius;

    // 클리어하면 화면의 아이템은 흐려지며 사라진다. 자동으로 먹지 않는다(업적 '맨손'은 아이템 0개 조건).
    public static void VanishAll()
    {
        for (int i = _all.Count - 1; i >= 0; i--)
        {
            if (_all[i] != null) _all[i].Vanish();
        }
    }

    private void OnEnable() => _all.Add(this);

    private void OnDisable() => _all.Remove(this);

    // fromSky: 보급품. 위에서 떨어지는 대신 지금 자리 위 하늘에서 떨어진다.
    public void Init(ItemType type, bool fromSky = false)
    {
        Type = type;
        ItemArtSet art = ItemArtSet.Load();
        if (_body != null && art != null)
        {
            Sprite sprite = art.Get(type);
            if (sprite != null) _body.sprite = sprite;
            Dress(art, type);
        }
        if (_shadow != null && art != null && art.Shadow != null) _shadow.sprite = art.Shadow;

        _fromSky = fromSky;
        _air = 0f;
        _airTime = fromSky ? SupplyTime : PopTime;
        _airHeight = fromSky ? SupplyHeight : PopHeight;
        _idlePhase = Random.value * 10f;
        Apply();
        Appeared?.Invoke(type);
    }

    // 등급 윤곽(몸통 뒤)과 반짝임(몸통 앞)을 몸통의 자식으로 붙여 찌그러짐·높이를 함께 따른다.
    // 정렬은 몸통 기준으로 윤곽 −1, 그림자 −2라 적(0)보다 아래에 그대로 남는다.
    private void Dress(ItemArtSet art, ItemType type)
    {
        ItemGradeDefinition grade = type.Grade();
        Sprite edge = art.GetEdge(type);
        if (edge != null && grade != null)
        {
            if (_edge == null) _edge = NewLayer("Edge", _body.sortingOrder - 1);
            _edge.sprite = edge;
            _edge.color = grade.Color;
        }
        if (_shadow != null) _shadow.sortingOrder = _body.sortingOrder - 2;

        int count = grade != null && art.Sparkle != null ? Mathf.Min(grade.Sparkles, ItemSparkles.Max) : 0;
        _sparkles = new SpriteRenderer[count];
        for (int i = 0; i < count; i++)
        {
            SpriteRenderer sparkle = NewLayer($"Sparkle{i}", _body.sortingOrder);
            sparkle.sprite = art.Sparkle;
            sparkle.color = ItemSparkles.Tint(grade.Color);
            sparkle.transform.localPosition = ItemSparkles.Spot(i) * SpriteSide;
            _sparkles[i] = sparkle;
        }
    }

    private SpriteRenderer NewLayer(string name, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(_body.transform, false);
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sortingLayerID = _body.sortingLayerID;
        renderer.sortingOrder = order;
        return renderer;
    }

    private const float SpriteSide = 1f;   // 아이템 그림 한 변(viewBox 94 = 1유닛)

    private void Update()
    {
        if (_vanishing) return;
        float dt = Time.deltaTime;

        if (_air >= 0f)
        {
            _air += dt;
            if (_air >= _airTime)
            {
                _air = -1f;
                _landed = 0f;
                Juice.Sfx(SfxId.ItemLand, Random.Range(0.95f, 1.08f), 0.8f);
            }
        }
        else
        {
            Flow(dt);
        }
        if (_landed >= 0f) _landed += dt;
        Apply();

        if (transform.position.y < PlayfieldCamera.VisibleBottom - DespawnMargin) Destroy(gameObject);
    }

    // 놓인 아이템: 길과 함께 흐르고, 가까운 플레이어 쪽으로 살짝 끌려간다.
    private void Flow(float dt)
    {
        if (_background == null) _background = FindAnyObjectByType<StageBackground>();
        float flow = StageBackground.RoadSpeed * (_background != null ? _background.Speed : 1f);
        Vector3 position = transform.position + Vector3.down * (flow * dt);

        if (_player == null)
        {
            Player player = FindAnyObjectByType<Player>();
            if (player != null) _player = player.transform;
        }
        if (_player != null && _player.gameObject.activeInHierarchy)
        {
            Vector3 toPlayer = _player.position - position;
            float distance = toPlayer.magnitude;
            if (distance > 0.01f && PlayerEffects.CompassActive)
            {
                // 나침반: 스테이지 어디에 있든 일정한 속도로 끌려온다(GameDesign 6.2).
                position += toPlayer / distance * Mathf.Min(distance, ItemConfig.Instance.CompassPull * dt);
            }
            else
            {
                float radius = AttractRadius * PlayerEffects.AttractMultiplier;
                if (distance < radius && distance > 0.01f)
                {
                    float pull = AttractSpeed * (1f - distance / radius);
                    position += toPlayer / distance * Mathf.Min(distance, pull * dt);
                }
            }
        }
        transform.position = position;
    }

    // 높이·찌그러짐·그림자를 그린다.
    private void Apply()
    {
        float squashX = 1f, squashY = 1f;
        float shadow = 1f;
        _height = 0f;

        if (_air >= 0f)
        {
            float t = Mathf.Clamp01(_air / _airTime);
            if (_fromSky)
            {
                _height = _airHeight * (1f - t * t);
                shadow = Mathf.Lerp(0.2f, 1f, t);
                squashY = 1.12f;
                squashX = 0.9f;
            }
            else
            {
                // 위로 톡 튀었다가 떨어지는 포물선. 처음엔 작게 나와 커진다.
                _height = _airHeight * 4f * t * (1f - t);
                float grow = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(t * 3f));
                squashX = squashY = grow;
                shadow = Mathf.Lerp(0.8f, 0.55f, _height / _airHeight) * grow;
            }
        }
        else if (_landed >= 0f && _landed < LandTime)
        {
            // 착지: 납작하게 눌렸다가 한 번 통 튀며 돌아온다.
            float t = _landed / LandTime;
            float wobble = Mathf.Sin(t * Mathf.PI * 2.5f) * (1f - t);
            squashX = 1f + 0.28f * wobble;
            squashY = 1f - 0.24f * wobble;
            _height = Mathf.Max(0f, Mathf.Sin(Mathf.Clamp01((t - 0.35f) / 0.4f) * Mathf.PI)) * 0.12f;
        }
        else
        {
            // 놓여 있음: 말랑하게 출렁인다.
            float s = Mathf.Sin((Time.time + _idlePhase) * 3.2f);
            squashX = 1f + 0.04f * s;
            squashY = 1f - 0.04f * s;
        }

        if (_body != null)
        {
            Transform body = _body.transform;
            // 몸통 피벗은 가운데라 바닥에 닿도록 반 높이만큼 올린다.
            body.localPosition = new Vector3(0f, BodyLift * squashY + _height, 0f);
            body.localScale = new Vector3(squashX, squashY, 1f);
        }
        if (_shadow != null) _shadow.transform.localScale = new Vector3(shadow, shadow, 1f);

        for (int i = 0; i < _sparkles.Length; i++)
        {
            float size = ItemSparkles.Size(i) * ItemSparkles.Twinkle(Time.time + _idlePhase, i) / SparkleSpriteSide;
            _sparkles[i].transform.localScale = new Vector3(size, size, 1f);
        }
    }

    private const float SparkleSpriteSide = 24f / 94f;   // 반짝임 그림 한 변(viewBox 24)
    private const float BodyLift = 0.38f;
    private bool _collected;

    private void OnTriggerEnter2D(Collider2D other) => TryCollect(other);

    // 높이 떠 있을 때 닿아 거절된 아이템도 플레이어가 그대로 있으면 내려앉는 순간 줍는다.
    private void OnTriggerStay2D(Collider2D other) => TryCollect(other);

    private void TryCollect(Collider2D other)
    {
        if (_collected || _vanishing || _air >= 0f && _height > 0.4f || !other.CompareTag("Player")) return;
        // 플레이어의 여러 판정이나 한 프레임 안 여러 물리 단계에서 두 번 줍지 않게 한다(Destroy는 프레임 끝에 된다).
        _collected = true;

        PlayerEffects effects = other.GetComponentInParent<PlayerEffects>();
        if (effects != null) effects.Apply(Type);
        Collected?.Invoke(Type);

        ItemFlyer.Launch(Type, _body != null ? _body.transform.position : transform.position);
        Destroy(gameObject);
    }

    private void Vanish()
    {
        if (_vanishing) return;
        _vanishing = true;
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>()) col.enabled = false;
        StartCoroutine(VanishRoutine());
    }

    private IEnumerator VanishRoutine()
    {
        SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>();
        Color[] colors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) colors[i] = renderers[i].color;
        Vector3 scale = transform.localScale;
        for (float t = 0f; t < VanishTime; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / VanishTime;
            for (int i = 0; i < renderers.Length; i++)
            {
                Color c = colors[i];
                renderers[i].color = new Color(c.r, c.g, c.b, c.a * k);
            }
            transform.localScale = scale * Mathf.Lerp(0.7f, 1f, k);
            yield return null;
        }
        Destroy(gameObject);
    }
}
