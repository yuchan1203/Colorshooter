using System;
using UnityEngine;

public class PlayerEffects : MonoBehaviour
{
    private sealed class TimedEffect
    {
        public readonly string EndMessage;
        public readonly Action OnEnd;
        public float Remaining;

        public TimedEffect(string endMessage, Action onEnd = null)
        {
            EndMessage = endMessage;
            OnEnd = onEnd;
        }

        public bool Active => Remaining > 0f;
    }

    [SerializeField] private PlayerColor _playerColor;
    [SerializeField] private float _safeZoneDuration = 5f;
    [SerializeField] private float _slowDuration = 5f;
    [SerializeField] private float _slowScale = 0.5f;
    [SerializeField] private float _spreadDuration = 8f;

    private static PlayerEffects _current;

    private const float TickFrom = 1.5f;   // 끝나기 이만큼 전부터 0.5초마다 틱 소리

    private readonly TimedEffect _safeZone = new TimedEffect("안전 구역 종료");
    private readonly TimedEffect _spread = new TimedEffect("분광 종료");
    private readonly TimedEffect _slow = new TimedEffect("감속 종료", () => GameClock.SlowScale = 1f);
    private TimedEffect[] _timedEffects;

    private HealthComponent _health;
    private int _wildCharges;
    private float _durationMultiplier = 1f;

    public static bool SafeZoneActive => _current != null && _current._safeZone.Active;
    public static bool SpreadActive => _current != null && _current._spread.Active;
    public static int WildCharges => _current != null ? _current._wildCharges : 0;

    public float SafeZoneRemaining => _safeZone.Remaining;
    public float SlowRemaining => _slow.Remaining;
    public float SpreadRemaining => _spread.Remaining;
    public bool HasShield => _health != null && _health.HasShield;

    public event Action<string> Message;

    // 아이템 지속 시간 업그레이드(GameDesign 8.10): 안전 구역·감속·분광에 곱한다.
    public void SetDurationMultiplier(float multiplier) => _durationMultiplier = Mathf.Max(0f, multiplier);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _current = null;

    private void Awake()
    {
        _health = GetComponent<HealthComponent>();
        _timedEffects = new[] { _safeZone, _spread, _slow };
    }

    private void OnEnable()
    {
        _current = this;
    }

    private void OnDisable()
    {
        foreach (TimedEffect effect in _timedEffects) effect.Remaining = 0f;
        _wildCharges = 0;
        GameClock.SlowScale = 1f;
        if (_current == this) _current = null;
    }

    // 남아 있으면 true
    public static bool ConsumeWild()
    {
        if (_current == null || _current._wildCharges <= 0) return false;

        _current._wildCharges--;
        return true;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        foreach (TimedEffect effect in _timedEffects)
        {
            if (!effect.Active) continue;

            float before = effect.Remaining;
            effect.Remaining -= dt;
            if (effect.Active)
            {
                // 1.5·1.0·0.5초 남은 순간마다 틱
                for (float t = TickFrom; t > 0f; t -= 0.5f)
                {
                    if (before > t && effect.Remaining <= t) Juice.Sfx(SfxId.EffectTick);
                }
                continue;
            }

            effect.Remaining = 0f;
            effect.OnEnd?.Invoke();
            Juice.Sfx(SfxId.EffectEnd);
            Message?.Invoke(effect.EndMessage);
        }
    }

    public void Apply(ItemType type)
    {
        Juice.ItemPickup(type, transform.position);

        switch (type)
        {
            case ItemType.WaterBalloon:
                UsePrismBomb();
                break;
            case ItemType.Sponge:
                _safeZone.Remaining = _safeZoneDuration * _durationMultiplier;
                Message?.Invoke("안전 구역!");
                break;
            case ItemType.PotLid:
                if (_health != null) _health.HasShield = true;
                Message?.Invoke("방어막!");
                break;
            case ItemType.Bandage:
                int healed = _health != null ? _health.Heal(1) : 0;
                Message?.Invoke(healed > 0 ? "회복!" : "체력이 가득해요");
                break;
            case ItemType.Hourglass:
                _slow.Remaining = _slowDuration * _durationMultiplier;
                GameClock.SlowScale = _slowScale;
                Message?.Invoke("감속!");
                break;
            case ItemType.Eraser:
                _wildCharges++;
                Message?.Invoke("필살탄!");
                break;
            case ItemType.Prism:
                _spread.Remaining = _spreadDuration * _durationMultiplier;
                Message?.Invoke("분광!");
                break;
        }
    }

    private void UsePrismBomb()
    {
        ColorType color = _playerColor != null ? _playerColor.CurrentColor : ColorType.Red;

        for (int i = Enemy.All.Count - 1; i >= 0; i--) Enemy.All[i].ApplyBomb(color);
        Message?.Invoke($"폭탄! {color.ToKoreanName()} 제거");
    }
}
