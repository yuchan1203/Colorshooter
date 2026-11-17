using UnityEngine;
using Random = UnityEngine.Random;

// 적을 스폰하는 역할만 담당한다. 언제/무엇을 스폰할지는 StageManager가 결정한다.
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private float _maxPositionX = 2.0f;
    [SerializeField] private Transform _playerTransform;

    // EnemyKind 순서대로 프리팹을 등록한다: [Normal, ZigZag, Elite]
    [SerializeField] private GameObject[] _spawnTable;

    public float MaxPositionX => _maxPositionX;

    // 무작위 x 위치에 한 마리 스폰
    public Enemy Spawn(EnemyKind kind, ColorType color, HitMode hitMode, float speedMultiplier = 1f, GameObject prefabOverride = null)
    {
        return SpawnAt(kind, color, hitMode, speedMultiplier, Random.Range(-_maxPositionX, _maxPositionX), 0f, prefabOverride);
    }

    // 지정한 x 위치, 스포너 높이에서 yOffset만큼 위에 스폰 (편대용)
    public Enemy SpawnAt(EnemyKind kind, ColorType color, HitMode hitMode, float speedMultiplier, float x, float yOffset, GameObject prefabOverride = null)
    {
        // 웨이브가 프리팹을 직접 지정하면(흡수형, 보스) 스폰 테이블 대신 그것을 쓴다.
        GameObject prefab = prefabOverride != null ? prefabOverride : GetPrefab(kind);
        if (prefab == null) return null;

        Vector2 spawnPosition = new Vector2(x, transform.position.y + yOffset);
        GameObject enemyObj = Instantiate(prefab, spawnPosition, Quaternion.identity);

        if (!enemyObj.TryGetComponent<Enemy>(out var enemy)) return null;

        enemy.SpeedMultiplier = speedMultiplier;
        enemy.Init(_playerTransform, color, hitMode);
        return enemy;
    }

    // 월드 좌표를 직접 지정해 스폰 (분열형의 자식 등)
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
