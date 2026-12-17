using UnityEngine;

public class ItemDropper : MonoBehaviour
{
    [SerializeField] private GameObject _itemPrefab;

    private float _dropChance;
    private ItemType[] _pool;
    private float _attractRadius = ItemPickup.DefaultAttractRadius;

    // 드롭 확률은 모든 스테이지 공통(업그레이드), 목록은 스테이지별. 끌림 거리는 이후 만드는 모든 아이템(보급 포함)에 준다.
    public void Configure(float dropChance, ItemType[] pool, float attractRadius)
    {
        _dropChance = dropChance;
        _pool = pool;
        _attractRadius = attractRadius;
    }

    // 보급품이 떨어지는 땅(게임 영역 위쪽).
    public static Vector2 SupplyGround(float x) => new Vector2(x, Random.Range(1.5f, 2.8f));

    private void OnEnable()
    {
        Enemy.Killed += HandleEnemyKilled;
    }

    private void OnDisable()
    {
        Enemy.Killed -= HandleEnemyKilled;
    }

    private void HandleEnemyKilled(Enemy enemy)
    {
        if (enemy.KilledByItem || enemy.NoDrop) return;
        if (_pool == null || _pool.Length == 0 || _dropChance <= 0f) return;
        if (Random.value >= _dropChance) return;

        ItemType type = _pool[Random.Range(0, _pool.Length)];
        // 처치 자리 조금 아래를 땅으로 보고, 아이템은 거기서 위로 톡 튀었다가 떨어진다.
        SpawnRolled(type, (Vector2)enemy.transform.position + Vector2.down * DropBelow, false);
    }

    private const float DropBelow = 0.4f;

    // 승급 굴림(GameDesign 6.2 등급)을 거쳐 떨어뜨린다. 적의 드롭, 웨이브 보급, 시작 보급이 모두 이것을 쓴다.
    // 보급에 기본 등급이 아닌 아이템(영웅)을 직접 적었으면 짝이 없어 굴림 없이 그대로 떨어진다.
    public ItemPickup SpawnRolled(ItemType type, Vector2 position, bool fromSky)
    {
        return Spawn(ItemConfig.Instance.Roll(type, () => Random.value), position, fromSky);
    }

    // fromSky: 보급품. 그 자리에 그림자가 먼저 생기고 하늘에서 떨어진다.
    public ItemPickup Spawn(ItemType type, Vector2 position, bool fromSky)
    {
        if (_itemPrefab == null) return null;

        GameObject obj = Instantiate(_itemPrefab, position, Quaternion.identity);
        if (!obj.TryGetComponent<ItemPickup>(out var pickup)) return null;

        pickup.Init(type, fromSky);
        pickup.AttractRadius = _attractRadius;
        return pickup;
    }
}
