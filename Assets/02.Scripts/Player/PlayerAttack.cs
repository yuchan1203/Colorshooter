using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [SerializeField] private Transform _firePoint;
    [SerializeField] private GameObject _bulletPrefab;

    private float _coolDownTime = 0.1f;
    private float _coolDown = 0;

    private void CoolDownTimer()
    {
        if (_coolDown > 0) _coolDown -= Time.deltaTime;
    }

    private void Fire()
    {
        if (_coolDown <= 0)
        {
            Instantiate(_bulletPrefab, _firePoint.position, Quaternion.identity);
            _coolDown = _coolDownTime;
        }
    }

    private void Update()
    {
        CoolDownTimer();
        Fire();
    }

}