using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 키보드 WASD 이동과 화면 끌기 이동. 게임 영역 아무 곳이나 누르고 끌면 끈 만큼 플레이어가 움직인다(상대 끌기).
// 한 손가락으로 끌고 다른 손가락으로 조작 띠 버튼을 누를 수 있다. UI(버튼, 조작 띠) 위에서 시작한 누름은 끌기로 쓰지 않는다.
// 마우스로 끌어도 같다(에디터에서 터치 대신 시험할 때).
public class PlayerMovement : MonoBehaviour
{
    private const int NoPointer = int.MinValue;
    private const int MousePointer = -1;

    [SerializeField] private float _moveSpeed = 5f;
    [SerializeField] private float _maxX = 3f;
    [SerializeField] private float _minX = -3f;
    [SerializeField] private float _maxY = 0f;
    [SerializeField] private float _minY = -6f;
    [SerializeField] private float _dragSensitivity = 1f;

    private readonly List<RaycastResult> _hits = new List<RaycastResult>();
    private int _dragPointer = NoPointer;
    private Vector2 _dragLast;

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

    // 이번 프레임에 끈 거리(화면 픽셀). 끄는 손가락 하나만 따라간다.
    private Vector2 ReadDragPixels()
    {
        Vector2 delta = Vector2.zero;
        bool tracked = false;

        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            foreach (var touch in touchscreen.touches)
            {
                int id = touch.touchId.ReadValue();
                Vector2 position = touch.position.ReadValue();
                bool pressed = touch.press.isPressed;
                if (Track(id, pressed, touch.press.wasPressedThisFrame, position, ref delta)) tracked = true;
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && !tracked)
        {
            Track(MousePointer, mouse.leftButton.isPressed, mouse.leftButton.wasPressedThisFrame,
                mouse.position.ReadValue(), ref delta);
        }
        return delta;
    }

    // 끌기를 시작하거나 이어 간다. 이 포인터를 따라가고 있으면 true.
    private bool Track(int id, bool pressed, bool began, Vector2 position, ref Vector2 delta)
    {
        if (_dragPointer == NoPointer)
        {
            if (!began || !pressed || IsOverUi(position)) return false;
            _dragPointer = id;
            _dragLast = position;
            return true;
        }

        if (id != _dragPointer) return false;
        if (!pressed)
        {
            _dragPointer = NoPointer;
            return false;
        }

        delta += position - _dragLast;
        _dragLast = position;
        return true;
    }

    private bool IsOverUi(Vector2 position)
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        PointerEventData data = new PointerEventData(eventSystem) { position = position };
        _hits.Clear();
        eventSystem.RaycastAll(data, _hits);
        return _hits.Count > 0;
    }

    private void Move(Vector2 worldDelta)
    {
        transform.Translate(worldDelta, Space.World);

        float clampedX = Mathf.Clamp(transform.position.x, _minX, _maxX);
        float clampedY = Mathf.Clamp(transform.position.y, _minY, _maxY);

        transform.position = new Vector2(clampedX, clampedY);
    }

    private void Update()
    {
        Vector2 dragPixels = ReadDragPixels();
        // 일시정지 중에는 움직이지 않는다(끌기 기준점은 계속 따라가 재개할 때 튀지 않게 한다).
        if (Time.timeScale <= 0f) return;

        Vector2 worldDelta = ReadMoveInput() * (_moveSpeed * Time.deltaTime);
        Camera camera = Camera.main;
        if (dragPixels != Vector2.zero && camera != null && camera.orthographic && Screen.height > 0)
        {
            float unitsPerPixel = camera.orthographicSize * 2f / Screen.height;
            worldDelta += dragPixels * (unitsPerPixel * _dragSensitivity);
        }
        Move(worldDelta);
    }
}
