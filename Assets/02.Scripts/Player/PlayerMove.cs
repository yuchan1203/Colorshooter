using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private Joystick _joystick;
    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private float _maxX = 3f;
    [SerializeField] private float _minX = -3f;
    [SerializeField] private float _maxY = 0f;
    [SerializeField] private float _minY = -6f;
    private Vector2 _moveInput;

    private void Move()
    {
        Vector2 movement = new Vector2(_moveInput.x, _moveInput.y);
        transform.Translate(movement * (_moveSpeed * Time.deltaTime), Space.World);

        float clampedX = Mathf.Clamp(transform.position.x, _minX, _maxX);
        float clampedY = Mathf.Clamp(transform.position.y, _minY, _maxY);
        
        transform.position = new Vector2(clampedX, clampedY);
    }

    private void Update()
    {
        if (_joystick != null)
        {
            _moveInput = _joystick.Direction;
        }

        Move();
    }
}