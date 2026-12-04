using UnityEngine;

public class ZigZagEnemy : Enemy
{
    [SerializeField] private float _horizontalSpeed = 1.5f;
    [SerializeField] private float _edgeX = 2f;

    private const float TiltAngle = 13f;

    private float _direction;
    private float _tilt;

    protected override void Awake()
    {
        base.Awake();
        _direction = Random.value < 0.5f ? -1f : 1f;
    }

    protected override void Move()
    {
        float multiplier = SpeedMultiplier;
        Vector3 position = transform.position;

        float dt = Dt;
        position.y -= _moveSpeed * multiplier * dt;
        position.x += _direction * _horizontalSpeed * multiplier * dt;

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

        // 가는 쪽으로 기운다(꾸밈이라 실제 시간). 오른쪽으로 가면 시계 방향.
        _tilt = Mathf.MoveTowards(_tilt, -_direction * TiltAngle, 120f * Time.deltaTime);
        transform.rotation = Quaternion.Euler(0f, 0f, _tilt);
    }
}
