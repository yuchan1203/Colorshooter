using UnityEngine;
// 총알 이동 스크립트 
public class BulletMove : MonoBehaviour
{
    [SerializeField] private float _bulletSpeed = 15f;
    private void Update()
    {
        transform.Translate(Vector2.up * (_bulletSpeed * Time.deltaTime));
    }
}