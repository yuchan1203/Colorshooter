using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerEffects : MonoBehaviour
{
    private sealed class TimedEffect
    {
        public readonly string EndMessage;
        public readonly Action OnEnd;
        public float Remaining;
        public ItemType Source;   // 남은 시간을 정한 아이템(HUD 효과 칩 그림)

        public TimedEffect(string endMessage, Action onEnd = null)
        {
            EndMessage = endMessage;
            OnEnd = onEnd;
        }

        public bool Active => Remaining > 0f;
    }

    // 효과의 시간·수·감속 배속은 ItemConfig(아이템 줄의 효과)에 있다.
    private static PlayerEffects _current;

    private const float TickFrom = 1.5f;   // 끝나기 이만큼 전부터 0.5초마다 틱 소리

    // 시간 효과는 효과마다 하나다. 같은 효과를 주는 아이템(스펀지·대왕 스펀지·프리즘의 안전 효과 등)이 나눠 쓴다(GameDesign 6.2).
    private readonly TimedEffect _safeZone = new TimedEffect("안전 효과 끝");
    private readonly TimedEffect _spread = new TimedEffect("세 갈래 끝");
    private readonly TimedEffect _slow = new TimedEffect("감속 효과 끝", () => GameClock.SlowScale = 1f);
    private readonly TimedEffect _magnet = new TimedEffect("자석 효과 끝");
    private readonly TimedEffect _compass = new TimedEffect("나침반 효과 끝");
    private readonly TimedEffect _bulletSpeed = new TimedEffect("빠른 탄 끝");
    private readonly TimedEffect _moveSpeed = new TimedEffect("빠른 이동 끝");
    private TimedEffect[] _timedEffects;

    private HealthComponent _health;
    private int _wildCharges;
    private ItemType _wildSource;
    // 합성탄을 허용하는 남은 공격 횟수. 노랑·자홍·청록까지(색연필)와 흰색까지(무지개 붓)를 따로 센다(GameDesign 6.2).
    private int _mixCharges;
    private int _mixWhiteCharges;
    private ItemType _mixSource;
    private float _durationMultiplier = 1f;

    public static bool SafeZoneActive => _current != null && _current._safeZone.Active;
    public static bool SpreadActive => _current != null && _current._spread.Active;
    public static int WildCharges => _current != null ? _current._wildCharges : 0;
    public static bool MagnetActive => _current != null && _current._magnet.Active;
    public static bool CompassActive => _current != null && _current._compass.Active;
    public static int MixCharges => _current != null ? _current._mixCharges + _current._mixWhiteCharges : 0;
    public static bool MixActive => MixCharges > 0;

    // 아이템 끌림 범위 배수(자석 효과 중). 나침반은 배수가 아니라 스테이지 전체라 CompassActive로 따로 본다.
    public static float AttractMultiplier => MagnetActive ? ItemConfig.Instance.MagnetScale : 1f;

    // 탄 속도와 이동 속도에 곱할 배수
    public static float BulletSpeedMultiplier => _current != null && _current._bulletSpeed.Active ? ItemConfig.Instance.BulletSpeedScale : 1f;
    public static float MoveSpeedMultiplier => _current != null && _current._moveSpeed.Active ? ItemConfig.Instance.MoveSpeedScale : 1f;

    // 이 색을 합성탄으로 쏠 수 있는가: 2차색은 색연필·무지개 붓, 흰색은 무지개 붓만(GameDesign 6.2).
    public static bool CanMix(ColorType color)
    {
        if (_current == null) return false;
        int bits = color.BitCount();
        if (bits == 2) return _current._mixCharges + _current._mixWhiteCharges > 0;
        return bits == 3 && _current._mixWhiteCharges > 0;
    }

    public float SafeZoneRemaining => _safeZone.Remaining;
    public float SlowRemaining => _slow.Remaining;
    public float SpreadRemaining => _spread.Remaining;
    public float MagnetRemaining => _magnet.Remaining;
    public float CompassRemaining => _compass.Remaining;
    public float BulletSpeedRemaining => _bulletSpeed.Remaining;
    public float MoveSpeedRemaining => _moveSpeed.Remaining;
    public bool HasShield => _health != null && _health.HasShield;

    // 효과 칩에 보일 아이템: 시간 효과는 남은 시간을 정한 아이템, 지우개 탄은 마지막으로 발수를 더한 아이템(GameDesign 7장 효과 칩).
    public ItemType SourceOf(ItemEffectKind kind)
    {
        switch (kind)
        {
            case ItemEffectKind.Safe: return _safeZone.Source;
            case ItemEffectKind.Spread: return _spread.Source;
            case ItemEffectKind.Slow: return _slow.Source;
            case ItemEffectKind.Wild: return _wildSource;
            case ItemEffectKind.Magnet: return _magnet.Source;
            case ItemEffectKind.MagnetAll: return _compass.Source;
            case ItemEffectKind.BulletSpeed: return _bulletSpeed.Source;
            case ItemEffectKind.MoveSpeed: return _moveSpeed.Source;
            case ItemEffectKind.Mix: return _mixSource;
            default: return (ItemType)(-1);
        }
    }

    public event Action<string> Message;

    // 아이템 지속 시간 업그레이드(GameDesign 8.10): 안전·감속·세 갈래 효과에 곱한다.
    public void SetDurationMultiplier(float multiplier) => _durationMultiplier = Mathf.Max(0f, multiplier);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _current = null;

    private void Awake()
    {
        _health = GetComponent<HealthComponent>();
        _timedEffects = new[] { _safeZone, _spread, _slow, _magnet, _compass, _bulletSpeed, _moveSpeed };
    }

    private void OnEnable()
    {
        _current = this;
    }

    private void OnDisable()
    {
        foreach (TimedEffect effect in _timedEffects) effect.Remaining = 0f;
        _wildCharges = 0;
        _mixCharges = 0;
        _mixWhiteCharges = 0;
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

    // 공격 한 번(세 갈래의 추가 탄은 세지 않는다)을 센다. 합성탄 허용 횟수가 하나 줄고, 다 쓰면 알린다.
    // 2차색 이하는 색연필 횟수부터 쓰고(무지개 붓의 흰색 허용을 아낀다), 흰색은 무지개 붓 횟수만 쓴다.
    public static void NotifyAttack(ColorType color)
    {
        if (_current != null) _current.CountAttack(color);
    }

    private void CountAttack(ColorType color)
    {
        if (_mixCharges + _mixWhiteCharges <= 0) return;

        bool useWhite = color.BitCount() >= 3 || _mixCharges <= 0;
        if (useWhite) _mixWhiteCharges--;
        else _mixCharges--;
        if (_mixCharges + _mixWhiteCharges > 0) return;

        Juice.Sfx(SfxId.EffectEnd);
        Message?.Invoke("합성탄 끝");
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

    // 아이템 줄(ItemConfig)의 효과를 차례로 적용한다. 아이템이 아니라 효과 종류로 나뉘므로,
    // 기존 효과의 조합인 새 아이템은 여기를 고치지 않아도 된다. 정의가 없는(없앤) 아이템은 무시한다.
    public void Apply(ItemType type)
    {
        ItemDefinition item = type.Definition();
        if (item == null) return;

        Juice.ItemPickup(type, transform.position);

        // 알림은 이름(영웅이면 등급 머리말)이고, 효과가 결과를 알려야 하면 그 문구로 바꾼다(GameDesign 6.2 먹기).
        string message = ItemConfig.Instance.PickupLabel(item);
        foreach (ItemEffect effect in item.Effects)
        {
            if (effect == null) continue;
            string result = ApplyEffect(item, effect);
            if (result != null) message = result;
        }
        Message?.Invoke(message);
    }

    // 효과별 동작(GameDesign 6.2 효과 세부). 알림을 바꿀 때만 문구를 돌려준다.
    private string ApplyEffect(ItemDefinition item, ItemEffect effect)
    {
        switch (effect.Kind)
        {
            case ItemEffectKind.RemoveColors:
                return RemoveColors(item, effect.Amount);
            case ItemEffectKind.Safe:
                Extend(_safeZone, item.Type, effect.Duration);
                return null;
            case ItemEffectKind.Spread:
                Extend(_spread, item.Type, effect.Duration);
                return null;
            case ItemEffectKind.Slow:
                Extend(_slow, item.Type, effect.Duration);
                GameClock.SlowScale = ItemConfig.Instance.SlowScale;
                return null;
            case ItemEffectKind.Shield:
                if (_health == null) return null;
                if (_health.HasShield) return "이미 들고 있어요";
                _health.HasShield = true;
                return null;
            case ItemEffectKind.Heal:
                return _health != null && _health.Heal(effect.Amount) > 0 ? null : "체력이 가득해요";
            case ItemEffectKind.MaxHealth:
                return _health != null && _health.GrowMaxHealth(effect.Amount, ItemConfig.Instance.MaxHealthLimit) ? null : "체력이 가득해요";
            case ItemEffectKind.Wild:
                _wildCharges += effect.Amount;
                _wildSource = item.Type;
                return null;
            case ItemEffectKind.Magnet:
                Extend(_magnet, item.Type, effect.Duration);
                return null;
            case ItemEffectKind.MagnetAll:
                Extend(_compass, item.Type, effect.Duration);
                return null;
            case ItemEffectKind.BulletSpeed:
                Extend(_bulletSpeed, item.Type, effect.Duration);
                return null;
            case ItemEffectKind.MoveSpeed:
                Extend(_moveSpeed, item.Type, effect.Duration);
                return null;
            case ItemEffectKind.Mix:
                _mixCharges += effect.Amount;
                _mixSource = item.Type;
                return null;
            case ItemEffectKind.MixWhite:
                _mixWhiteCharges += effect.Amount;
                _mixSource = item.Type;
                return null;
            default:
                return null;
        }
    }

    // 남은 시간이 긴 쪽을 따르고, 새 아이템이 시간을 늘렸을 때만 칩 그림을 그 아이템으로 바꾼다.
    private void Extend(TimedEffect effect, ItemType source, float duration)
    {
        float next = ItemEffectRules.Extend(effect.Remaining, duration * _durationMultiplier);
        if (next > effect.Remaining || !effect.Active) effect.Source = source;
        effect.Remaining = next;
    }

    // 화면의 적에게 있는 원색 중 amount가지를 골라 모든 적에서 지운다.
    private string RemoveColors(ItemDefinition item, int amount)
    {
        List<ColorType> present = new List<ColorType>();
        foreach (Enemy enemy in EnemyRegistry.All) present.Add(enemy.CurrentColor);
        List<ColorType> colors = ItemEffectRules.PickColors(present, amount, n => UnityEngine.Random.Range(0, n));

        ColorType mask = ColorType.None;
        foreach (ColorType color in colors) mask |= color;
        for (int i = EnemyRegistry.All.Count - 1; i >= 0; i--) EnemyRegistry.All[i].ApplyBomb(mask);
        return $"{item.Name}! {ItemEffectRules.ColorNames(colors)} 제거";
    }
}
