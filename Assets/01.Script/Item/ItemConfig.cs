using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

// 아이템과 등급의 정의(GameDesign 6.2). 03.Data/ItemConfig 한 곳에서 고치고 GameAssets에 연결한다.
// 아이템을 더하려면 ItemType 맨 뒤에 값을 하나 더하고 아이템 목록에 줄을 더한다(기존 효과의 조합이면 코드는 그것뿐이다).
// 아이템을 빼려면 줄을 지운다(ItemType 값은 남긴다). 등급은 등급 목록의 줄로 더하고 뺀다. 첫 줄이 기본 등급이다.
// 규칙은 Errors()가 검사하고 ItemConfigTests가 부른다.
[CreateAssetMenu(menuName = "ColorShooter/Item Config", fileName = "ItemConfig")]
public class ItemConfig : ScriptableObject
{
    [Tooltip("첫 줄이 기본 등급(스테이지 시트의 드롭 목록에 적는 등급)이다. 승급 굴림은 뒤 등급부터 차례로 본다")]
    [SerializeField] private List<ItemGradeDefinition> _grades = new List<ItemGradeDefinition>();
    [Tooltip("목록 순서가 아이템 도감 페이지 순서다")]
    [SerializeField] private List<ItemDefinition> _items = new List<ItemDefinition>();
    [Tooltip("감속 효과 중 적과 적 탄, 레이저의 배속")]
    [SerializeField] private float _slowScale = 0.5f;
    [Tooltip("최대 체력 효과로 늘릴 수 있는 한계")]
    [SerializeField] private int _maxHealthLimit = 6;
    [Tooltip("자석 효과 중 아이템 끌림 범위 배수(끌림 거리 업그레이드에 곱한다)")]
    [SerializeField] private float _magnetScale = 2.5f;
    [Tooltip("나침반 효과 중 아이템이 플레이어에게 끌려오는 속도(유닛/초)")]
    [SerializeField] private float _compassPull = 3.4f;
    [Tooltip("탄 속도 효과 중 탄 속도 배수(탄 속도 업그레이드에 곱한다)")]
    [FormerlySerializedAs("_fireRateScale")]
    [SerializeField] private float _bulletSpeedScale = 1.5f;
    [Tooltip("이동 속도 효과 중 이동 속도 배수(이동 속도 업그레이드에 곱한다)")]
    [SerializeField] private float _moveSpeedScale = 1.4f;

    private static ItemConfig _empty;

    // 도메인 리로드가 꺼져 있어 플레이를 다시 시작할 때 캐시를 지운다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _empty = null;

    // 연결이 빠지면 빈 설정(아이템 없음)을 돌려준다. 연결은 AssetIntegrityTests가 확인한다.
    public static ItemConfig Instance
    {
        get
        {
            ItemConfig linked = GameAssets.Items;
            if (linked != null) return linked;
            if (_empty == null)
            {
                _empty = CreateInstance<ItemConfig>();
                _empty.hideFlags = HideFlags.HideAndDontSave;
            }
            return _empty;
        }
    }

    public IReadOnlyList<ItemGradeDefinition> Grades => _grades;
    public IReadOnlyList<ItemDefinition> Items => _items;
    public float SlowScale => _slowScale;
    public int MaxHealthLimit => _maxHealthLimit;
    public float MagnetScale => _magnetScale;
    public float CompassPull => _compassPull;
    public float BulletSpeedScale => _bulletSpeedScale;
    public float MoveSpeedScale => _moveSpeedScale;
    public ItemGradeDefinition BaseGrade => _grades.Count > 0 ? _grades[0] : null;

    public ItemDefinition Find(ItemType type)
    {
        foreach (ItemDefinition item in _items)
        {
            if (item != null && item.Type == type) return item;
        }
        return null;
    }

    public ItemGradeDefinition FindGrade(string id)
    {
        foreach (ItemGradeDefinition grade in _grades)
        {
            if (grade != null && grade.Id == id) return grade;
        }
        return null;
    }

    public bool IsBaseGrade(ItemDefinition item) => item != null && BaseGrade != null && item.Grade == BaseGrade.Id;

    // 기본 등급 아이템 baseType의 짝 중 grade 등급인 것(목록 순서)
    public List<ItemType> PairsOf(ItemType baseType, string grade)
    {
        List<ItemType> pairs = new List<ItemType>();
        foreach (ItemDefinition item in _items)
        {
            if (item != null && item.Base == baseType && item.Grade == grade && item.Type != baseType) pairs.Add(item.Type);
        }
        return pairs;
    }

    // 승급 굴림(GameDesign 6.2 등급): 뒤 등급부터 그 등급의 확률로 굴려 처음 걸린 등급의 짝이 된다(짝이 여럿이면 고르게).
    // 짝이 없는 등급은 굴리지 않는다. random01은 0 이상 1 미만의 값을 돌려준다(시험에서 바꿔 끼운다).
    public ItemType Roll(ItemType picked, Func<float> random01)
    {
        for (int g = _grades.Count - 1; g >= 1; g--)
        {
            List<ItemType> pairs = PairsOf(picked, _grades[g].Id);
            if (pairs.Count == 0) continue;
            if (random01() >= _grades[g].UpgradeChance) continue;
            int index = Mathf.Min(pairs.Count - 1, (int)(random01() * pairs.Count));
            return pairs[index];
        }
        return picked;
    }

    // 먹을 때 알림의 이름 부분(등급 머리말 + 이름). 예: "스펀지!", "영웅! 프리즘"
    public string PickupLabel(ItemDefinition item)
    {
        ItemGradeDefinition grade = FindGrade(item.Grade);
        return grade == null || string.IsNullOrEmpty(grade.PickupPrefix) ? $"{item.Name}!" : $"{grade.PickupPrefix} {item.Name}";
    }

    // 이 효과를 가진 첫 기본 등급 아이템의 연출 색(방어막이 깨질 때 등). 없으면 회색.
    public Color ColorOf(ItemEffectKind kind)
    {
        foreach (ItemDefinition item in _items)
        {
            if (item != null && IsBaseGrade(item) && item.Has(kind)) return item.Color;
        }
        return Color.gray;
    }

    // 정의 규칙 검사. 비어 있으면 문제없다.
    public List<string> Errors()
    {
        List<string> errors = new List<string>();
        if (_grades.Count == 0) errors.Add("등급이 하나도 없습니다.");
        if (_magnetScale < 1f) errors.Add("자석 배수는 1 이상이어야 합니다.");
        if (_compassPull <= 0f) errors.Add("나침반 끌림 속도는 0보다 커야 합니다.");
        if (_bulletSpeedScale < 1f) errors.Add("탄 속도 배수는 1 이상이어야 합니다.");
        if (_moveSpeedScale < 1f) errors.Add("이동 속도 배수는 1 이상이어야 합니다.");

        HashSet<string> gradeIds = new HashSet<string>();
        for (int i = 0; i < _grades.Count; i++)
        {
            ItemGradeDefinition grade = _grades[i];
            string where = $"등급 {i + 1}번 줄";
            if (grade == null) { errors.Add($"{where}이 비었습니다."); continue; }
            if (string.IsNullOrWhiteSpace(grade.Id)) errors.Add($"{where}: Id가 비었습니다.");
            else if (!gradeIds.Add(grade.Id)) errors.Add($"{where}: Id '{grade.Id}'가 겹칩니다.");
            if (string.IsNullOrWhiteSpace(grade.Name)) errors.Add($"{where}: 이름이 비었습니다.");
            if (i == 0 && grade.UpgradeChance > 0f) errors.Add($"{where}: 기본 등급은 승급 확률이 0이어야 합니다.");
            if (grade.CodexReward < 0) errors.Add($"{where}: 도감 보상이 음수입니다.");
        }

        HashSet<ItemType> types = new HashSet<ItemType>();
        HashSet<string> names = new HashSet<string>();
        for (int i = 0; i < _items.Count; i++)
        {
            ItemDefinition item = _items[i];
            string where = $"아이템 {i + 1}번 줄";
            if (item == null) { errors.Add($"{where}이 비었습니다."); continue; }
            where = $"{where}({item.Type})";
            if (item.Type == ItemType.Pierce) errors.Add($"{where}: 없앤 값(관통탄)은 쓰지 않습니다.");
            if (!types.Add(item.Type)) errors.Add($"{where}: 같은 종류가 두 번 있습니다.");
            if (string.IsNullOrWhiteSpace(item.Name)) errors.Add($"{where}: 이름이 비었습니다.");
            else if (!names.Add(item.Name)) errors.Add($"{where}: 이름 '{item.Name}'이 겹칩니다.");
            if (string.IsNullOrWhiteSpace(item.Description)) errors.Add($"{where}: 도감 설명이 비었습니다.");
            if (FindGrade(item.Grade) == null) errors.Add($"{where}: 등급 '{item.Grade}'가 등급 목록에 없습니다.");

            if (IsBaseGrade(item))
            {
                if (item.Base != item.Type) errors.Add($"{where}: 기본 등급 아이템의 짝은 자기 자신이어야 합니다.");
                if (string.IsNullOrWhiteSpace(item.Element)) errors.Add($"{where}: 기본 등급 아이템은 소개 요소가 있어야 합니다.");
            }
            else
            {
                ItemDefinition pair = Find(item.Base);
                if (pair == null || !IsBaseGrade(pair)) errors.Add($"{where}: 짝 '{item.Base}'가 기본 등급 아이템이 아닙니다.");
            }

            if (item.Effects.Count == 0) errors.Add($"{where}: 효과가 없습니다.");
            foreach (ItemEffect effect in item.Effects)
            {
                if (effect == null) { errors.Add($"{where}: 빈 효과가 있습니다."); continue; }
                if (effect.IsTimed && effect.Duration <= 0f) errors.Add($"{where}: {effect.Kind} 효과의 시간이 0 이하입니다.");
                if (!effect.IsTimed && effect.Kind != ItemEffectKind.Shield && effect.Amount <= 0)
                    errors.Add($"{where}: {effect.Kind} 효과의 수가 0 이하입니다.");
            }
        }
        return errors;
    }
}
