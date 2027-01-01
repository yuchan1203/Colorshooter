using System;
using System.Collections.Generic;
using UnityEngine;

// 아이템 효과 종류. 코드는 아이템이 아니라 효과 종류로 나뉜다. 데이터에 숫자로 저장되므로 새 값은 맨 뒤에만 더한다.
public enum ItemEffectKind
{
    RemoveColors,   // 화면의 모든 적에서 원색 Amount개를 지운다
    Safe,           // Duration초 동안 안전 효과(틀린 색 무효)
    Spread,         // Duration초 동안 세 갈래 발사
    Slow,           // Duration초 동안 감속 효과(ItemConfig.SlowScale)
    Shield,         // 방어막(이미 있으면 더 생기지 않는다)
    Heal,           // HP Amount 회복(최대 체력까지)
    MaxHealth,      // 그 판의 최대 체력 +Amount, 늘어난 칸도 채운다(ItemConfig.MaxHealthLimit까지)
    Wild,           // 다음 Amount발이 색과 무관하게 적의 색을 모두 지운다
    Magnet,         // Duration초 동안 아이템 끌림 범위를 ItemConfig.MagnetScale배로 늘린다
    MagnetAll,      // Duration초 동안 스테이지 전체의 아이템을 끌어온다
    BulletSpeed,    // Duration초 동안 탄 속도를 ItemConfig.BulletSpeedScale배로 높인다
    MoveSpeed,      // Duration초 동안 이동 속도를 ItemConfig.MoveSpeedScale배로 높인다
    Mix,            // 다음 Amount번의 공격에서 2차색(노랑·자홍·청록) 합성탄을 허용한다
    MixWhite        // 다음 Amount번의 공격에서 흰색까지 합성탄을 허용한다
}

// 아이템 효과 하나. 쓰지 않는 칸(지속 효과의 Amount 등)은 비워 둔다.
[Serializable]
public class ItemEffect
{
    public ItemEffectKind Kind;
    [Tooltip("지울 색 수, 회복량, 늘릴 최대 체력, 지우개 탄 발수, 합성탄을 허용할 공격 횟수")]
    public int Amount;
    [Tooltip("지속 효과(안전·세 갈래·감속·끌림·탄 속도·이동 속도)의 초. 아이템 지속 시간 업그레이드를 곱한다")]
    public float Duration;

    public ItemEffect(ItemEffectKind kind, int amount = 0, float duration = 0f)
    {
        Kind = kind;
        Amount = amount;
        Duration = duration;
    }

    public bool IsTimed => Kind == ItemEffectKind.Safe || Kind == ItemEffectKind.Spread || Kind == ItemEffectKind.Slow
                           || Kind == ItemEffectKind.Magnet || Kind == ItemEffectKind.MagnetAll
                           || Kind == ItemEffectKind.BulletSpeed || Kind == ItemEffectKind.MoveSpeed;
}

// 아이템 한 줄(GameDesign 6.2). ItemConfig의 아이템 목록에 둔다. 줄을 지우면 그 아이템은 없앤 것으로 본다.
[Serializable]
public class ItemDefinition
{
    [Tooltip("ItemType 값. 데이터에 숫자로 저장되므로 새 아이템은 ItemType 맨 뒤에 값을 더한다")]
    [SerializeField] private ItemType _type;
    [SerializeField] private string _name;
    [Tooltip("ItemConfig 등급 목록의 Id")]
    [SerializeField] private string _grade;
    [Tooltip("짝인 기본 등급 아이템. 기본 등급 아이템은 자기 자신")]
    [SerializeField] private ItemType _base;
    [Tooltip("소개 요소(GameDesign 5.4, Docs/Stages.md의 이름 목록). 기본 등급만 적고 다른 등급은 짝을 따른다")]
    [SerializeField] private string _element;
    [SerializeField] private List<ItemEffect> _effects = new List<ItemEffect>();
    [Tooltip("먹을 때 연출 색. 적(R/G/B 계열)과 헷갈리지 않도록 원색이 아닌 색을 쓴다")]
    [SerializeField] private Color _color = Color.gray;
    [SerializeField] private SfxId _pickupSfx = SfxId.ItemPickup;
    [TextArea(2, 4)]
    [SerializeField] private string _description;

    public ItemDefinition(ItemType type, string name, string grade, ItemType baseType, string element,
        Color color, SfxId pickupSfx, string description, params ItemEffect[] effects)
    {
        _type = type;
        _name = name;
        _grade = grade;
        _base = baseType;
        _element = element;
        _color = color;
        _pickupSfx = pickupSfx;
        _description = description;
        _effects = new List<ItemEffect>(effects);
    }

    public ItemType Type => _type;
    public string Name => _name;
    public string Grade => _grade;
    public ItemType Base => _base;
    public string Element => _element;
    public IReadOnlyList<ItemEffect> Effects => _effects;
    public Color Color => _color;
    public SfxId PickupSfx => _pickupSfx;
    public string Description => _description;

    public bool Has(ItemEffectKind kind) => Find(kind) != null;

    public ItemEffect Find(ItemEffectKind kind)
    {
        foreach (ItemEffect effect in _effects)
        {
            if (effect != null && effect.Kind == kind) return effect;
        }
        return null;
    }
}
