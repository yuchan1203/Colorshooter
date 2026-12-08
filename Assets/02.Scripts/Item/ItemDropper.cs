using UnityEngine;

public class ItemDropper : MonoBehaviour
{
    [SerializeField] private GameObject _itemPrefab;

    private float _dropChance;
    private ItemType[] _pool;

    public void Configure(float dropChance, ItemType[] pool)
    {
        _dropChance = dropChance;
        _pool = pool;
    }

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
        if (enemy.KilledByItem) return;
        if (_pool == null || _pool.Length == 0 || _dropChance <= 0f) return;
        if (Random.value >= _dropChance) return;

        ItemType type = _pool[Random.Range(0, _pool.Length)];
        // 처치 자리 조금 아래를 땅으로 보고, 아이템은 거기서 위로 톡 튀었다가 떨어진다.
        Spawn(type, (Vector2)enemy.transform.position + Vector2.down * DropBelow, false);
    }

    private const float DropBelow = 0.4f;

    // fromSky: 보급품. 그 자리에 그림자가 먼저 생기고 하늘에서 떨어진다.
    public ItemPickup Spawn(ItemType type, Vector2 position, bool fromSky)
    {
        if (_itemPrefab == null) return null;

        GameObject obj = Instantiate(_itemPrefab, position, Quaternion.identity);
        if (!obj.TryGetComponent<ItemPickup>(out var pickup)) return null;

        pickup.Init(type, fromSky);
        return pickup;
    }
}
