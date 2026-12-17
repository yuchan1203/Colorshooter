using System.Collections.Generic;
using UnityEngine;

// 틀린 색을 삼켜 색이 늘어나는 적(GameDesign 6.1). 흡수형은 입을 다물었다 벌렸다 하고, 먹보(_alwaysOpen)는 늘 벌린다.
// 두 색 이상(흰색·2차색)을 품으면 둘 다 입을 꼭 다문다. 벌린 입에 틀린 색을 맞으면 두 비트를 삼키고,
// 다문 동안은 보통 토글이다. 맞는 색은 언제나 지운다. 안전 모드·안전 효과에서는 일반 적과 같다.
public class AbsorberEnemy : NormalEnemy
{
    [SerializeField] private int _absorbBits = 2;
    [Tooltip("켜면 입을 늘 벌린다(먹보). 끄면 다물기와 벌리기를 되풀이한다(흡수형)")]
    [SerializeField] private bool _alwaysOpen;
    [SerializeField] private float _shutTime = 1.5f;
    [SerializeField] private float _openTime = 1f;
    [Tooltip("입을 벌리기 전 볼이 부푸는 시간(입을 다문 시간 안)")]
    [SerializeField] private float _warnTime = 0.4f;

    private const float OpenAnimTime = 0.12f;   // 입이 벌어지는 그림 시간(실제 시간). 삼키면 바로 닫는다
    private const float CheekPuff = 0.08f;       // 벌리기 전 볼이 옆으로 부푸는 양
    private const float GulpTime = 0.5f;         // 삼킨 뒤 출렁임(실제 시간)
    private const float LumpTime = 0.55f;        // 삼킨 색 덩이가 볼에 머무는 시간
    private const float LumpGap = 0.06f;         // 덩이 사이 간격
    private const float LumpSize = 0.7f;
    private static readonly Vector2 Cheek = new Vector2(0.25f, -0.02f);

    private sealed class Lump
    {
        public SpriteRenderer Renderer;
        public Vector2 Target;
        public float Age;
    }

    private float _timer;
    private bool _cycleOpen;
    private float _openAmount;                   // 입 그림 0(다묾)~1(벌림)
    private float _gulpTimer;
    private SpriteRenderer _mouth;
    private SpriteRenderer _shut;
    private Vector3 _mouthScale = Vector3.one;
    private Vector2 _mouthOffset;
    private readonly List<Lump> _lumps = new List<Lump>();

    public bool MouthOpen => CanOpen(CurrentColor) && (_alwaysOpen || _cycleOpen);

    // 두 색 이상을 품으면 입을 열지 않는다.
    public static bool CanOpen(ColorType color) => color.BitCount() <= 1;

    // 도감·안내 카드가 그릴 입 부품 이름(흡수형·먹보가 아니면 null). shut이면 색과 상관없이 다문 입이다.
    public static string MouthPart(EnemyKind kind, ColorType color, bool shut = false)
    {
        if (kind != EnemyKind.Absorber && kind != EnemyKind.Glutton) return null;
        return shut || !CanOpen(color) ? "MouthShut" : "Mouth";
    }

    public override void Init(Transform targetPlayer, ColorType colorType, HitMode hitMode)
    {
        base.Init(targetPlayer, colorType, hitMode);
        _cycleOpen = false;
        _timer = _shutTime;
        BuildMouth();
        _openAmount = MouthOpen ? 1f : 0f;
        ApplyMouth();
    }

    private void BuildMouth()
    {
        if (Look == null || _mouth != null) return;
        _mouth = Look.NewPart("Mouth");
        _shut = Look.NewPart("MouthShut");
        if (_mouth == null) return;
        _mouthScale = _mouth.transform.localScale;
        _mouthOffset = _mouth.transform.localPosition;
    }

    protected override void Move()
    {
        base.Move();

        if (!_alwaysOpen)
        {
            _timer -= Dt;
            if (_timer <= 0f)
            {
                _cycleOpen = !_cycleOpen;
                _timer += _cycleOpen ? _openTime : _shutTime;
            }
        }

        float target = MouthOpen ? 1f : 0f;
        _openAmount = Mathf.MoveTowards(_openAmount, target, Time.deltaTime / OpenAnimTime);
        if (_gulpTimer > 0f) _gulpTimer -= Time.deltaTime;
        ApplyMouth();
        UpdateLumps(Time.deltaTime);
    }

    // 다문 동안은 가는 입, 벌리면 입이 세로로 벌어진다.
    private void ApplyMouth()
    {
        if (_mouth == null) return;
        bool showOpen = _openAmount > 0f;
        _mouth.enabled = showOpen;
        if (_shut != null) _shut.enabled = !showOpen;
        if (showOpen) _mouth.transform.localScale = new Vector3(_mouthScale.x, _mouthScale.y * Mathf.Lerp(0.25f, 1f, _openAmount), _mouthScale.z);
    }

    // 입을 벌리기 직전 볼이 부풀고(흡수형), 삼킨 뒤에는 찌부러졌다가 출렁이며 돌아온다.
    protected override Vector2 ShapeScale
    {
        get
        {
            Vector2 scale = base.ShapeScale;
            if (!_alwaysOpen && !_cycleOpen && CanOpen(CurrentColor) && _warnTime > 0f && _timer < _warnTime)
            {
                float k = 1f - _timer / _warnTime;
                scale = Vector2.Scale(scale, new Vector2(1f + CheekPuff * k, 1f - CheekPuff * 0.4f * k));
            }
            if (_gulpTimer > 0f)
            {
                // 앞 15%는 꿀꺽 찌부러지고(가로로 넓게), 그 뒤 위아래로 출렁이며 잦아든다.
                float t = 1f - _gulpTimer / GulpTime;
                float wave = t < 0.15f ? t / 0.15f : Mathf.Cos((t - 0.15f) / 0.85f * Mathf.PI * 3f) * (1f - (t - 0.15f) / 0.85f);
                scale = Vector2.Scale(scale, new Vector2(1f + 0.16f * wave, 1f - 0.18f * wave));
            }
            return scale;
        }
    }

    protected override ColorType ResolveHit(ColorType bulletColor, HitMode mode)
    {
        if (mode == HitMode.Safe || !MouthOpen) return base.ResolveHit(bulletColor, mode);

        ColorType current = CurrentColor;
        ColorType remaining = current & ~bulletColor;
        ColorType wrong = bulletColor & ~current & ColorType.White;

        if (wrong == ColorType.None) return remaining & ColorType.White;

        // 틀린 색을 우선 흡수하고, 모자라면 아직 없는 다른 색으로 채워 총 _absorbBits개를 더한다.
        ColorType absorbed = ColorType.None;
        int count = 0;
        count = Absorb(wrong, ref absorbed, count);
        Absorb(ColorType.White & ~remaining & ~absorbed, ref absorbed, count);

        Swallow(absorbed);
        return (remaining | absorbed) & ColorType.White;
    }

    // 삼키는 연출: 물감이 입으로 빨려 들고, 입을 탁 다물며 찌부러졌다 출렁이고, 삼킨 색이 볼에 잠깐 머문다.
    private void Swallow(ColorType absorbed)
    {
        _openAmount = 0f;
        _gulpTimer = GulpTime;
        UseOwnPenaltyFx();
        Juice.Swallow(transform.TransformPoint(_mouthOffset), absorbed);

        if (Look == null) return;
        float side = Random.value < 0.5f ? -1f : 1f;
        int index = 0;
        foreach (ColorType primary in ColorTypeExtensions.Primaries)
        {
            if (!absorbed.Has(primary)) continue;
            SpriteRenderer lump = Look.NewPart("Gulp");
            if (lump == null) return;
            lump.color = primary.ToColor();
            lump.transform.localPosition = _mouthOffset;
            lump.transform.localScale = Vector3.zero;
            _lumps.Add(new Lump { Renderer = lump, Target = new Vector2(Cheek.x * side, Cheek.y), Age = -LumpGap * index });
            side = -side;
            index++;
        }
    }

    // 덩이는 입에서 볼로 튀어나가 커졌다가 흐려진다(실제 시간).
    private void UpdateLumps(float dt)
    {
        for (int i = _lumps.Count - 1; i >= 0; i--)
        {
            Lump lump = _lumps[i];
            lump.Age += dt;
            if (lump.Age >= LumpTime)
            {
                Destroy(lump.Renderer.gameObject);
                _lumps.RemoveAt(i);
                continue;
            }
            float t = Mathf.Clamp01(lump.Age / LumpTime);
            float move = Mathf.Clamp01(t / 0.3f);
            float eased = 1f - (1f - move) * (1f - move);
            lump.Renderer.transform.localPosition = Vector2.Lerp(_mouthOffset, lump.Target, eased);
            float size = lump.Age < 0f ? 0f : Mathf.Lerp(0f, LumpSize, eased) * (1f + 0.15f * Mathf.Sin(t * Mathf.PI));
            lump.Renderer.transform.localScale = Vector3.one * size;
            Color c = lump.Renderer.color;
            c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            lump.Renderer.color = c;
        }
    }

    private int Absorb(ColorType candidates, ref ColorType absorbed, int count)
    {
        foreach (ColorType primary in ColorTypeExtensions.Primaries)
        {
            if (count >= _absorbBits) break;
            if (!candidates.Has(primary)) continue;

            absorbed |= primary;
            count++;
        }
        return count;
    }
}
