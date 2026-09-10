using UnityEngine;

public class BulletMove : MonoBehaviour
{
    [SerializeField] private float _bulletSpeed = 15f;
    private void Update()
    {
        transform.Translate(Vector2.up * (_bulletSpeed * Time.deltaTime));
    }
}