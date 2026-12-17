using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 적의 그림 겹(GameDesign 7.2, 말랑 젤리)을 실행 시 붙인다. 그림은 EnemyArtSet에서 종류(Enemy.Kind)로 찾는다.
// - 몸통: 루트 SpriteRenderer의 스프라이트를 바꾼다. 색 변경·페널티 플래시(색)와 팝인·펀치·찌그러짐(루트 크기)이 그대로 몸통에 걸린다.
// - 무늬: 색이 바뀌지 않는 윤곽선·눈·반사광. 몸통 바로 위에 그린다. 맞으면 잠깐 감은 눈(> <)으로, 가끔 깜빡인다.
// - 그림자: 공중에 뜬 적 아래 땅에 떨어지는 작은 타원. 몸이 기울어도 땅에 그대로 둔다.
// - 부품: 종류별 장식(포신, 고리 등). 늘 붙는 것은 여기서 붙이고, 상태에 따라 움직이는 것은 적 클래스가 다룬다.
// SortingGroup으로 적 하나의 겹을 묶어, 적끼리 겹쳐도 뒤 적의 무늬가 앞 적 위로 비치지 않게 한다.
// 판정도 그림에 맞춘 원·캡슐로 바꾼다. 그림이 없는 종류는 지금 그림(사각형)과 판정을 그대로 둔다.
public class EnemyLook : MonoBehaviour
{
    private const float HitFaceTime = 0.15f;
    private const float BlinkTime = 0.1f;
    private const int PatternOrder = 2;
    private const int ShadowOrder = -3;

    private EnemyArtSet.Entry _entry;
    private SpriteRenderer _body;
    private SpriteRenderer _pattern;
    private SpriteRenderer _shadow;
    private Vector3 _shadowOffset;
    private readonly Dictionary<string, SpriteRenderer> _parts = new Dictionary<string, SpriteRenderer>();
    private Collider2D _collider;
    private Vector2 _hitCenter;
    private bool _flipped;
    private float _hitTimer;
    private float _blinkTimer;
    private float _nextBlink;

    public EnemyArtSet.Entry Entry => _entry;

    public static EnemyLook Attach(Enemy enemy, SpriteRenderer body)
    {
        EnemyArtSet set = EnemyArtSet.Instance;
        if (set == null || body == null) return null;

        EnemyArtSet.Entry entry = set.Find(enemy.Kind);
        if (entry == null) return null;

        EnemyLook look = enemy.gameObject.AddComponent<EnemyLook>();
        look.Build(entry, set, body);
        return look;
    }

    private void Build(EnemyArtSet.Entry entry, EnemyArtSet set, SpriteRenderer body)
    {
        _entry = entry;
        _body = body;
        body.sprite = entry.Body;

        SortingGroup group = gameObject.GetComponent<SortingGroup>();
        if (group == null) group = gameObject.AddComponent<SortingGroup>();
        group.sortingLayerID = body.sortingLayerID;
        group.sortingOrder = body.sortingOrder;

        if (entry.Pattern != null) _pattern = NewLayer("Pattern", entry.Pattern, transform, PatternOrder);

        if (set.Shadow != null)
        {
            _shadow = NewLayer("Shadow", set.Shadow, transform, ShadowOrder);
            float offset = entry.ShadowOffset > 0f ? entry.ShadowOffset : set.ShadowOffset;
            _shadowOffset = new Vector3(0f, -offset, 0f);
            _shadow.transform.localPosition = _shadowOffset;
            if (entry.ShadowScale > 0f) _shadow.transform.localScale = Vector3.one * entry.ShadowScale;
        }

        AttachParts(entry);
        ApplyHitbox(entry);
        _nextBlink = Random.Range(1.5f, 4.5f);
    }

    private void AttachParts(EnemyArtSet.Entry entry)
    {
        foreach (EnemyArtSet.Part part in entry.Parts)
        {
            if (part.AutoAttach && part.Sprite != null) _parts[part.Name] = NewPart(part.Name);
        }
    }

    // 나온 뒤 그림 줄을 바꾼다(보스는 Configure에서 보스 종류의 그림으로 바꾼다). 늘 붙는 부품과 판정도 새 줄을 따른다.
    public void Restyle(EnemyArtSet.Entry entry)
    {
        if (entry == null || entry == _entry) return;

        foreach (SpriteRenderer part in _parts.Values)
        {
            if (part != null) Destroy(part.gameObject);
        }
        _parts.Clear();

        _entry = entry;
        _body.sprite = entry.Body;
        if (_pattern != null) _pattern.sprite = entry.Pattern;
        if (_shadow != null)
        {
            EnemyArtSet set = EnemyArtSet.Instance;
            float offset = entry.ShadowOffset > 0f ? entry.ShadowOffset : set.ShadowOffset;
            _shadowOffset = new Vector3(0f, -offset, 0f);
            _shadow.transform.localPosition = _shadowOffset;
            _shadow.transform.localScale = Vector3.one * (entry.ShadowScale > 0f ? entry.ShadowScale : 1f);
        }
        AttachParts(entry);
        ApplyHitbox(entry);
    }

    // 그림에 맞춘 판정. 프리팹의 사각형 판정을 같은 트리거 설정의 원·캡슐로 바꾼다.
    private void ApplyHitbox(EnemyArtSet.Entry entry)
    {
        if (entry.HitRadius.x <= 0f || entry.HitRadius.y <= 0f) return;

        Collider2D old = GetComponent<Collider2D>();
        bool trigger = old == null || old.isTrigger;
        if (old != null)
        {
            // 총알 트리거 콜백 안에서 조각을 만들 때(분열형)는 즉시 삭제가 금지라 Destroy로 미룬다.
            // 삭제 전 한 프레임 동안 새 판정과 겹쳐 맞지 않게 먼저 끈다.
            old.enabled = false;
            Destroy(old);
        }

        _hitCenter = entry.HitCenter;
        Vector2 radius = entry.HitRadius;
        if (Mathf.Approximately(radius.x, radius.y))
        {
            CircleCollider2D circle = gameObject.AddComponent<CircleCollider2D>();
            circle.radius = radius.x;
            _collider = circle;
        }
        else
        {
            CapsuleCollider2D capsule = gameObject.AddComponent<CapsuleCollider2D>();
            capsule.size = radius * 2f;
            capsule.direction = radius.y >= radius.x ? CapsuleDirection2D.Vertical : CapsuleDirection2D.Horizontal;
            _collider = capsule;
        }
        _collider.isTrigger = trigger;
        _collider.offset = _hitCenter;
    }

    private SpriteRenderer NewLayer(string name, Sprite sprite, Transform parent, int order)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = _body.sortingLayerID;
        renderer.sortingOrder = order;
        renderer.sharedMaterial = _body.sharedMaterial;
        renderer.flipX = _flipped;
        return renderer;
    }

    // 늘 붙는 부품(포신, 고리 등). 없으면 null.
    public SpriteRenderer Part(string name)
    {
        return _parts.TryGetValue(name, out SpriteRenderer renderer) ? renderer : null;
    }

    // 부품 하나를 새로 만든다(적 아래, 세트의 자리와 정렬 순서). 같은 부품을 여러 개 둘 때도 쓴다.
    public SpriteRenderer NewPart(string name)
    {
        EnemyArtSet.Part part = _entry.FindPart(name);
        if (part == null) return null;

        SpriteRenderer renderer = NewLayer(name, part.Sprite, transform, part.Order);
        renderer.transform.localPosition = part.Offset;
        return renderer;
    }

    // 맞으면 잠깐 눈을 질끈 감는다.
    public void Hit()
    {
        _hitTimer = HitFaceTime;
    }

    // 쌍둥이: 평평한 쪽이 짝을 보도록 그림과 판정을 좌우로 뒤집는다.
    public void SetFlip(bool flipped)
    {
        if (_flipped == flipped) return;
        _flipped = flipped;

        foreach (SpriteRenderer renderer in GetComponentsInChildren<SpriteRenderer>(true))
        {
            renderer.flipX = flipped;
        }
        if (_collider != null) _collider.offset = new Vector2(flipped ? -_hitCenter.x : _hitCenter.x, _hitCenter.y);
    }

    // 종류별 꾸밈 출렁임(실제 시간). 엘리트는 무겁게 출렁인다(가로로 퍼지면 세로로 줄어든다).
    public Vector2 IdleScale
    {
        get
        {
            if (_entry.Kind != EnemyKind.Elite) return Vector2.one;
            float s = Mathf.Sin(Time.time * Mathf.PI * 2f / 1.9f);
            return new Vector2(1f + 0.045f * s, 1f - 0.045f * s);
        }
    }

    // 분열형이 처치될 때 이음매대로 쪼개져 날아가는 두 조각.
    public void SpawnHalves()
    {
        Color color = _body.color;
        SpawnHalf("L", color, -1f);
        SpawnHalf("R", color, 1f);
    }

    private void SpawnHalf(string side, Color color, float direction)
    {
        EnemyArtSet.Part body = _entry.FindPart("Half" + side + "Body");
        EnemyArtSet.Part pattern = _entry.FindPart("Half" + side + "Pattern");
        if (body == null) return;

        EnemyDebris debris = EnemyDebris.Create("SplitHalf", transform.position, transform.lossyScale, _body);
        debris.AddLayer(body.Sprite, 0, color);
        if (pattern != null) debris.AddLayer(pattern.Sprite, PatternOrder, Color.white);
        debris.Launch(new Vector2(direction * 1.6f, 0.4f), -direction * 70f, 0.4f, 1f);
    }

    private void Update()
    {
        UpdateFace(Time.deltaTime);
    }

    private void LateUpdate()
    {
        // 몸이 기울어도(지그재그) 그림자는 땅에 그대로 둔다.
        if (_shadow != null && transform.rotation != Quaternion.identity)
        {
            _shadow.transform.rotation = Quaternion.identity;
            _shadow.transform.position = transform.position + Vector3.Scale(_shadowOffset, transform.lossyScale);
        }
    }

    private void UpdateFace(float dt)
    {
        if (_pattern == null) return;

        Sprite pattern = _entry.Pattern;
        Sprite hit = _entry.Hit;
        Sprite blink = _entry.Blink;

        Sprite sprite = pattern;
        if (_hitTimer > 0f)
        {
            _hitTimer -= dt;
            if (hit != null) sprite = hit;
        }
        else if (blink != null)
        {
            if (_blinkTimer > 0f)
            {
                _blinkTimer -= dt;
                sprite = blink;
            }
            else
            {
                _nextBlink -= dt;
                if (_nextBlink <= 0f)
                {
                    _blinkTimer = BlinkTime;
                    _nextBlink = Random.Range(2.5f, 5f);
                }
            }
        }

        if (_pattern.sprite != sprite) _pattern.sprite = sprite;
    }
}
