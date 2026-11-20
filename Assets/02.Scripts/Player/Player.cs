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
            _healthComponent.OnShieldBroken += HandleShieldBroken;
        }
    }
    private void OnDisable()
    {
        if (_healthComponent != null)
        {
            _healthComponent.OnDamaged -= HandleDamaged;
            _healthComponent.OnDeath -= HandleDied;
            _healthComponent.OnShieldBroken -= HandleShieldBroken;
        }
    }
    private void HandleDamaged(int damageAmount)
    {
        Debug.Log($"[Player] {damageAmount} 데미지를 입었습니다!");
        ComboTracker.Break();
        Juice.PlayerHit(transform.position);
    }
    private void HandleDied()
    {
        Debug.Log("[Player] 플레이어가 사망했습니다!");
        ComboTracker.Break();
        Juice.PlayerDeath(transform.position);
    }
    private void HandleShieldBroken()
    {
        Juice.ShieldBreak(transform.position);
    }
}