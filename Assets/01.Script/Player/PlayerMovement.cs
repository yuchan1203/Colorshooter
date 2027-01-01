using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// 키보드 WASD 이동과 조이스틱 이동(GameDesign 4장). 화면 왼쪽 절반 아무 곳이나 누르면 그 자리에 떠 있는 조이스틱이 생기고,
// 민 방향과 기울기만큼 움직인다. 두 입력은 더한 뒤 최고 속도(_moveSpeed × 이동 속도 업그레이드)를 넘지 않게 자른다.
// 왼손으로 스틱을 밀고 오른손으로 발사 버튼을 누른다. 오른쪽 절반이나 UI(버튼) 위에서 시작한 누름은 쓰지 않는다.
// 이동 범위는 게임 영역 전체다: 좌우는 늘 보이는 폭(PlayfieldCamera.MinWidth) 안, 위아래는 y −5~5에서 몸·대포가 나가지 않는 데까지.
// 마우스로 눌러도 같다(에디터에서 터치 대신 시험할 때). 스틱 그림은 JoystickView가 그린다.
public class PlayerMovement : MonoBehaviour
{
    private const int NoPointer = int.MinValue;
    private const int MousePointer = -1;

    [SerializeField] private float _moveSpeed = 2f;
    [Tooltip("몸 가운데에서 몸 옆 끝까지(유닛). 좌우 이동 범위를 이만큼 줄인다")]
    [SerializeField] private float _sideMargin = 0.45f;
    [Tooltip("자리에서 대포 끝까지(유닛). 위 이동 범위를 이만큼 줄인다")]
    [SerializeField] private float _topMargin = 1.2f;
    [Tooltip("자리에서 발끝까지(유닛). 아래 이동 범위를 이만큼 줄인다")]
    [SerializeField] private float _bottomMargin = 0.65f;
    [Tooltip("조이스틱 반지름 / 화면 짧은 변. 1080 가로에서 0.12면 약 130px")]
    [SerializeField, Range(0.04f, 0.3f)] private float _stickRadius = 0.12f;
    [Tooltip("중심 근처에서 움직이지 않는 범위 / 반지름")]
    [SerializeField, Range(0f, 0.5f)] private float _stickDeadZone = 0.12f;

    private readonly List<RaycastResult> _hits = new List<RaycastResult>();
    private readonly VirtualStick _stick = new VirtualStick();
    private int _stickPointer = NoPointer;
    private float _speedMultiplier = 1f;

    public VirtualStick Stick => _stick;
    public float MaxSpeed => _moveSpeed * _speedMultiplier * PlayerEffects.MoveSpeedMultiplier;

    // 이동 속도 업그레이드(GameDesign 8.10). 1이면 기본 속도.
    public void SetSpeedMultiplier(float multiplier) => _speedMultiplier = Mathf.Max(0f, multiplier);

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

    // 스틱을 누른 손가락 하나만 따라간다.
    private void ReadStick()
    {
        _stick.Radius = _stickRadius * Mathf.Min(Screen.width, Screen.height);
        _stick.DeadZone = _stickDeadZone;
        bool tracked = false;

        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            foreach (var touch in touchscreen.touches)
            {
                int id = touch.touchId.ReadValue();
                if (Track(id, touch.press.isPressed, touch.press.wasPressedThisFrame, touch.position.ReadValue())) tracked = true;
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse != null && !tracked)
        {
            Track(MousePointer, mouse.leftButton.isPressed, mouse.leftButton.wasPressedThisFrame, mouse.position.ReadValue());
        }
    }

    // 스틱을 만들거나 이어 간다. 이 포인터를 따라가고 있으면 true.
    private bool Track(int id, bool pressed, bool began, Vector2 position)
    {
        if (_stickPointer == NoPointer)
        {
            if (!began || !pressed || position.x >= Screen.width * 0.5f || IsOverUi(position)) return false;
            _stickPointer = id;
            _stick.Press(position);
            return true;
        }

        if (id != _stickPointer) return false;
        if (!pressed)
        {
            ReleaseStick();
            return false;
        }

        _stick.Drag(position);
        return true;
    }

    private void ReleaseStick()
    {
        _stickPointer = NoPointer;
        _stick.Release();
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

        float maxX = PlayfieldCamera.FieldHalfWidth - _sideMargin;
        float clampedX = Mathf.Clamp(transform.position.x, -maxX, maxX);
        float clampedY = Mathf.Clamp(transform.position.y, PlayfieldCamera.FieldBottom + _bottomMargin, PlayfieldCamera.FieldTop - _topMargin);

        transform.position = new Vector2(clampedX, clampedY);
    }

    // 꺼지면(달려 들어오기·끝 전환) 스틱을 놓는다. 다시 켜졌을 때 누르고 있던 손가락은 새로 눌러야 한다.
    private void OnDisable() => ReleaseStick();

    private void Update()
    {
        ReadStick();
        // 일시정지 중에는 움직이지 않는다(스틱은 계속 따라가 재개하면 그대로 이어진다).
        if (Time.timeScale <= 0f) return;

        Vector2 input = Vector2.ClampMagnitude(ReadMoveInput() + _stick.Tilt, 1f);
        Move(input * (MaxSpeed * Time.deltaTime));
    }
}
