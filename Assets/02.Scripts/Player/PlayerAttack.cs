using UnityEngine;

public class PlayerAttack : MonoBehaviour
{
    [SerializeField] private Transform _firePoint;
    [SerializeField] private GameObject _bulletPrefab;
    [SerializeField] private PlayerColor _playerColor;
    [SerializeField] private float _coolDownTime = 0.1f;
    private float _coolDown = 0;

    private void CoolDownTimer()
    {
        if (_coolDown > 0) _coolDown -= Time.deltaTime;
    }

    private void Fire()
    {
        if (_coolDown <= 0)
        {
            GameObject bulletObj = Instantiate(_bulletPrefab, transform.position, Quaternion.identity);
            Bullet bullet = bulletObj.GetComponent<Bullet>();
            bullet.Init(_playerColor.CurrentColor);
            //Instantiate(_bulletPrefab, _firePoint.position, Quaternion.identity);
            _coolDown = _coolDownTime;
        }
    }

    private void Update()
    {
        CoolDownTimer();
        Fire();
    }

}