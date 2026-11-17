// 적 종류. EnemySpawner의 스폰 테이블 인덱스와 같은 순서를 유지한다.
public enum EnemyKind
{
    Normal = 0,   // 직선 하강
    ZigZag = 1,   // 좌우로 튕기며 하강
    Elite = 2,    // 크고 느린 엘리트 (주로 흰색)
    Shooter = 3,  // 멈춰서 색 탄을 쏘는 적
    Absorber = 4, // 틀린 색을 흡수하는 적 (프리팹은 웨이브의 PrefabOverride로 지정)
    Boss = 5      // 보스 (프리팹은 웨이브의 PrefabOverride로 지정)
}
