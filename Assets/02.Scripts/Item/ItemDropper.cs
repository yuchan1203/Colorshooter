using UnityEngine;

// 적이 처치되면 확률로 아이템을 떨어뜨리고, 웨이브 보급 아이템도 스폰한다.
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
        // 폭탄 등 아이템으로 처치된 적은 아이템을 떨어뜨리지 않는다. (연쇄 방지)
        if (enemy.KilledByItem) return;
        if (_pool == null || _pool.Length == 0 || _dropChance <= 0f) return;
        if (Random.value >= _dropChance) return;

        ItemType type = _pool[Random.Range(0, _pool.Length)];
        Spawn(type, enemy.transform.position);
    }

    public ItemPickup Spawn(ItemType type, Vector2 position)
    {
        if (_itemPrefab == null) return null;

        GameObject obj = Instantiate(_itemPrefab, position, Quaternion.identity);
        if (!obj.TryGetComponent<ItemPickup>(out var pickup)) return null;

        pickup.Init(type);
        return pickup;
    }
}
