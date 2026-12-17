using System.Collections.Generic;
using UnityEngine;

// 안개 슬라임(GameDesign 6.1, 엘리트): 3초마다(적 시계) 0.8초 흐려진다. 흐린 동안은 화면에 없는 것과 같아
// 탄이 지나가고 플레이어와도 부딪히지 않는다(충돌체를 끈다). 흐려지기 0.4초 전 떤다.
public class FogEnemy : NormalEnemy
{
    [SerializeField] private float _cycle = 3f;
    [SerializeField] private float _fogTime = 0.8f;
    [SerializeField] private float _warnTime = 0.4f;
    private const float FogAlpha = 0.28f;

    private readonly List<Collider2D> _colliders = new List<Collider2D>();
    private float _timer;
    private float _alpha = 1f;
    private float _baseX;
    private bool _shaking;

    public bool Foggy { get; private set; }

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _timer = _cycle;
        GetComponentsInChildren(true, _colliders);
    }

    protected override void Move()
    {
        if (_shaking) { Vector3 p = transform.position; p.x = _baseX; transform.position = p; }
        base.Move();

        _timer -= Dt;
        if (!Foggy && _timer <= 0f) SetFoggy(true);
        else if (Foggy && _timer <= -_fogTime) { SetFoggy(false); _timer += _cycle + _fogTime; }

        _shaking = !Foggy && _timer < _warnTime;
        if (_shaking)
        {
            _baseX = transform.position.x;
            Vector3 p = transform.position;
            p.x = _baseX + Mathf.Sin(Time.time * 70f) * 0.04f;
            transform.position = p;
        }

        float target = Foggy ? FogAlpha : 1f;
        _alpha = Mathf.MoveTowards(_alpha, target, Time.deltaTime * 6f);
        ApplyAlpha();
    }

    private void SetFoggy(bool foggy)
    {
        Foggy = foggy;
        foreach (Collider2D c in _colliders)
            if (c != null) c.enabled = !foggy;
        if (foggy) Juice.Sfx(SfxId.ShapePop, 0.7f, 0.5f);
    }

    // 몸통은 지금 색, 나머지 부품은 흰색에 투명도만 곱한다.
    private void ApplyAlpha()
    {
        // 다 보이는 동안은 한 번만 되돌려 놓는다.
        if (_alpha >= 1f && _appliedAlpha >= 1f) return;
        _appliedAlpha = _alpha;
        foreach (SpriteRenderer r in GetComponentsInChildren<SpriteRenderer>())
        {
            if (r.name == "Shadow") continue;
            Color c = r.gameObject == gameObject ? CurrentColor.ToColor() : Color.white;
            c.a = _alpha;
            r.color = c;
        }
    }

    private float _appliedAlpha = 1f;
}
