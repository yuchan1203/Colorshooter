using UnityEngine;
public class Player : MonoBehaviour
{
    private HealthComponent _healthComponent;
    private void Awake()
    {
        _healthComponent = GetComponent<HealthComponent>();
    }
    private void OnEnable()
    {
        if (_healthComponent != null)
        {
            _healthComponent.OnDamaged += HandleDamaged;
            _healthComponent.OnDeath += HandleDied;
        }
    }
    private void OnDisable()
    {
        if (_healthComponent != null)
        {
            _healthComponent.OnDamaged -= HandleDamaged;
            _healthComponent.OnDeath -= HandleDied;
        }
    }
    private void HandleDamaged(int damageAmount)
    {
        Debug.Log($"[Player] {damageAmount} 데미지를 입었습니다!");
    }
    private void HandleDied()
    {
        Debug.Log("[Player] 플레이어가 사망했습니다!");
    }
}