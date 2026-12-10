// EnemySpawner 스폰 테이블과 순서가 같다. 스테이지 데이터와 종류별 처치 수 저장(배열 순서)이 어긋나지 않도록 새 값은 맨 뒤에 추가한다.
public enum EnemyKind
{
    Normal = 0,
    ZigZag = 1,
    Elite = 2,
    Shooter = 3,
    // Absorber부터는 웨이브의 PrefabOverride로 프리팹을 지정한다.
    Absorber = 4,
    Boss = 5,
    Splitter = 6,
    Chameleon = 7,
    Medic = 8,
    Diver = 9,
    Twin = 10
}
