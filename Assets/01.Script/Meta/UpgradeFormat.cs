// 업그레이드 팝업에 값을 보이는 형식(GameDesign 8.10 '값 표시 예').
public enum UpgradeFormat
{
    Percent = 0,       // 0.03 → 3%
    Count = 1,         // 2 → 2
    BonusPercent = 2,  // 0.2 → +20%
    Distance = 3,      // 1.3 → 1.3
    OnOff = 4,         // 0 → 없음, 1 → 있음
}
