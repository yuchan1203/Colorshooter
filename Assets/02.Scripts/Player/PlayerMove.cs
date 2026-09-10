using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private float _maxX = 3f;
    [SerializeField] private float _minX = -3f;
    [SerializeField] private float _maxY = 0f;
    [SerializeField] private float _minY = -6f;
    private Vector2 _moveInput;

    // Player Input 컴포넌트의 OnMove 이벤트와 연결
    public void OnMove(InputValue value)
    {
        _moveInput = value.Get<Vector2>();
    }

    private void Move()
    {
        // 1. 이동 처리
        Vector2 movement = new Vector2(_moveInput.x, _moveInput.y);
        transform.Translate(movement * (_moveSpeed * Time.deltaTime), Space.World);

        // 2. 이동 범위 제한 (Mathf.Clamp 활용)
        float clampedX = Mathf.Clamp(transform.position.x, _minX, _maxX);
        float clampedY = Mathf.Clamp(transform.position.y, _minY, _maxY);
        
        transform.position = new Vector2(clampedX, clampedY);
    }

    private void Update()
    {
        Move();
    }
}