using UnityEngine;
using UnityEngine.InputSystem;

// WASD 이동 (프로토타입). 모바일 조이스틱은 이후 단계에서 다시 연결한다.
public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private float _maxX = 3f;
    [SerializeField] private float _minX = -3f;
    [SerializeField] private float _maxY = 0f;
    [SerializeField] private float _minY = -6f;

    private Vector2 ReadMoveInput()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return Vector2.zero;

        Vector2 input = Vector2.zero;
        if (keyboard.wKey.isPressed) input.y += 1f;
        if (keyboard.sKey.isPressed) input.y -= 1f;
        if (keyboard.dKey.isPressed) input.x += 1f;
        if (keyboard.aKey.isPressed) input.x -= 1f;

        return Vector2.ClampMagnitude(input, 1f);
    }

    private void Move(Vector2 moveInput)
    {
        transform.Translate(moveInput * (_moveSpeed * Time.deltaTime), Space.World);

        float clampedX = Mathf.Clamp(transform.position.x, _minX, _maxX);
        float clampedY = Mathf.Clamp(transform.position.y, _minY, _maxY);

        transform.position = new Vector2(clampedX, clampedY);
    }

    private void Update()
    {
        Move(ReadMoveInput());
    }
}
