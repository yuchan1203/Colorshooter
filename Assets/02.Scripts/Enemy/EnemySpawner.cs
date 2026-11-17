using UnityEngine;
using Random = UnityEngine.Random;

// 규칙에 따라 적을 스폰하는 스크립트 (2단계에서 StageConfig 기반으로 교체 예정)
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private float _respawnTime = 1.0f;
    [SerializeField] private float _maxPositionX = 2.0f;
    [SerializeField] private Transform _playerTransform;
    [SerializeField] private GameObject[] _spawnTable;

    [Header("Stage Rule")]
    [SerializeField] private HitMode _hitMode = HitMode.Toggle;
    [SerializeField] private ColorType[] _spawnColors =
    {
        ColorType.Red, ColorType.Green, ColorType.Blue,
        ColorType.Yellow, ColorType.Magenta, ColorType.Cyan
    };

    private float _respawnTimer = 0f;

    private void Spawn()
    {
        _respawnTimer = _respawnTime;

        if (_spawnTable == null || _spawnTable.Length == 0 || _spawnTable[0] == null) return;
        if (_spawnColors == null || _spawnColors.Length == 0) return;

        float randomX = Random.Range(-_maxPositionX, _maxPositionX);
        Vector2 spawnPosition = new Vector2(randomX, transform.position.y);
        GameObject enemyObj = Instantiate(_spawnTable[0], spawnPosition, Quaternion.identity);

        ColorType color = _spawnColors[Random.Range(0, _spawnColors.Length)];
        if (enemyObj.TryGetComponent<Enemy>(out var enemy))
        {
            enemy.Init(_playerTransform, color, _hitMode);
        }
    }

    private void Update()
    {
        _respawnTimer -= Time.deltaTime;
        if (_respawnTimer <= 0f)
        {
            Spawn();
        }
    }
}
