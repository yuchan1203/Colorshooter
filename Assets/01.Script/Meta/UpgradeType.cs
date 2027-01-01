// 업그레이드 항목(GameDesign 8.10). 저장에 숫자로 남으므로 새 값은 맨 뒤에만 더하고, 없앤 값도 지우지 않는다.
public enum UpgradeType
{
    DropChance = 0,
    MaxHealth = 1,
    MoveSpeed = 2,
    AttractRange = 3,
    ItemDuration = 4,
    StartShield = 5,
    StartSupply = 6,
    BulletSpeed = 7,
}
