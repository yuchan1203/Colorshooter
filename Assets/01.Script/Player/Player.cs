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
        ComboTracker.Break();
        Juice.PlayerHit(transform.position);
    }
    private void HandleDied()
    {
        ComboTracker.Break();
        Juice.PlayerDeath(transform.position);
    }
    private void HandleShieldBroken()
    {
        Juice.ShieldBreak(transform.position);
    }
}