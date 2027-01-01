using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 골드 연출(GameDesign 8.12)의 그림 층. 날아가는 코인, 지나간 자리의 꼬리, 도착 반짝이·고리·조각을 메시 하나로 그린다.
// 입력은 받지 않는다. 메인 캔버스가 Screen Space - Camera라 월드 파티클 대신 UI 메시로 그린다(AmbientBurst와 같은 방식).
// 올린 골드 칩(정렬 순서 5)보다 위에 그리려고 정렬 순서 6의 별도 캔버스에 둔다. 좌표는 이 층의 로컬 좌표다.
// 숫자는 이 층이 GoldDisplay에 코인 몫만큼 직접 올리고 내린다(연출 시작 때 BeginHold, 끝나면 EndHold). 시작은 GoldFx가 한다.
[RequireComponent(typeof(CanvasRenderer))]
public class GoldFxLayer : MaskableGraphic
{
    private const int SortingOrder = 6;
    private const int MaxParticles = 480;
    private const int CoinSegments = 20;
    private const int DotSegments = 10;
    private const int RingSegments = 40;
    private const float TrailInterval = 0.03f;
    private const float FinalBurstRadius = 60f;   // 마지막 코인이 칩에서 터뜨리는 조각의 기준 반지름

    // 버튼·칩처럼 연출이 가리키는 자리. 누른 순간 붙잡아 두면 버튼이 사라지거나 MAX 판으로 바뀌어도 그 자리에서 연출한다.
    public struct Spot
    {
        public Vector2 Center;
        public Vector2 Size;
    }

    private class Effect
    {
        public GoldFxKind Kind;
        public GoldFxProfile Profile;
        public Spot Spot;
        public int Remaining;
        public Action<float> OnFinished;
    }

    private struct Coin
    {
        public Effect Effect;
        public Vector2 Start;      // 얻을 때는 튀어나와 머무는 자리, 쓸 때는 칩
        public Vector2 Origin;     // 얻을 때 버튼 윗면에서 튀어나오는 자리
        public Vector2 Control;
        public Vector2 End;
        public float Delay;
        public float Hold;
        public float Age;
        public float Spin;
        public float Trail;
        public int Share;
        public bool Started;
    }

    private enum ParticleKind
    {
        Dot,
        Ring,
        Flash
    }

    private struct Particle
    {
        public ParticleKind Kind;
        public Vector2 Position;
        public Vector2 Velocity;
        public float Drag;
        public float Life;
        public float MaxLife;
        public float Size0;
        public float Size1;
        public Color Color;
        public bool Under;    // 코인 아래에 그린다(꼬리)
    }

    private readonly List<Coin> _coins = new List<Coin>();
    private readonly List<Particle> _particles = new List<Particle>();
    private readonly List<Vector2> _outline = new List<Vector2>(RingSegments);
    private readonly Vector3[] _corners = new Vector3[4];
    private GoldDisplay _display;
    private Canvas _root;
    private bool _drawn;

    public GoldDisplay Display => _display;
    public bool IsPlaying => _coins.Count > 0 || _particles.Count > 0;
    public int LiveCoins => _coins.Count;

    // 메인 캔버스 아래에 코드로 만든다(씬에 저장되지 않는다).
    public static GoldFxLayer Create(Transform parent, GoldDisplay display)
    {
        RectTransform rect = MapUi.NewRect("GoldFxLayer", parent);
        MapUi.Stretch(rect);

        Canvas canvas = rect.gameObject.AddComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = SortingOrder;

        GoldFxLayer layer = rect.gameObject.AddComponent<GoldFxLayer>();
        layer.raycastTarget = false;
        layer._display = display;
        return layer;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        GoldFx.Register(this);
        GoldFx.CoinSpawned += OnCoinSpawned;
        GoldFx.CoinDeparted += OnCoinDeparted;
        GoldFx.CoinArrived += OnCoinArrived;
    }

    // 코인 소리(GameDesign 8.12). 한 번에 많으면 40개가 잇따라 오므로 소리가 짧고, 도착음은 이어질수록 음이 올라간다.
    // 쓸 때 코인이 구매 버튼에 닿는 소리는 내지 않는다(구매 소리가 따로 있다).
    private const float ArriveStreakGap = 0.25f;
    private const float ArrivePitchStep = 0.025f;
    private const int ArrivePitchSteps = 24;
    private float _lastArrive = -10f;
    private int _arriveStreak;

    private static void OnCoinSpawned(float volume) => UiAudio.Play(SfxId.UiCoinSpawn, 1f, volume);

    private static void OnCoinDeparted() => UiAudio.Play(SfxId.UiCoinDepart);

    private void OnCoinArrived(GoldFxKind kind, float volume)
    {
        if (kind != GoldFxKind.Gain) return;
        float now = Time.unscaledTime;
        _arriveStreak = now - _lastArrive > ArriveStreakGap ? 0 : Mathf.Min(_arriveStreak + 1, ArrivePitchSteps);
        _lastArrive = now;
        UiAudio.Play(SfxId.UiCoinArrive, 1f + _arriveStreak * ArrivePitchStep, volume);
    }

    protected override void OnDisable()
    {
        GoldFx.CoinSpawned -= OnCoinSpawned;
        GoldFx.CoinDeparted -= OnCoinDeparted;
        GoldFx.CoinArrived -= OnCoinArrived;
        GoldFx.Unregister(this);
        CancelAll();
        _particles.Clear();
        if (_display != null) _display.SyncToWallet();
        base.OnDisable();
    }

    // 버튼·칩의 자리를 이 층의 좌표로 붙잡는다.
    public Spot Capture(RectTransform target)
    {
        target.GetWorldCorners(_corners);
        Vector2 a = WorldToLocal(_corners[0]);
        Vector2 b = WorldToLocal(_corners[2]);
        return new Spot { Center = (a + b) * 0.5f, Size = new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)) };
    }

    private Vector2 WorldToLocal(Vector3 world)
    {
        if (_root == null) _root = canvas != null ? canvas.rootCanvas : null;
        Camera cam = _root != null && _root.renderMode != RenderMode.ScreenSpaceOverlay ? _root.worldCamera : null;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(cam, world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, cam, out Vector2 local);
        return local;
    }

    // 진행 초기화처럼 숫자를 곧바로 맞춰야 할 때. 날아가던 코인은 몫을 반영하지 않고 사라진다.
    public void CancelAll()
    {
        _coins.Clear();
        SetVerticesDirty();
    }

    // amount만큼의 골드를 profile에 맞춰 연출한다. 화면에 동시에 있는 코인 상한(8.12)을 넘는 몫은 연출 없이 숫자에 바로 더한다.
    // onFinished는 마지막 코인이 도착(쓸 때)하거나 연출이 끝났을 때 한 번 불리고, 버튼 출렁임 세기(0~1)를 받는다.
    public void Play(GoldFxKind kind, Spot spot, int amount, GoldFxProfile profile, Action<float> onFinished)
    {
        int[] shares = GoldFxMath.SplitAmount(amount, profile.Coins);
        int count = Mathf.Min(shares.Length, Mathf.Max(0, GoldFxMath.MaxLiveCoins - _coins.Count));
        bool gain = kind == GoldFxKind.Gain;

        _display.BeginHold();
        for (int i = count; i < shares.Length; i++) _display.AddShown(gain ? shares[i] : -shares[i]);

        Effect effect = new Effect { Kind = kind, Profile = profile, Spot = spot, Remaining = count, OnFinished = onFinished };
        if (count == 0)
        {
            Finish(effect);
            return;
        }

        Vector2 chip = WorldToLocal(_display.CoinAnchor.TransformPoint(_display.CoinAnchor.rect.center));
        for (int i = 0; i < count; i++)
        {
            Coin coin = new Coin
            {
                Effect = effect,
                Share = shares[i],
                Delay = GoldFxMath.StartDelay(i, profile.SpawnInterval),
                Spin = UnityEngine.Random.value * Mathf.PI * 2f
            };

            float bend = (gain ? GoldFxMath.GainBend : GoldFxMath.SpendBend)
                + UnityEngine.Random.Range(-GoldFxMath.BendJitter, GoldFxMath.BendJitter);
            if (gain)
            {
                float reach = Mathf.Min(spot.Size.x * 0.35f, profile.SpawnSpread);
                coin.Origin = spot.Center + new Vector2(UnityEngine.Random.Range(-reach, reach), spot.Size.y * 0.5f);
                coin.Start = coin.Origin + new Vector2(UnityEngine.Random.Range(-14f, 14f), GoldFxMath.PopRise);
                coin.End = chip;
                coin.Hold = UnityEngine.Random.Range(GoldFxMath.HoldMin, GoldFxMath.HoldMax);
            }
            else
            {
                coin.Start = chip;
                coin.End = spot.Center + new Vector2(UnityEngine.Random.Range(-0.15f, 0.15f) * spot.Size.x,
                    UnityEngine.Random.Range(-0.15f, 0.15f) * spot.Size.y);
            }
            coin.Control = GoldFxMath.ControlPoint(coin.Start, coin.End, bend);
            _coins.Add(coin);
        }

        SetVerticesDirty();
    }

    private void Update()
    {
        if (!IsPlaying)
        {
            // 마지막 조각이 사라진 다음 프레임에 메시를 한 번 더 비운다.
            if (_drawn)
            {
                _drawn = false;
                SetVerticesDirty();
            }
            return;
        }

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        UpdateCoins(dt);
        UpdateParticles(dt);
        _drawn = true;
        SetVerticesDirty();
    }

    private void LateUpdate()
    {
        GoldFx.EndFrame();
    }

    private void UpdateCoins(float dt)
    {
        for (int i = _coins.Count - 1; i >= 0; i--)
        {
            Coin coin = _coins[i];
            coin.Age += dt;
            float t = coin.Age - coin.Delay;
            if (t < 0f)
            {
                _coins[i] = coin;
                continue;
            }

            bool gain = coin.Effect.Kind == GoldFxKind.Gain;
            if (!coin.Started)
            {
                coin.Started = true;
                if (gain) GoldFx.RaiseSpawned(coin.Effect.Profile.SoundVolume);
                else
                {
                    _display.AddShown(-coin.Share);
                    _display.Pulse(coin.Effect.Profile.ChipNudge);
                    GoldFx.RaiseDeparted();
                }
            }

            float flight = FlightProgress(coin, t);
            if (flight >= 1f)
            {
                _coins.RemoveAt(i);
                Arrive(coin);
                continue;
            }

            if (flight > 0f)
            {
                coin.Trail += dt;
                if (gain && coin.Trail >= TrailInterval)
                {
                    coin.Trail = 0f;
                    EmitTrail(coin, Pose(coin, t, out float scale), scale);
                }
            }

            _coins[i] = coin;
        }
    }

    // 날아가는 진행도 0~1(아직 날기 전이면 0 이하)
    private static float FlightProgress(Coin coin, float t)
    {
        if (coin.Effect.Kind == GoldFxKind.Gain)
            return (t - GoldFxMath.PopDuration - coin.Hold) / GoldFxMath.GainFlightTime;
        return t / GoldFxMath.SpendFlightTime;
    }

    // 코인의 지금 자리와 크기 배율(코인 개수 배율 포함). 날기 전 튀어나오는 동안의 모양도 여기서 정한다.
    private Vector2 Pose(Coin coin, float t, out float scale)
    {
        float size = coin.Effect.Profile.CoinScale;
        float flight = FlightProgress(coin, t);

        if (coin.Effect.Kind == GoldFxKind.Gain)
        {
            if (flight <= 0f)
            {
                float p = Mathf.Clamp01(t / GoldFxMath.PopDuration);
                scale = size * JellyMotion.Pop(p);
                return Vector2.Lerp(coin.Origin, coin.Start, 1f - (1f - p) * (1f - p));
            }

            scale = size * Mathf.Lerp(1f, 0.8f, flight);
            return GoldFxMath.Bezier(coin.Start, coin.Control, coin.End, GoldFxMath.GainFlightEase(flight));
        }

        scale = size * Mathf.Lerp(0.6f, 1f, Mathf.Clamp01(t / GoldFxMath.SpendAppearTime)) * Mathf.Lerp(1f, 0.9f, flight);
        return GoldFxMath.Bezier(coin.Start, coin.Control, coin.End, GoldFxMath.SpendFlightEase(flight));
    }

    private void Arrive(Coin coin)
    {
        Effect effect = coin.Effect;
        GoldFxProfile profile = effect.Profile;
        bool last = effect.Remaining == 1;
        Palette(out Color fill, out Color edge);
        Color light = Color.Lerp(fill, Color.white, 0.6f);

        if (effect.Kind == GoldFxKind.Gain)
        {
            _display.AddShown(coin.Share);
            _display.Pulse(last ? profile.FinalPunch : profile.ChipPunch);

            float r = GoldFxMath.CoinRadius * profile.ArrivalSparkScale;
            Spawn(ParticleKind.Flash, coin.End, Vector2.zero, 0f, 0.16f, r * 0.7f, r * 1.5f, new Color(1f, 1f, 1f, 0.5f), false);
            for (int i = 0; i < profile.ArrivalSparks; i++) SpawnSpark(coin.End, r * 0.2f, 180f, 360f, i % 2 == 0 ? light : Color.white);
            if (last)
            {
                Spawn(ParticleKind.Ring, coin.End, Vector2.zero, 0f, 0.38f, r * 0.8f, r * 2.4f * profile.FinalRingScale, edge, false);
                SpawnFragments(coin.End, FinalBurstRadius, profile.FinalFragments);
            }
        }
        else
        {
            float r = GoldFxMath.CoinRadius;
            for (int i = 0; i < 2; i++) SpawnSpark(coin.End, r * 0.14f, 120f, 240f, light);
            if (last) SpendBurst(effect);
        }

        GoldFx.RaiseArrived(effect.Kind, profile.SoundVolume);
        effect.Remaining--;
        if (effect.Remaining == 0) Finish(effect);
    }

    // 구매 버튼에서 터지는 섬광·고리·둥근 조각(마지막 코인이 도착할 때 한 번)
    private void SpendBurst(Effect effect)
    {
        GoldFxProfile profile = effect.Profile;
        Vector2 position = effect.Spot.Center;
        float r = Mathf.Max(effect.Spot.Size.y * 0.5f, 40f);
        Palette(out Color fill, out Color _);

        Spawn(ParticleKind.Flash, position, Vector2.zero, 0f, 0.2f, r * 0.6f, r * 1.2f * profile.BurstRingScale, new Color(1f, 1f, 1f, 0.55f), false);
        Spawn(ParticleKind.Ring, position, Vector2.zero, 0f, 0.45f, r * 0.5f, r * 1.6f * profile.BurstRingScale, fill, false);

        SpawnFragments(position, r, profile.BurstFragments);
    }

    // 사방으로 고르게 튀는 둥근 조각. r은 터지는 자리의 반지름이다.
    private void SpawnFragments(Vector2 position, float r, int count)
    {
        Palette(out Color fill, out Color edge);
        for (int i = 0; i < count; i++)
        {
            float angle = (i + UnityEngine.Random.Range(-0.35f, 0.35f)) / count * Mathf.PI * 2f;
            Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            float size = r * UnityEngine.Random.Range(0.1f, 0.17f);
            Color tint = Color.Lerp(i % 3 == 0 ? edge : fill, Color.white, UnityEngine.Random.Range(0f, 0.3f));
            Spawn(ParticleKind.Dot, position + dir * (r * 0.3f), dir * UnityEngine.Random.Range(380f, 760f), 4.5f,
                UnityEngine.Random.Range(0.45f, 0.7f), size, size * 0.2f, tint, false);
        }
    }

    private void Finish(Effect effect)
    {
        _display.EndHold();
        // 연출 중에 연출 밖의 골드 변화가 섞여도 마지막에는 보유 골드와 정확히 같게 맞춘다.
        if (!_display.IsHeld) _display.SetShown(CurrencyWallet.Gold);
        effect.OnFinished?.Invoke(effect.Profile.ButtonWobble);
    }

    private void EmitTrail(Coin coin, Vector2 position, float scale)
    {
        Palette(out Color fill, out Color _);
        float size = GoldFxMath.CoinRadius * scale * 0.34f;
        Spawn(ParticleKind.Dot, position, Vector2.zero, 0f, 0.28f, size, 0f, Color.Lerp(fill, Color.white, 0.4f), true);
    }

    private void SpawnSpark(Vector2 position, float size, float minSpeed, float maxSpeed, Color color)
    {
        float angle = UnityEngine.Random.value * Mathf.PI * 2f;
        Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
        Spawn(ParticleKind.Dot, position, dir * UnityEngine.Random.Range(minSpeed, maxSpeed), 4f,
            UnityEngine.Random.Range(0.3f, 0.45f), size, 0f, color, false);
    }

    private void Spawn(ParticleKind kind, Vector2 position, Vector2 velocity, float drag, float life, float size0, float size1,
        Color color, bool under)
    {
        if (_particles.Count >= MaxParticles) return;

        _particles.Add(new Particle
        {
            Kind = kind, Position = position, Velocity = velocity, Drag = drag, Life = life, MaxLife = life,
            Size0 = size0, Size1 = size1, Color = color, Under = under
        });
    }

    private void UpdateParticles(float dt)
    {
        for (int i = _particles.Count - 1; i >= 0; i--)
        {
            Particle p = _particles[i];
            p.Life -= dt;
            if (p.Life <= 0f)
            {
                // 그리는 순서를 지키려고 순서를 유지한 채 뺀다.
                _particles.RemoveAt(i);
                continue;
            }

            p.Velocity *= Mathf.Max(0f, 1f - p.Drag * dt);
            p.Position += p.Velocity * dt;
            _particles[i] = p;
        }
    }

    private static void Palette(out Color fill, out Color edge)
    {
        UIRoleColors reward = GameAssets.UIPalette.Get(UIRole.Reward);
        fill = reward.Fill;
        edge = reward.Edge;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (!IsPlaying) return;

        DrawParticles(vh, true);
        DrawCoins(vh);
        DrawParticles(vh, false);
    }

    private void DrawCoins(VertexHelper vh)
    {
        Palette(out Color fill, out Color edge);
        Color light = Color.Lerp(fill, Color.white, 0.7f);

        foreach (Coin coin in _coins)
        {
            float t = coin.Age - coin.Delay;
            if (t < 0f) continue;

            Vector2 center = Pose(coin, t, out float scale);
            float radius = GoldFxMath.CoinRadius * scale;
            float width = GoldFxMath.SpinWidth(coin.Spin + coin.Age * GoldFxMath.SpinSpeed);

            // 동전 테(어두운 금색) 안에 밝은 면을 얹는다. 옆면에 가까워지면 테만 얇게 남는다.
            VectorShapes.AddPolygonFan(vh, center, Ellipse(center, radius, radius * width, CoinSegments), edge);
            VectorShapes.AddPolygonFan(vh, center, Ellipse(center, radius * 0.78f, radius * 0.78f * width, CoinSegments), fill);
            if (width > 0.45f)
            {
                Vector2 shine = center + new Vector2(-0.22f * radius * width, 0.26f * radius);
                VectorShapes.AddPolygonFan(vh, shine, Ellipse(shine, radius * 0.17f, radius * 0.17f * width, DotSegments), light);
            }
        }
    }

    private void DrawParticles(VertexHelper vh, bool under)
    {
        foreach (Particle p in _particles)
        {
            if (p.Under != under) continue;

            float t = 1f - p.Life / p.MaxLife;
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            float size = Mathf.Lerp(p.Size0, p.Size1, eased);
            Color c = p.Color;

            switch (p.Kind)
            {
                case ParticleKind.Dot:
                    c.a *= 1f - t * t;
                    VectorShapes.AddPolygonFan(vh, p.Position, VectorShapes.CircleOutline(p.Position, size, DotSegments, _outline), c);
                    break;

                case ParticleKind.Ring:
                    c.a *= (1f - t) * 0.9f;
                    VectorShapes.AddArc(vh, p.Position, size, Mathf.Lerp(size * 0.22f, 2f, eased), 0f, 360f, RingSegments, c);
                    break;

                case ParticleKind.Flash:
                    Color edge = c;
                    edge.a = 0f;
                    c.a *= (1f - t) * (1f - t);
                    VectorShapes.AddPolygonFan(vh, p.Position, VectorShapes.CircleOutline(p.Position, size, RingSegments, _outline), c, edge);
                    break;
            }
        }
    }

    private List<Vector2> Ellipse(Vector2 center, float radiusX, float radiusY, int segments)
    {
        _outline.Clear();
        for (int i = 0; i < segments; i++)
        {
            float angle = Mathf.PI * 2f * i / segments;
            _outline.Add(center + new Vector2(Mathf.Cos(angle) * radiusX, Mathf.Sin(angle) * radiusY));
        }
        return _outline;
    }
}
