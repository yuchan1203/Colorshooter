using System;

// 골드 지갑. 들어오는 곳: 플레이·클리어·별(스테이지 정산), 퀘스트·업적 보상. 쓰는 곳: 업그레이드(UpgradeShop.TryBuy). 업그레이드 환불은 쓴 골드가 돌아오는 것이라 획득으로 세지 않는다.
public static class CurrencyWallet
{
    // (현재 골드, 변화량)
    public static event Action<int, int> Changed;

    public static int Gold => MetaProfile.Data.Gold;
    public static int TotalEarned => MetaProfile.Data.GoldEarnedTotal;

    public static void Add(int amount, bool save = true)
    {
        if (amount <= 0) return;

        ProfileData data = MetaProfile.Data;
        data.Gold = SafeAdd(data.Gold, amount);
        data.GoldEarnedTotal = SafeAdd(data.GoldEarnedTotal, amount);
        if (save) MetaProfile.Save();

        Changed?.Invoke(data.Gold, amount);
    }

    // save가 false면 저장은 호출한 쪽이 한다(비용이 0이어도 저장해야 하는 구매 등).
    public static bool TrySpend(int amount, bool save = true)
    {
        if (amount <= 0) return true;

        ProfileData data = MetaProfile.Data;
        if (data.Gold < amount) return false;

        data.Gold -= amount;
        if (save) MetaProfile.Save();
        Changed?.Invoke(data.Gold, -amount);
        return true;
    }

    // 쓴 골드를 돌려준다. 되풀이해도 통계가 부풀지 않게 누적 획득 골드는 올리지 않는다.
    public static void Refund(int amount, bool save = true)
    {
        if (amount <= 0) return;

        ProfileData data = MetaProfile.Data;
        data.Gold = SafeAdd(data.Gold, amount);
        if (save) MetaProfile.Save();

        Changed?.Invoke(data.Gold, amount);
    }

    internal static void NotifyReset()
    {
        Changed?.Invoke(Gold, 0);
    }

    private static int SafeAdd(int a, int b)
    {
        long sum = (long)a + b;
        return sum > int.MaxValue ? int.MaxValue : (int)sum;
    }
}
