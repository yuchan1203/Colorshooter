using System;
using UnityEngine;
using Random = UnityEngine.Random;

// 규칙에 따라 적을 스폰하는 스크립트 
public class EnemySpawner : MonoBehaviour
{
    [SerializeField] private float _respawnTime = 1.0f;
    [SerializeField] private float _maxPositionX = 2.0f;
    [SerializeField] private Transform _playerTransform;
    [SerializeField] private GameObject[] _spawnTable;
    
    // 난이도 설정 (1~3)
    [Range(1, 3)] [SerializeField] private int _difficulty = 1;

    private float _respawnTimer = 0f;

    public void Start()
    {
        _difficulty = MainSceneUI.SelectedDifficulty;
    }

    private void CoolDownTimer()
    {
        if (_respawnTimer > 0) _respawnTimer -= Time.deltaTime;
    }

    private void Spawn()
    {
        GameObject selectedPrefab = _spawnTable[0];
        if (selectedPrefab != null)
        {
            float randomX = Random.Range(-_maxPositionX, _maxPositionX);
            Vector2 spawnPosition = new Vector2(randomX, transform.position.y);
            GameObject enemyObj = Instantiate(selectedPrefab, spawnPosition, Quaternion.identity);

            // 난이도 + 1 범위 내에서 랜덤 ColorType 선택 (Random.Range 정수형은 max 미포함이므로 _difficulty + 1 사용)
            int maxColorIndex = Mathf.Clamp(_difficulty + 1, 1, 4);
            ColorType randomColor = (ColorType)Random.Range(0, maxColorIndex);

            if (enemyObj.TryGetComponent<Enemy>(out var enemy))
            {
                // 플레이어 Transform과 랜덤 지정된 색상을 함께 전달
                enemy.Init(_playerTransform, randomColor);
            }
        }
        _respawnTimer = _respawnTime;
    }

    private void Update()
    {
        if (_respawnTimer <= 0)
        {
            Spawn();
        }
        else
        {
            CoolDownTimer();
        }
    }
}