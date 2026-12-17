// EnemySpawner 스폰 테이블과 순서가 같다. 스테이지 데이터와 종류별 처치 수 저장(배열 순서)이 어긋나지 않도록 새 값은 맨 뒤에 추가한다.
public enum EnemyKind
{
    Normal = 0,
    ZigZag = 1,
    Elite = 2,      // 갑옷 슬라임(2026-12-17 흰색 엘리트에서 이름만 바꿈)
    Shooter = 3,
    // Absorber부터는 웨이브의 PrefabOverride로 프리팹을 지정한다.
    Absorber = 4,
    Boss = 5,
    Splitter = 6,
    Chameleon = 7,
    Medic = 8,
    Diver = 9,
    Twin = 10,
    Glutton = 11,   // 먹보: 늘 입을 벌린 흡수형(2026-12-17)
    Wheel = 12,     // 바퀴: 작고 빠르다
    Heavy = 13,     // 헤비: 크고 느리며 닿으면 2칸
    Balloon = 14,   // 풍선: 원색을 하나씩 삼키며 커진다
    Firework = 15,  // 폭죽: 처치되면 둘레 적의 색을 지운다
    Teleport = 16,  // 순간이동: 맞아 색이 줄면 다른 자리로 옮긴다
    Onion = 17,     // 양파: 겉 색을 지우면 속 색이 드러난다
    Fog = 18,       // 안개: 잠깐씩 흐려져 탄이 지나간다
    Mirror = 19,    // 거울: 틀린 색 탄을 플레이어에게 튕겨 보낸다
    Caterpillar = 20, // 애벌레: 이어진 마디 중 머리만 맞는다
    Mother = 21,    // 어미: 위에 머물며 작은 새끼를 낳는다
    Dye = 22        // 물들이기: 가까운 적에게 제 색을 더한다
}

// 적 등급(GameDesign 6.1). 종류마다 하나로 정해져 따로 저장하지 않는다.
public enum EnemyGrade
{
    Normal = 0,
    Elite = 1,
    Boss = 2
}

public static class EnemyKindExtensions
{
    // 종류의 등급. 새 종류는 여기 한 줄을 더한다(빠지면 일반이다).
    public static EnemyGrade Grade(this EnemyKind kind)
    {
        switch (kind)
        {
            case EnemyKind.Boss:
                return EnemyGrade.Boss;
            case EnemyKind.Elite:
            case EnemyKind.Shooter:
            case EnemyKind.Twin:
            case EnemyKind.Medic:
            case EnemyKind.Onion:
            case EnemyKind.Fog:
            case EnemyKind.Mirror:
            case EnemyKind.Caterpillar:
            case EnemyKind.Mother:
            case EnemyKind.Dye:
                return EnemyGrade.Elite;
            default:
                return EnemyGrade.Normal;
        }
    }
}
