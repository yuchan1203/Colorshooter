using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 메인 화면 도형이 터질 때의 섬광·고리·조각을 메시 하나로 그린다. 입력은 받지 않는다.
// 메인 화면 캔버스가 Screen Space - Camera라서 월드 파티클(Juice) 대신 UI 메시로 연출한다.
// 부모(InteractiveArea)를 꽉 채우므로 좌표는 부모 기준 위치를 그대로 쓴다.
[RequireComponent(typeof(CanvasRenderer))]
public class AmbientBurst : MaskableGraphic
{
    private const int MaxParticles = 240;
    private const int DotSegments = 12;
    private const int RingSegments = 48;
    private const int FragmentCount = 10;
    private const int SparkCount = 5;

    private enum Kind
    {
        Dot,
        Diamond,
        Ring,
        Flash
    }

    private struct Particle
    {
        public Kind Kind;
        public Vector2 Position;
        public Vector2 Velocity;
        public float Drag;
        public float Life;
        public float MaxLife;
        public float Size0;
        public float Size1;
        public float Angle;
        public float Spin;
        public Color Color;
    }

    private readonly List<Particle> _particles = new List<Particle>();
    private readonly List<Vector2> _outline = new List<Vector2>(RingSegments);

    public bool IsPlaying => _particles.Count > 0;

    // position에서 color 도형이 터진다. radius는 터진 도형의 몸통 반지름이고, 조각은 원래 도형과 같은 모양이다.
    public void Burst(Vector2 position, Color color, bool diamond, float radius)
    {
        color.a = 1f;
        Spawn(Kind.Flash, position, Vector2.zero, 0f, 0.18f, radius * 0.8f, radius * 1.6f, new Color(1f, 1f, 1f, 0.55f));
        Spawn(Kind.Ring, position, Vector2.zero, 0f, 0.42f, radius * 0.9f, radius * 2.3f, color);

        for (int i = 0; i < FragmentCount; i++)
        {
            float angle = (i + Random.Range(-0.35f, 0.35f)) / FragmentCount * Mathf.PI * 2f;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float size = radius * Random.Range(0.13f, 0.22f);
            Color tint = Color.Lerp(color, Color.white, Random.Range(0f, 0.3f));
            Spawn(diamond ? Kind.Diamond : Kind.Dot, position + dir * (radius * 0.45f), dir * Random.Range(420f, 820f),
                4.5f, Random.Range(0.45f, 0.7f), size, size * 0.2f, tint, Random.Range(0f, 360f), Random.Range(-540f, 540f));
        }

        for (int i = 0; i < SparkCount; i++)
        {
            float angle = Random.value * Mathf.PI * 2f;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Spawn(Kind.Dot, position, dir * Random.Range(250f, 520f), 3f, Random.Range(0.3f, 0.5f),
                radius * 0.07f, 0f, Color.white);
        }

        SetVerticesDirty();
    }

    private void Spawn(Kind kind, Vector2 position, Vector2 velocity, float drag, float life, float size0, float size1,
        Color color, float angle = 0f, float spin = 0f)
    {
        if (_particles.Count >= MaxParticles) return;

        _particles.Add(new Particle
        {
            Kind = kind, Position = position, Velocity = velocity, Drag = drag, Life = life, MaxLife = life,
            Size0 = size0, Size1 = size1, Angle = angle, Spin = spin, Color = color
        });
    }

    private void Update()
    {
        if (_particles.Count == 0) return;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            p.Life -= dt;
            if (p.Life <= 0f)
            {
                // 그리는 순서(섬광 → 고리 → 조각)를 지키려고 순서를 유지한 채 뺀다.
                _particles.RemoveAt(i);
                continue;
            }

            p.Velocity *= Mathf.Max(0f, 1f - p.Drag * dt);
            p.Position += p.Velocity * dt;
            p.Angle += p.Spin * dt;
            _particles[i] = p;
        }

        // 마지막 조각이 사라진 프레임에도 다시 그려 메시를 비운다.
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        foreach (Particle p in _particles)
        {
            float t = 1f - p.Life / p.MaxLife;
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            float size = Mathf.Lerp(p.Size0, p.Size1, eased);
            Color c = p.Color;

            switch (p.Kind)
            {
                case Kind.Dot:
                    c.a *= 1f - t * t;
                    VectorShapes.AddPolygonFan(vh, p.Position, VectorShapes.CircleOutline(p.Position, size, DotSegments, _outline), c);
                    break;

                case Kind.Diamond:
                    c.a *= 1f - t * t;
                    VectorShapes.AddPolygonFan(vh, p.Position, VectorShapes.DiamondOutline(p.Position, size, p.Angle, _outline), c);
                    break;

                case Kind.Ring:
                    c.a *= (1f - t) * 0.9f;
                    VectorShapes.AddArc(vh, p.Position, size, Mathf.Lerp(size * 0.22f, 2f, eased), 0f, 360f, RingSegments, c);
                    break;

                case Kind.Flash:
                    Color edge = c;
                    edge.a = 0f;
                    c.a *= (1f - t) * (1f - t);
                    VectorShapes.AddPolygonFan(vh, p.Position, VectorShapes.CircleOutline(p.Position, size, RingSegments, _outline), c, edge);
                    break;
            }
        }
    }
}
