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
