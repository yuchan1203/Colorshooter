using System;
using UnityEngine;

// 아이템 등급 한 줄(GameDesign 6.2 등급). ItemConfig의 등급 목록에 두고, 목록에 줄을 더하거나 지워 등급을 늘리고 줄인다.
[Serializable]
public class ItemGradeDefinition
{
    [Tooltip("아이템 줄이 가리키는 키. 바꾸면 그 등급의 아이템 줄도 함께 고친다")]
    [SerializeField] private string _id;
    [SerializeField] private string _name;
    [Tooltip("바닥 아이템·HUD 효과 칩·도감 그림의 윤곽과 도감 등급 판의 색")]
    [SerializeField] private Color _color = Color.white;
    [Tooltip("바닥 아이템·HUD 효과 칩·도감 그림 둘레에 깜빡이는 반짝임 수(0이면 없음)")]
    [Range(0, 3)] [SerializeField] private int _sparkles;
    [Tooltip("드롭 목록에서 고른 기본 등급 아이템이 이 등급의 짝으로 바뀔 확률(0~1). 기본 등급은 0")]
    [Range(0f, 1f)] [SerializeField] private float _upgradeChance;
    [Tooltip("아이템 도감에서 처음 먹은 페이지의 보상 골드")]
    [SerializeField] private int _codexReward = 100;
    [Tooltip("먹을 때 알림 앞에 붙이는 말(예: 영웅!). 비우면 이름만 보인다")]
    [SerializeField] private string _pickupPrefix;

    public ItemGradeDefinition(string id, string name, Color color, float upgradeChance, int codexReward, string pickupPrefix)
    {
        _id = id;
        _name = name;
        _color = color;
        _upgradeChance = upgradeChance;
        _codexReward = codexReward;
        _pickupPrefix = pickupPrefix;
    }

    public string Id => _id;
    public string Name => _name;
    public Color Color => _color;
    public int Sparkles => _sparkles;
    public float UpgradeChance => _upgradeChance;
    public int CodexReward => _codexReward;
    public string PickupPrefix => _pickupPrefix;
}
