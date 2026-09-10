using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [SerializeField] private float _moveSpeed = 5f;
    private Vector2 _moveInput;

    // Player Input 컴포넌트의 OnMove 이벤트와 연결
    public void OnMove(InputValue value)
    {
        _moveInput = value.Get<Vector2>();
    }

    private void Update()
    {
        Vector3 movement = new Vector3(_moveInput.x, _moveInput.y, 0f);
        transform.Translate(movement * (_moveSpeed * Time.deltaTime), Space.World);
    }
}