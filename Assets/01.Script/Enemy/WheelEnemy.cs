using UnityEngine;

// 바퀴 슬라임: 일반 적처럼 곧장 내려오고, 바퀴 부품이 내려오는 속도만큼 굴러 돈다(GameDesign 6.1).
public class WheelEnemy : NormalEnemy
{
    private const float WheelRadius = 0.17f;

    private Transform _wheel;

    protected override void Move()
    {
        base.Move();
        if (_wheel == null)
        {
            SpriteRenderer part = Look != null ? Look.Part("Wheel") : null;
            if (part == null) return;
            _wheel = part.transform;
        }
        float distance = _moveSpeed * SpeedMultiplier * Dt;
        _wheel.Rotate(0f, 0f, distance / (WheelRadius * transform.lossyScale.x) * Mathf.Rad2Deg);
    }
}
