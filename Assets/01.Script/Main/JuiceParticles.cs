using System.Collections.Generic;
using UnityEngine;

// Juice의 파티클: 원·고리 스프라이트를 풀에서 꺼내 흩뿌리고, 커지거나 줄어들며 사라지게 한다.
// 게임 시간(Time.deltaTime)으로 흘러서 히트스톱 동안에는 파편도 함께 거의 멈춘다.
public sealed class JuiceParticles
{
    private const int MaxParticles = 320;

    private sealed class Particle
    {
        public Transform T;
        public SpriteRenderer R;
        public Vector2 Vel;
        public float Life, MaxLife, Drag, Scale0, Scale1;
        public Color Color;
    }

    private readonly Transform _parent;
    private readonly Sprite _circle, _ring;
    private readonly List<Particle> _active = new List<Particle>();
    private readonly Stack<Particle> _pool = new Stack<Particle>();

    public JuiceParticles(Transform parent)
    {
        _parent = parent;
        _circle = ProcSprites.Create(64, (x, y) => Mathf.Clamp01((1f - Mathf.Sqrt(x * x + y * y)) * 6f));
        _ring = ProcSprites.Create(128, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            float outer = Mathf.Clamp01((1f - d) * 14f);
            float inner = Mathf.Clamp01((d - 0.78f) * 14f);
            return outer * inner;
        });
    }

    public void Tick(float dt)
    {
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Particle p = _active[i];
            p.Life -= dt;
            if (p.Life <= 0f)
            {
                p.R.enabled = false;
                _pool.Push(p);
                _active[i] = _active[_active.Count - 1];
                _active.RemoveAt(_active.Count - 1);
                continue;
            }

            float t = 1f - p.Life / p.MaxLife;
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);

            p.Vel *= Mathf.Max(0f, 1f - p.Drag * dt);
            p.T.position += (Vector3)(p.Vel * dt);
            p.T.localScale = Vector3.one * Mathf.Lerp(p.Scale0, p.Scale1, eased);

            Color c = p.Color;
            c.a *= 1f - t * t;
            p.R.color = c;
        }
    }

    // 사방으로 흩어지며 줄어드는 원 조각들
    public void Burst(Vector2 pos, Color color, int count, float speed, float size, float life)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = Random.value * Mathf.PI * 2f;
            float s = speed * Random.Range(0.35f, 1f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * s;
            Color c = Color.Lerp(color, Color.white, Random.Range(0f, 0.35f));
            float scale = size * Random.Range(0.6f, 1.2f);
            Spawn(_circle, pos, c, scale, 0f, life * Random.Range(0.7f, 1.2f), vel, 3.5f, 60);
        }
    }

    // 제자리에서 퍼지는 고리 하나
    public void Ring(Vector2 pos, Color color, float from, float to, float life)
    {
        Spawn(_ring, pos, color, from, to, life, Vector2.zero, 0f, 59);
    }

    // 제자리에서 커지며 사라지는 흰 원(타격 지점의 번쩍임)
    public void Flash(Vector2 pos, float size, float life)
    {
        Spawn(_circle, pos, Color.white, size * 0.4f, size, life, Vector2.zero, 0f, 61);
    }

    private void Spawn(Sprite sprite, Vector2 pos, Color color, float scale0, float scale1,
        float life, Vector2 vel, float drag, int order)
    {
        if (_active.Count >= MaxParticles) return;

        Particle p;
        if (_pool.Count > 0)
        {
            p = _pool.Pop();
        }
        else
        {
            GameObject obj = new GameObject("P");
            obj.transform.SetParent(_parent, false);
            p = new Particle { T = obj.transform, R = obj.AddComponent<SpriteRenderer>() };
        }

        p.R.sprite = sprite;
        p.R.sortingOrder = order;
        p.R.color = color;
        p.R.enabled = true;
        p.T.position = new Vector3(pos.x, pos.y, 0f);
        p.T.localScale = Vector3.one * scale0;
        p.Vel = vel;
        p.Life = p.MaxLife = life;
        p.Drag = drag;
        p.Scale0 = scale0;
        p.Scale1 = scale1;
        p.Color = color;
        _active.Add(p);
    }
}
