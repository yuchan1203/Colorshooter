using UnityEngine;
public class BulletMove : MonoBehaviour
{
    [SerializeField] private float _bulletSpeed = 7.5f;
    private float _multiplier = 1f;

    // 탄 속도 업그레이드와 아이템 효과(GameDesign 6.2·8.10). 쏠 때 한 번 정하고 나는 동안은 바꾸지 않는다.
    public void SetSpeedMultiplier(float multiplier) => _multiplier = Mathf.Max(0f, multiplier);

    private void Update()
    {
        transform.Translate(Vector2.up * (_bulletSpeed * _multiplier * Time.deltaTime));
    }
}