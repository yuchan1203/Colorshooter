using UnityEngine;

// 아래로 내려오면서 좌우 벽에 튕기며 움직이는 적
public class ZigZagEnemy : Enemy
{
    [SerializeField] private float _horizontalSpeed = 1.5f;
    [SerializeField] private float _edgeX = 2f;

    private float _direction;

    protected override void Awake()
    {
        base.Awake();
        _direction = Random.value < 0.5f ? -1f : 1f;
    }

    protected override void Move()
    {
        float multiplier = SpeedMultiplier;
        Vector3 position = transform.position;

        position.y -= _moveSpeed * multiplier * Time.deltaTime;
        position.x += _direction * _horizontalSpeed * multiplier * Time.deltaTime;

        if (position.x > _edgeX)
        {
            position.x = _edgeX;
            _direction = -1f;
        }
        else if (position.x < -_edgeX)
        {
            position.x = -_edgeX;
            _direction = 1f;
        }

        transform.position = position;
    }
}
