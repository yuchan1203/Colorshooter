// 적 종류. EnemySpawner의 스폰 테이블 인덱스와 같은 순서를 유지한다.
// 새 종류는 반드시 맨 뒤에 추가한다. (기존 값이 바뀌면 저장된 스테이지 데이터가 어긋난다)
public enum EnemyKind
{
    Normal = 0,    // 직선 하강
    ZigZag = 1,    // 좌우로 튕기며 하강
    Elite = 2,     // 크고 느린 엘리트 (주로 흰색)
    Shooter = 3,   // 멈춰서 색 탄을 쏘는 적
    Absorber = 4,  // 틀린 색을 흡수하는 적 (프리팹은 웨이브의 PrefabOverride로 지정)
    Boss = 5,      // 보스 (프리팹은 웨이브의 PrefabOverride로 지정)
    Splitter = 6,  // 처치하면 구성 원색으로 쪼개지는 적 (PrefabOverride)
    Chameleon = 7, // 몇 초마다 색이 순환하는 적 (PrefabOverride)
    Medic = 8,     // 주변 적의 색을 다시 채워주는 적 (PrefabOverride)
    Diver = 9,     // 예고선을 보여준 뒤 플레이어를 향해 돌진하는 적 (PrefabOverride)
    Twin = 10      // 선으로 이어진 쌍둥이. 한쪽이 맞으면 같은 탄이 다른 쪽에도 적용 (PrefabOverride, 편대로만 스폰)
}
