// 보스 10종(GameDesign 6.1.1). 스테이지 시트 보스 시트의 '보스 종류'. 데이터에 숫자로 저장되므로 새 값은 맨 뒤에만 더한다.
public enum BossType
{
    BigSlime = 0, Beach = 1, BigShooter = 2, Meadow = 3, BigOnion = 4,
    Hill = 5, BigTeleport = 6, Night = 7, BigCaterpillar = 8, Rainbow = 9
}

public static class BossTypeExtensions
{
    // 중간 보스(대왕 ○○ 슬라임)는 5·15·25·35·45번, 나머지 다섯은 막 보스다(GameDesign 5.4).
    public static bool IsMiddle(this BossType type)
    {
        return type == BossType.BigSlime || type == BossType.BigShooter || type == BossType.BigOnion
            || type == BossType.BigTeleport || type == BossType.BigCaterpillar;
    }
}
