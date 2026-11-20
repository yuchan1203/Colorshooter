using UnityEngine;
using Random = UnityEngine.Random;

public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private float _maxPositionX = 2.0f;
    [SerializeField] private Transform _playerTransform;

    // EnemyKind 순서대로 등록한다.
    [SerializeField] private GameObject[] _spawnTable;

    public float MaxPositionX => _maxPositionX;

    public Enemy Spawn(EnemyKind kind, ColorType color, HitMode hitMode, float speedMultiplier = 1f, GameObject prefabOverride = null)
    {
        return SpawnAt(kind, color, hitMode, speedMultiplier, Random.Range(-_maxPositionX, _maxPositionX), 0f, prefabOverride);
    }

    public Enemy SpawnAt(EnemyKind kind, ColorType color, HitMode hitMode, float speedMultiplier, float x, float yOffset, GameObject prefabOverride = null)
    {
        // 웨이브의 PrefabOverride가 있으면 스폰 테이블보다 우선한다.
        GameObject prefab = prefabOverride != null ? prefabOverride : GetPrefab(kind);
        if (prefab == null) return null;

        Vector2 spawnPosition = new Vector2(x, transform.position.y + yOffset);
        GameObject enemyObj = Instantiate(prefab, spawnPosition, Quaternion.identity);

        if (!enemyObj.TryGetComponent<Enemy>(out var enemy)) return null;

        enemy.SpeedMultiplier = speedMultiplier;
        enemy.Init(_playerTransform, color, hitMode);
        return enemy;
    }

    public Enemy SpawnWorld(EnemyKind kind, ColorType color, HitMode hitMode, float speedMultiplier, Vector2 position, GameObject prefabOverride = null)
    {
        GameObject prefab = prefabOverride != null ? prefabOverride : GetPrefab(kind);
        if (prefab == null) return null;

        GameObject enemyObj = Instantiate(prefab, position, Quaternion.identity);
        if (!enemyObj.TryGetComponent<Enemy>(out var enemy)) return null;

        enemy.SpeedMultiplier = speedMultiplier;
        enemy.Init(_playerTransform, color, hitMode);
        return enemy;
    }

    private GameObject GetPrefab(EnemyKind kind)
    {
        if (_spawnTable == null || _spawnTable.Length == 0) return null;

        int index = (int)kind;
        if (index < _spawnTable.Length && _spawnTable[index] != null) return _spawnTable[index];

        Debug.LogWarning($"[EnemySpawner] {kind} 프리팹이 등록되어 있지 않아 기본 적으로 대체합니다.");
        return _spawnTable[0];
    }
}
