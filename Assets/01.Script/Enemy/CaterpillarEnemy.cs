using System.Collections.Generic;
using UnityEngine;

// 애벌레 슬라임(GameDesign 6.1, 엘리트): 3~5마디가 이어져 S자로 내려온다. 마디마다 색이 다르고 머리 마디만 맞는다
// (다른 마디에 맞은 탄은 헛탄 튕김). 머리가 터지면 바로 뒤 마디가 머리가 된다.
// 마디는 각각 적 하나다. 모든 마디가 같은 곡선 x = f(y) 위를 같은 속도로 내려와 줄을 이룬다.
// 점수·콤보는 마디마다, 처치 통계·도감은 마지막 마디가 터질 때 한 마리로 센다(CountsAsKill).
public class CaterpillarEnemy : Enemy, IInnerColors
{
    [SerializeField] private float _spacing = 0.62f;
    [SerializeField] private float _amplitude = 0.7f;
    [SerializeField] private float _frequency = 1.1f;   // 라디안/유닛(y)
    private const float MaxX = 1.9f;

    // 한 애벌레의 마디들(머리부터).
    private sealed class Chain
    {
        public readonly List<CaterpillarEnemy> Segments = new List<CaterpillarEnemy>();
        public CaterpillarEnemy Head
        {
            get
            {
                foreach (CaterpillarEnemy s in Segments)
                    if (s != null && s.IsInPlay) return s;
                return null;
            }
        }
        public int Alive
        {
            get
            {
                int n = 0;
                foreach (CaterpillarEnemy s in Segments)
                    if (s != null && s.IsInPlay) n++;
                return n;
            }
        }
    }

    private Chain _chain;
    private ColorType[] _tail;
    private bool _built;
    private float _originX, _phase;

    public bool IsHead => _chain == null || _chain.Head == this;

    public override bool CountsAsKill => _chain == null || _chain.Alive == 0;

    public void SetInner(ColorType[] colors) => _tail = colors;

    // 대왕 애벌레가 떨어뜨린 마디처럼 코드에서 마디 수를 정할 때.
    public void SetTail(params ColorType[] colors) => _tail = colors;

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _originX = Mathf.Clamp(transform.position.x, -MaxX + _amplitude, MaxX - _amplitude);
        _phase = Random.Range(0f, Mathf.PI * 2f);
    }

    private void Build()
    {
        _built = true;
        _chain = new Chain();
        _chain.Segments.Add(this);
        if (_tail == null || Spawner == null || SourcePrefab == null) return;
        for (int i = 0; i < _tail.Length; i++)
        {
            Vector2 at = new Vector2(transform.position.x, transform.position.y + _spacing * (i + 1) * transform.lossyScale.y);
            Enemy spawned = Spawner.SpawnWorld(Kind, _tail[i], HitMode, SpeedMultiplier, at, SourcePrefab);
            if (spawned is not CaterpillarEnemy segment) continue;
            segment._built = true;
            segment._chain = _chain;
            segment._originX = _originX;
            segment._phase = _phase;
            _chain.Segments.Add(segment);
        }
    }

    protected override void Move()
    {
        if (!_built) Build();
        Vector3 p = transform.position;
        p.y -= _moveSpeed * SpeedMultiplier * Dt;
        p.x = _originX + Mathf.Sin(p.y * _frequency + _phase) * _amplitude;
        transform.position = p;

        SpriteRenderer face = Look != null ? Look.Part("Face") : null;
        if (face != null) face.enabled = IsHead;
    }

    // 머리가 아닌 마디는 무엇에도 맞지 않는다.
    protected override ColorType ResolveHit(ColorType bulletColor, HitMode mode) => IsHead ? base.ResolveHit(bulletColor, mode) : CurrentColor;
    protected override ColorType ResolveBomb(ColorType color) => IsHead ? base.ResolveBomb(color) : CurrentColor;
    protected override ColorType ResolveWild() => IsHead ? base.ResolveWild() : CurrentColor;
}
