using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// 프롤로그(GameDesign 8.9)·엔딩(8.13)의 슬라임 한 마리. 게임 적(Enemy)을 쓰지 않고 EnemyArtSet의 그림만 겹쳐 그린다(따로 주지 않으면 일반 슬라임).
// 몸통(색 곱)·무늬·그림자 세 겹이고, 가끔 눈을 깜빡이며 몸이 말랑하게 출렁인다. 맞으면 흰색으로 투명해지며 부풀어 사라진다.
public class StorySlime : MonoBehaviour
{
    private const float BlinkTime = 0.1f;
    private const float WobblePeriod = 1.6f;
    private const float WobbleAmount = 0.035f;
    private const float PopTime = 0.25f;
    private const float PopScale = 1.3f;

    private EnemyArtSet.Entry _entry;
    private SpriteRenderer _body;
    private SpriteRenderer _pattern;
    private SpriteRenderer _shadow;
    private readonly List<SpriteRenderer> _parts = new List<SpriteRenderer>();
    private float _shadowY;
    private float _scale = 1f;
    private bool _eyesShut;
    private Color _color;
    private float _bodyAlpha = 1f;
    private float _age;
    private float _blinkTimer;
    private float _nextBlink;
    private float _popAge = -1f;

    public ColorType ColorType { get; private set; }

    public static StorySlime Create(Transform parent, ColorType color, Vector3 position, EnemyArtSet.Entry entry = null)
    {
        EnemyArtSet set = GameAssets.EnemyArt;
        if (entry == null && set != null) entry = set.Find(EnemyKind.Normal);

        GameObject obj = new GameObject("Slime_" + color);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        StorySlime slime = obj.AddComponent<StorySlime>();
        slime.Build(set, entry, color);
        return slime;
    }

    private void Build(EnemyArtSet set, EnemyArtSet.Entry entry, ColorType color)
    {
        _entry = entry;
        ColorType = color;
        _color = color.ToColor();
        _age = Random.Range(0f, WobblePeriod);
        _nextBlink = Random.Range(1f, 3f);

        gameObject.AddComponent<SortingGroup>();
        _body = gameObject.AddComponent<SpriteRenderer>();
        if (entry == null) return;

        _body.sprite = entry.Body;
        if (entry.Pattern != null) _pattern = Layer("Pattern", entry.Pattern, 2);
        if (set.Shadow != null)
        {
            _shadow = Layer("Shadow", set.Shadow, -3);
            float offset = entry.ShadowOffset > 0f ? entry.ShadowOffset : set.ShadowOffset;
            _shadowY = -offset;
            _shadow.transform.localPosition = new Vector3(0f, _shadowY, 0f);
            if (entry.ShadowScale > 0f) _shadow.transform.localScale = Vector3.one * entry.ShadowScale;
        }
        // 종류별 장식(보스의 왕관·날개 등)
        foreach (EnemyArtSet.Part part in entry.Parts)
        {
            if (!part.AutoAttach || part.Sprite == null) continue;
            SpriteRenderer renderer = Layer(part.Name, part.Sprite, part.Order);
            renderer.transform.localPosition = part.Offset;
            _parts.Add(renderer);
        }
        ApplyColor();
    }

    private SpriteRenderer Layer(string name, Sprite sprite, int order)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        return renderer;
    }

    // 몸 색의 진하기. 색을 빨아들이며 0.5에서 1로 진해진다(무늬는 그대로 또렷하다).
    public void SetBodyAlpha(float alpha)
    {
        _bodyAlpha = alpha;
        ApplyColor();
    }

    // 전체 크기(출렁임은 그 위에 곱한다).
    public void SetScale(float scale)
    {
        _scale = scale;
        ApplyScale();
    }

    // 장식(왕관·날개)의 불투명도.
    public void SetPartsAlpha(float alpha)
    {
        foreach (SpriteRenderer part in _parts)
        {
            part.color = new Color(1f, 1f, 1f, alpha);
            part.enabled = alpha > 0f;
        }
    }

    // 눈을 질끈 감거나 다시 뜬다.
    public void SetEyesShut(bool shut)
    {
        if (_eyesShut == shut) return;
        _eyesShut = shut;
        _blinkTimer = 0f;
        if (_pattern == null || _entry == null) return;
        _pattern.sprite = shut && _entry.Hit != null ? _entry.Hit : _entry.Pattern;
    }

    // ground 자리에서 hop만큼 뛰어오른다. 그림자는 땅에 남는다.
    public void Place(Vector3 ground, float hop)
    {
        transform.localPosition = ground + Vector3.up * hop;
        if (_shadow != null) _shadow.transform.localPosition = new Vector3(0f, _shadowY - hop / Mathf.Max(0.01f, _scale), 0f);
    }

    // 같은 색에 맞음: 눈을 질끈 감고 흰색으로 투명해지며 부풀어 사라진다.
    public void Pop()
    {
        if (_popAge >= 0f) return;
        _popAge = 0f;
        if (_entry != null && _entry.Hit != null && _pattern != null) _pattern.sprite = _entry.Hit;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (_popAge >= 0f)
        {
            UpdatePop(dt);
            return;
        }

        _age += dt;
        ApplyScale();
        UpdateBlink(dt);
    }

    private void ApplyScale()
    {
        float wobble = Mathf.Sin(2f * Mathf.PI * _age / WobblePeriod) * WobbleAmount;
        transform.localScale = new Vector3(1f + wobble, 1f - wobble, 1f) * _scale;
    }

    private void UpdateBlink(float dt)
    {
        if (_pattern == null || _entry == null || _entry.Blink == null || _eyesShut) return;

        if (_blinkTimer > 0f)
        {
            _blinkTimer -= dt;
            _pattern.sprite = _blinkTimer > 0f ? _entry.Blink : _entry.Pattern;
            return;
        }

        _nextBlink -= dt;
        if (_nextBlink > 0f) return;
        _blinkTimer = BlinkTime;
        _nextBlink = Random.Range(2f, 4.5f);
    }

    private void UpdatePop(float dt)
    {
        _popAge += dt;
        float p = Mathf.Clamp01(_popAge / PopTime);
        transform.localScale = Vector3.one * Mathf.Lerp(1f, PopScale, 1f - (1f - p) * (1f - p));

        Color body = Color.Lerp(_color, Color.white, p);
        body.a = Mathf.Lerp(_bodyAlpha, 0f, p);
        _body.color = body;
        if (_pattern != null) _pattern.color = new Color(1f, 1f, 1f, 1f - p);
        if (_shadow != null) _shadow.color = new Color(1f, 1f, 1f, 1f - p);
        if (p >= 1f) gameObject.SetActive(false);
    }

    private void ApplyColor()
    {
        if (_body == null) return;
        Color c = _color;
        c.a = _bodyAlpha;
        _body.color = c;
    }
}
