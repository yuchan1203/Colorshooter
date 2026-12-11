using System;
using UnityEngine;
public class HealthComponent : MonoBehaviour
{
    [SerializeField] private int _maxHealth = 1;
    private int _currentHealth;

    public int MaxHealth => _maxHealth;
    public int CurrentHealth => _currentHealth;
    public float HealthRatio => (float)_currentHealth / _maxHealth;

    public bool HasShield { get; set; }

    public event Action<int> OnDamaged;
    public event Action OnDeath;
    public event Action OnShieldBroken;

    private void Awake()
    {
        _currentHealth = _maxHealth;
    }

    // 최대 체력을 바꾸고 가득 채운다(판을 불러올 때 최대 체력 업그레이드, GameDesign 8.10).
    public void SetMaxHealth(int maxHealth)
    {
        _maxHealth = Mathf.Max(1, maxHealth);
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

    // 실제로 회복된 양을 돌려준다.
    public int Heal(int amount)
    {
        if (_currentHealth <= 0) return 0;

        int before = _currentHealth;
        _currentHealth = Mathf.Min(_currentHealth + amount, _maxHealth);
        return _currentHealth - before;
    }
}
