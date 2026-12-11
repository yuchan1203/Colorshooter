using UnityEngine;

// 떠 있는 조이스틱 계산(GameDesign 4장). 누른 자리가 중심이고, 손가락을 중심에서 민 거리를 반지름으로 나눈 기울기(길이 0~1)를 낸다.
// 중심 근처(무시 범위)는 0이고, 가장자리에서 1, 그 밖으로 더 밀어도 1이다. 좌표는 화면 픽셀이다.
public class VirtualStick
{
    public float Radius = 130f;
    public float DeadZone = 0.12f;   // 반지름에 대한 비율

    public bool Active { get; private set; }
    public Vector2 Center { get; private set; }
    public Vector2 Finger { get; private set; }

    // 손잡이 자리(중심 기준, 픽셀). 가장자리 밖으로 밀어도 반지름까지만.
    public Vector2 KnobOffset => Active ? Vector2.ClampMagnitude(Finger - Center, Radius) : Vector2.zero;

    public Vector2 Tilt => Active ? TiltOf(Finger - Center, Radius, DeadZone) : Vector2.zero;

    public void Press(Vector2 position)
    {
        Active = true;
        Center = position;
        Finger = position;
    }

    public void Drag(Vector2 position)
    {
        if (Active) Finger = position;
    }

    public void Release() => Active = false;

    public static Vector2 TiltOf(Vector2 offset, float radius, float deadZone)
    {
        if (radius <= 0f) return Vector2.zero;
        float length = offset.magnitude / radius;
        if (length <= deadZone || length <= 0f) return Vector2.zero;

        float strength = Mathf.Clamp01((length - deadZone) / Mathf.Max(0.0001f, 1f - deadZone));
        return offset.normalized * strength;
    }
}
