using System;
using System.Collections.Generic;

// 업그레이드 레벨 읽기와 구매, 전체 환불(GameDesign 8.10). 레벨은 메타 프로필에 저장되어 진행 초기화 때 골드와 함께 지워진다.
public static class UpgradeShop
{
    // (항목, 새 레벨). 진행 초기화와 전체 환불 때는 항목마다 0으로 알린다.
    public static event Action<UpgradeType, int> Changed;

    public static int Level(UpgradeType type)
    {
        UpgradeRecord record = Find(type);
        return record != null ? record.Level : 0;
    }

    // 지금 레벨의 효과 값. 정의가 없으면 0.
    public static float Value(UpgradeType type)
    {
        UpgradeDefinition definition = UpgradeConfig.Instance.Get(type);
        return definition != null ? definition.ValueAt(Level(type)) : 0f;
    }

    public static bool IsVisible(UpgradeType type)
    {
        UpgradeDefinition definition = UpgradeConfig.Instance.Get(type);
        return definition != null && definition.IsVisible(CampaignProgress.ClearedCount);
    }

    public static bool CanBuy(UpgradeType type)
    {
        UpgradeDefinition definition = UpgradeConfig.Instance.Get(type);
        return definition != null && definition.CanBuy(Level(type), CurrencyWallet.Gold, CampaignProgress.ClearedCount);
    }

    // 확인 없이 바로 산다. 골드와 새 레벨을 한 번에 저장한다(비용이 0이어도 레벨은 저장한다).
    public static bool TryBuy(UpgradeType type)
    {
        if (!CanBuy(type)) return false;

        UpgradeDefinition definition = UpgradeConfig.Instance.Get(type);
        UpgradeRecord record = Find(type);
        if (record == null)
        {
            record = new UpgradeRecord { Type = (int)type };
            MetaProfile.Data.Upgrades.Add(record);
        }

        int cost = definition.CostAt(record.Level);
        record.Level++;
        if (!CurrencyWallet.TrySpend(cost, save: false))
        {
            record.Level--;
            return false;
        }

        MetaProfile.Save();

        Changed?.Invoke(type, record.Level);
        return true;
    }

    // 지금 레벨까지 올리는 데 쓴 골드의 합(전체 환불 금액)
    public static int RefundAmount
    {
        get
        {
            int sum = 0;
            foreach (UpgradeDefinition definition in UpgradeConfig.Instance.Items) sum += definition.TotalCost(Level(definition.Type));
            return sum;
        }
    }

    // 모든 업그레이드를 LV.0으로 되돌리고 쓴 골드를 모두 돌려준다. 레벨과 골드를 한 번에 저장한다.
    public static bool TryRefundAll()
    {
        int amount = RefundAmount;
        if (amount <= 0) return false;

        foreach (UpgradeDefinition definition in UpgradeConfig.Instance.Items)
        {
            UpgradeRecord record = Find(definition.Type);
            if (record != null) record.Level = 0;
        }
        CurrencyWallet.Refund(amount, save: false);
        MetaProfile.Save();

        NotifyReset();
        return true;
    }

    internal static void NotifyReset()
    {
        foreach (UpgradeType type in Enum.GetValues(typeof(UpgradeType))) Changed?.Invoke(type, 0);
    }

    private static UpgradeRecord Find(UpgradeType type)
    {
        List<UpgradeRecord> records = MetaProfile.Data.Upgrades;
        foreach (UpgradeRecord record in records)
        {
            if (record.Type == (int)type) return record;
        }
        return null;
    }
}
