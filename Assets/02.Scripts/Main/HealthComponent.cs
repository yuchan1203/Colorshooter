using System;
using UnityEngine;
// 체력이 있는 오브젝트의 피격과 회복 및 체력 관리 스크립트
public class HealthComponent : MonoBehaviour
{
    [SerializeField] private int _maxHealth = 1;
    private int _currentHealth;

    public int MaxHealth => _maxHealth;
    public int CurrentHealth => _currentHealth;
    public float HealthRatio => (float)_currentHealth / _maxHealth;

    // 방어막: 켜져 있으면 다음 피격 1회를 무효화하고 꺼진다.
    public bool HasShield { get; set; }

    public event Action<int> OnDamaged;
    public event Action OnDeath;
    public event Action OnShieldBroken;

    private void Awake()
    {
        _currentHealth = _maxHealth;
    }

    public void TakeDamage(int damage)
    {
        if (_currentHealth <= 0) return;

        if (HasShield)
        {
            HasShield = false;
            OnShieldBroken?.Invoke();
            return;
        }

        _currentHealth -= damage;
        if (_currentHealth <= 0)
        {
            _currentHealth = 0;
            OnDeath?.Invoke();
        }
        else
        {
            OnDamaged?.Invoke(damage);
        }
    }

    // 체력을 회복하고, 실제로 회복된 양을 돌려준다. (최대 체력까지만)
    public int Heal(int amount)
    {
        if (_currentHealth <= 0) return 0;

        int before = _currentHealth;
        _currentHealth = Mathf.Min(_currentHealth + amount, _maxHealth);
        return _currentHealth - before;
    }
}
