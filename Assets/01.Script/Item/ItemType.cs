using UnityEngine;

// 아이템 종류(GameDesign 6.2). 이름·등급·짝·효과 같은 정의는 ItemConfig에 있고, 여기는 데이터에 저장되는 번호표만 둔다.
// 스테이지 데이터의 ItemPool·SupplyItems가 숫자로 저장되므로 새 아이템은 반드시 맨 뒤에 추가하고, 없앤 아이템도 값은 남긴다
// (ItemConfig에서 줄을 지우면 없앤 것으로 본다). 2026-12-16 개편 전의 값들은 이름만 바꿔 이어 쓴다(괄호 안이 개편 전 이름).
public enum ItemType
{
    WaterBalloon,   // 물풍선 (프리즘 폭탄)
    Sponge,         // 스펀지 (안전 구역)
    PotLid,         // 냄비 뚜껑 (방어막)
    Bandage,        // 반창고 (하트)
    Pierce,         // 없앰(관통탄). 뒤 값들의 숫자를 지키려고 남겨 둔다
    Hourglass,      // 모래시계 (감속)
    Eraser,         // 지우개 (필살탄)
    Prism,          // 프리즘 (분광)
    WaterBucket,    // 물 양동이
    BigSponge,      // 대왕 스펀지
    FirstAidKit,    // 구급상자
    CorrectionTape, // 수정 테이프
    PocketWatch,    // 회중시계
    Magnet,         // 자석
    Spring,         // 스프링
    Sneakers,       // 운동화
    ColorPencil,    // 색연필
    Compass,        // 나침반
    Clockwork,      // 태엽
    RocketShoes,    // 로켓 신발
    RainbowBrush    // 무지개 붓
}

// ItemConfig를 거쳐 읽는 짧은 도우미. 정의가 없는(없앤) 종류는 이름 "?", 회색, 기본 등급이 아닌 것으로 본다.
public static class ItemTypeExtensions
{
    public static ItemDefinition Definition(this ItemType type) => ItemConfig.Instance.Find(type);

    // 아이템 이름. 획득 알림, 안내 카드, 스테이지 시트, 도감에 쓴다(바닥의 아이템 그림에는 글자가 없다).
    public static string ToLabel(this ItemType type) => type.Definition()?.Name ?? "?";

    // 아이템을 먹을 때 연출 색
    public static Color ToColor(this ItemType type) => type.Definition()?.Color ?? Color.gray;

    // 짝인 기본 등급 아이템. 정의가 없으면 자기 자신.
    public static ItemType BaseItem(this ItemType type) => type.Definition()?.Base ?? type;

    public static bool IsBaseGrade(this ItemType type) => ItemConfig.Instance.IsBaseGrade(type.Definition());

    // 등급 줄. 정의가 없으면 null
    public static ItemGradeDefinition Grade(this ItemType type)
    {
        ItemDefinition item = type.Definition();
        return item != null ? ItemConfig.Instance.FindGrade(item.Grade) : null;
    }

    public static bool Has(this ItemType type, ItemEffectKind kind) => type.Definition()?.Has(kind) ?? false;

    // 없앤 값(관통탄, ItemConfig에서 지운 줄)은 이름 표·시트·도감에서 뺀다.
    public static bool IsRetired(this ItemType type) => type.Definition() == null;
}
