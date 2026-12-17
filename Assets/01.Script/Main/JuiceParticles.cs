using System.Collections.Generic;
using UnityEngine;

// Juice의 파티클(GameDesign 7.2 연출): 물감 튀김. 물감 덩이(Splat)가 찰싹 퍼졌다 사라지고,
// 물감 방울(Drops)이 튀어 올랐다 떨어져 바닥에 납작해진다. 덩이·방울은 회색조 스프라이트에 색을 곱해
// 가장자리가 같은 색의 짙은 톤(UI 젤리 톤과 같은 규칙)이 된다. 원 조각(Burst)은 작은 부스러기에 남겨 둔다.
// 게임 시간(Time.deltaTime)으로 흘러서 히트스톱 동안에는 파편도 함께 거의 멈춘다.
public sealed class JuiceParticles
{
    private const int MaxParticles = 320;
    private const int SplatVariants = 4;
    private const float EdgeShade = 0.64f;     // 가장자리 밝기(ToneEdge의 0.65와 맞춘다)
    private const float PopTime = 0.12f;       // 덩이가 다 퍼지기까지(초)
    private const float FadeFrom = 0.55f;      // 수명의 이만큼부터 흐려진다

    private enum Kind { Shrink, Splat, Drop }

    private sealed class Particle
    {
        public Transform T;
        public SpriteRenderer R;
        public Kind Kind;
        public Vector2 Vel, Gravity;
        public float Life, MaxLife, Drag, Scale0, Scale1, LandAt, Aspect;
        public Color Color;
    }

    private readonly Transform _parent;
    private readonly Sprite _circle;
    private readonly Sprite _drop;
    private readonly Sprite[] _splats = new Sprite[SplatVariants];
    private readonly List<Particle> _active = new List<Particle>();
    private readonly Stack<Particle> _pool = new Stack<Particle>();

    public JuiceParticles(Transform parent)
    {
        _parent = parent;
        _circle = ProcSprites.Create(64, (x, y) => Mathf.Clamp01((1f - Mathf.Sqrt(x * x + y * y)) * 6f));
        _drop = ProcSprites.CreateShaded(64, (x, y) => Paint(Mathf.Sqrt(x * x + y * y) / 0.9f, 0.22f, 10f));
        for (int i = 0; i < SplatVariants; i++) _splats[i] = CreateSplat(i);
    }

    // 둘레가 울퉁불퉁한 물감 덩이. 변형마다 다른 위상의 물결 세 개를 더해 모양을 바꾼다.
    private static Sprite CreateSplat(int seed)
    {
        System.Random rng = new System.Random(911 + seed * 37);
        float p1 = (float)rng.NextDouble() * 6.28f, p2 = (float)rng.NextDouble() * 6.28f, p3 = (float)rng.NextDouble() * 6.28f;
        return ProcSprites.CreateShaded(128, (x, y) =>
        {
            float angle = Mathf.Atan2(y, x);
            float radius = 0.76f + 0.09f * Mathf.Sin(3f * angle + p1) + 0.06f * Mathf.Sin(5f * angle + p2) + 0.04f * Mathf.Sin(8f * angle + p3);
            return Paint(Mathf.Sqrt(x * x + y * y) / radius, 0.12f, 18f);
        });
    }

    // 거리 d(가장자리가 1)에서의 (밝기, 알파). 가장자리 edge만큼은 짙은 톤, 그 안은 본래 색이다.
    private static Vector2 Paint(float d, float edge, float sharpness)
    {
        float alpha = Mathf.Clamp01((1f - d) * sharpness);
        float shade = Mathf.Lerp(1f, EdgeShade, Mathf.Clamp01((d - (1f - edge)) * sharpness * 1.5f));
        return new Vector2(shade, alpha);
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

            float age = p.MaxLife - p.Life;
            float t = age / p.MaxLife;
            Color c = p.Color;
            switch (p.Kind)
            {
                case Kind.Shrink:
                {
                    float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                    p.Vel *= Mathf.Max(0f, 1f - p.Drag * dt);
                    p.T.position += (Vector3)(p.Vel * dt);
                    p.T.localScale = Vector3.one * Mathf.Lerp(p.Scale0, p.Scale1, eased);
                    c.a *= 1f - t * t;
                    break;
                }
                case Kind.Splat:
                {
                    // 찰싹 퍼지며 살짝 넘쳤다가 자리를 잡고, 잠깐 출렁인 뒤 흐려진다.
                    float pop = age < PopTime ? BackOut(age / PopTime) : 1f + 0.04f * Mathf.Sin(age * 30f) * Mathf.Max(0f, 1f - age / 0.4f);
                    float s = p.Scale1 * pop;
                    p.T.localScale = new Vector3(s * p.Aspect, s, 1f);
                    c.a *= Fade(t);
                    break;
                }
                case Kind.Drop:
                {
                    // 튀어 오르며 떨어지다가 LandAt에 멈추고 납작해진다.
                    if (age < p.LandAt)
                    {
                        p.Vel += p.Gravity * dt;
                        p.T.position += (Vector3)(p.Vel * dt);
                        p.T.localScale = Vector3.one * p.Scale1;
                    }
                    else
                    {
                        float flat = Mathf.Clamp01((age - p.LandAt) / 0.06f);
                        p.T.localScale = new Vector3(p.Scale1 * (1f + 0.35f * flat), p.Scale1 * (1f - 0.2f * flat), 1f);
                    }
                    c.a *= Fade(t);
                    break;
                }
            }
            p.R.color = c;
        }
    }

    private static float Fade(float t) => t < FadeFrom ? 1f : 1f - Mathf.Pow((t - FadeFrom) / (1f - FadeFrom), 2f);

    private static float BackOut(float x)
    {
        const float c = 1.7f;
        float u = Mathf.Clamp01(x) - 1f;
        return 1f + (c + 1f) * u * u * u + c * u * u;
    }

    // 물감 덩이 하나(지름 size)와 왼쪽 위 반사광. 덩이는 돌린 각도와 모양이 매번 다르다.
    public void Splat(Vector2 pos, Color color, float size, float life)
    {
        Sprite sprite = _splats[Random.Range(0, SplatVariants)];
        Particle p = Spawn(sprite, pos, color, 0f, size, life, Vector2.zero, 0f, 58, Kind.Splat);
        if (p != null) p.T.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));

        Vector2 shinePos = pos + new Vector2(-0.18f, 0.2f) * size;
        Particle shine = Spawn(_circle, shinePos, new Color(1f, 1f, 1f, 0.75f), 0f, size * 0.16f, life * 0.8f, Vector2.zero, 0f, 62, Kind.Splat);
        if (shine != null)
        {
            shine.Aspect = 1.9f;
            shine.T.rotation = Quaternion.Euler(0f, 0f, 35f);
        }
    }

    // 사방으로 튀어 올랐다 떨어지는 물감 방울. size는 덩이 지름 기준 크기이고 방울은 그 18~32%다.
    public void Drops(Vector2 pos, Color color, int count, float size, float life)
    {
        float gravity = size * 7f;
        for (int i = 0; i < count; i++)
        {
            float angle = Random.value * Mathf.PI * 2f;
            float speed = size * Random.Range(2f, 4.5f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed + Vector2.up * size * 1.2f;
            float scale = size * Random.Range(0.18f, 0.32f);
            Particle p = Spawn(_drop, pos, color, scale, scale, life * Random.Range(0.85f, 1.15f), vel, 0f, 60, Kind.Drop);
            if (p == null) continue;
            p.Gravity = Vector2.down * gravity;
            p.LandAt = p.MaxLife * Random.Range(0.4f, 0.55f);
        }
    }

    // 둘레에서 target으로 빨려 들며 줄어드는 물감 방울(흡수형이 색을 삼킬 때). life 끝에 target에 닿는다.
    public void Suck(Vector2 target, Color color, int count, float radius, float size, float life)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = (i + Random.value * 0.6f) / count * Mathf.PI * 2f;
            Vector2 start = target + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius * Random.Range(0.75f, 1f);
            float t = life * Random.Range(0.8f, 1f);
            Spawn(_drop, start, color, size, size * 0.25f, t, (target - start) / t, 0f, 61, Kind.Shrink);
        }
    }

    // 사방으로 흩어지며 줄어드는 원 조각들(작은 부스러기)
    public void Burst(Vector2 pos, Color color, int count, float speed, float size, float life)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = Random.value * Mathf.PI * 2f;
            float s = speed * Random.Range(0.35f, 1f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * s;
            Color c = Color.Lerp(color, Color.white, Random.Range(0f, 0.35f));
            float scale = size * Random.Range(0.6f, 1.2f);
            Spawn(_circle, pos, c, scale, 0f, life * Random.Range(0.7f, 1.2f), vel, 3.5f, 61, Kind.Shrink);
        }
    }

    private Particle Spawn(Sprite sprite, Vector2 pos, Color color, float scale0, float scale1,
        float life, Vector2 vel, float drag, int order, Kind kind)
    {
        if (_active.Count >= MaxParticles) return null;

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
        p.T.rotation = Quaternion.identity;
        p.T.localScale = Vector3.one * scale0;
        p.Kind = kind;
        p.Vel = vel;
        p.Gravity = Vector2.zero;
        p.Life = p.MaxLife = life;
        p.Drag = drag;
        p.Scale0 = scale0;
        p.Scale1 = scale1;
        p.LandAt = float.MaxValue;
        p.Aspect = 1f;
        p.Color = color;
        _active.Add(p);
        return p;
    }
}
