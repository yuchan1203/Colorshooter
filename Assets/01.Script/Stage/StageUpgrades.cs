using UnityEngine;

// 업그레이드 효과를 판에 적용한다(GameDesign 8.10). 효과는 판이 시작할 때 정해지고 판 도중에는 바뀌지 않는다.
// 판을 불러올 때(StageManager.Awake) 능력치를, 플레이가 시작될 때(인트로가 끝날 때) 드롭 설정·시작 방어막·시작 보급을 적용한다.
public static class StageUpgrades
{
    // 최대 체력·이동 속도·탄 속도·아이템 지속 시간. 체력은 최대 체력으로 가득 채운다(5.1).
    public static void ApplyStats(GameObject player)
    {
        if (player == null) return;

        if (player.TryGetComponent(out HealthComponent health))
        {
            health.SetMaxHealth(Mathf.RoundToInt(UpgradeShop.Value(UpgradeType.MaxHealth)));
        }
        if (player.TryGetComponent(out PlayerMovement movement))
        {
            movement.SetSpeedMultiplier(1f + UpgradeShop.Value(UpgradeType.MoveSpeed));
        }
        if (player.TryGetComponent(out PlayerAttack attack))
        {
            attack.SetBulletSpeedMultiplier(1f + UpgradeShop.Value(UpgradeType.BulletSpeed));
        }
        if (player.TryGetComponent(out PlayerEffects effects))
        {
            effects.SetDurationMultiplier(1f + UpgradeShop.Value(UpgradeType.ItemDuration));
        }
    }

    // supplyLimitX: 시작 보급이 떨어질 수 있는 가로 범위(웨이브 보급과 같게 스폰 폭의 0.8).
    public static void ApplyOnPlay(HealthComponent health, ItemDropper dropper, ItemType[] pool, float supplyLimitX)
    {
        if (dropper != null)
        {
            dropper.Configure(UpgradeShop.Value(UpgradeType.DropChance), pool, UpgradeShop.Value(UpgradeType.AttractRange));
        }

        if (health != null && IsOn(UpgradeType.StartShield)) health.HasShield = true;

        // 드롭 목록이 없는 스테이지(1~5번)에서는 보급하지 않는다. 목록의 중복이 가중치다.
        if (dropper != null && pool != null && pool.Length > 0 && IsOn(UpgradeType.StartSupply))
        {
            ItemType type = pool[Random.Range(0, pool.Length)];
            dropper.SpawnRolled(type, ItemDropper.SupplyGround(Random.Range(-supplyLimitX, supplyLimitX)), true);
        }
    }

    private static bool IsOn(UpgradeType type) => UpgradeShop.Value(type) >= 0.5f;
}
