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
    [SerializeField] private float _safeZoneDuration = 10f;
    [SerializeField] private float _pierceDuration = 8f;
    [SerializeField] private float _slowDuration = 5f;
    [SerializeField] private float _slowScale = 0.5f;
    [SerializeField] private float _spreadDuration = 8f;

    private static PlayerEffects _current;

    private readonly TimedEffect _safeZone = new TimedEffect("안전 구역 종료", () => Juice.Sfx(SfxId.ItemPickup, 0.7f, 0.7f));
    private readonly TimedEffect _pierce = new TimedEffect("관통탄 종료");
    private readonly TimedEffect _spread = new TimedEffect("분광 종료");
    private readonly TimedEffect _slow = new TimedEffect("감속 종료", () => GameClock.EnemyScale = 1f);
    private TimedEffect[] _timedEffects;

    private HealthComponent _health;
    private int _wildCharges;

    public static bool SafeZoneActive => _current != null && _current._safeZone.Active;
    public static bool PierceActive => _current != null && _current._pierce.Active;
    public static bool SpreadActive => _current != null && _current._spread.Active;
    public static int WildCharges => _current != null ? _current._wildCharges : 0;

    public float SafeZoneRemaining => _safeZone.Remaining;
    public float PierceRemaining => _pierce.Remaining;
    public float SlowRemaining => _slow.Remaining;
    public float SpreadRemaining => _spread.Remaining;
    public bool HasShield => _health != null && _health.HasShield;

    public event Action<string> Message;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _current = null;

    private void Awake()
    {
        _health = GetComponent<HealthComponent>();
        _timedEffects = new[] { _safeZone, _pierce, _spread, _slow };
    }

    private void OnEnable()
    {
        _current = this;
    }

    private void OnDisable()
    {
        foreach (TimedEffect effect in _timedEffects) effect.Remaining = 0f;
        _wildCharges = 0;
        GameClock.EnemyScale = 1f;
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

            effect.Remaining -= dt;
            if (effect.Active) continue;

            effect.Remaining = 0f;
            effect.OnEnd?.Invoke();
            Message?.Invoke(effect.EndMessage);
        }
    }

    public void Apply(ItemType type)
    {
        Juice.ItemPickup(type, transform.position);

        switch (type)
        {
            case ItemType.PrismBomb:
                UsePrismBomb();
                break;
            case ItemType.SafeZone:
                _safeZone.Remaining = _safeZoneDuration;
                Message?.Invoke($"안전 구역! {_safeZoneDuration:0}초 동안 틀린 색을 쏴도 괜찮아요");
                break;
            case ItemType.Shield:
                if (_health != null) _health.HasShield = true;
                Message?.Invoke("방어막! 다음 피격 1회를 막아요");
                break;
            case ItemType.Heart:
                int healed = _health != null ? _health.Heal(1) : 0;
                Message?.Invoke(healed > 0 ? "체력 회복!" : "체력이 이미 가득 찼어요");
                break;
            case ItemType.Pierce:
                _pierce.Remaining = _pierceDuration;
                Message?.Invoke($"관통탄! {_pierceDuration:0}초 동안 탄이 적을 뚫고 지나가요");
                break;
            case ItemType.Slow:
                _slow.Remaining = _slowDuration;
                GameClock.EnemyScale = _slowScale;
                Message?.Invoke($"감속! {_slowDuration:0}초 동안 적과 적 탄이 느려져요");
                break;
            case ItemType.Wild:
                _wildCharges++;
                Message?.Invoke("필살탄! 다음 1발은 색과 상관없이 적을 처치해요");
                break;
            case ItemType.Spread:
                _spread.Remaining = _spreadDuration;
                Message?.Invoke($"분광! {_spreadDuration:0}초 동안 3갈래로 발사해요");
                break;
        }
    }

    private void UsePrismBomb()
    {
        ColorType color = _playerColor != null ? _playerColor.CurrentColor : ColorType.Red;

        for (int i = Enemy.All.Count - 1; i >= 0; i--) Enemy.All[i].ApplyBomb(color);
        Message?.Invoke($"프리즘 폭탄! 모든 적에서 {color.ToKoreanName()} 제거");
    }
}
