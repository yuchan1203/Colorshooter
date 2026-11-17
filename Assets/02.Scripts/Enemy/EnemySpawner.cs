using UnityEngine;
using Random = UnityEngine.Random;

// 적을 한 마리 스폰하는 역할만 담당한다. 언제/무엇을 스폰할지는 StageManager가 결정한다.
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private float _maxPositionX = 2.0f;
    [SerializeField] private Transform _playerTransform;
    [SerializeField] private GameObject[] _spawnTable;

    public Enemy Spawn(ColorType color, HitMode hitMode, float speedMultiplier = 1f)
    {
        if (_spawnTable == null || _spawnTable.Length == 0 || _spawnTable[0] == null) return null;

        float randomX = Random.Range(-_maxPositionX, _maxPositionX);
        Vector2 spawnPosition = new Vector2(randomX, transform.position.y);
        GameObject enemyObj = Instantiate(_spawnTable[0], spawnPosition, Quaternion.identity);

        if (!enemyObj.TryGetComponent<Enemy>(out var enemy)) return null;

        enemy.SpeedMultiplier = speedMultiplier;
        enemy.Init(_playerTransform, color, hitMode);
        return enemy;
    }
}
