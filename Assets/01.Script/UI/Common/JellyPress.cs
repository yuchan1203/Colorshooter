using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 누름 출렁임(GameDesign 7.3): 누르는 동안 판·슬라임(IJellyPressable)이 두께만큼 들어가고, 손을 떼면 가로로 퍼졌다 세로로 늘며 출렁인다.
// 판·슬라임은 이 오브젝트에서 먼저 찾고, 없으면 자식에서 찾는다(이름표와 함께 묶인 메인 화면 메뉴 버튼은 슬라임이 자식이다).
// 눌린 채 손가락이 밖으로 나가도 뗀 것으로 본다. 꺼진 버튼(Selectable)은 반응하지 않는다.
// 일시정지 중에도 움직이도록 실제 시간으로 돌고, 꺼지면 눌림·배율·글자 자리를 원래대로 돌린다.
[DisallowMultipleComponent]
public class JellyPress : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
{
    private const float PressTime = 0.06f; // 다 들어가고 다 나오는 데 걸리는 시간

    [Tooltip("손을 떼면 출렁인다. 꾹 누르고 연타하는 발사 버튼은 끈다")]
    [SerializeField] private bool _squish = true;
    [Tooltip("눌릴 때 두께만큼 함께 내려갈 글자·아이콘 묶음. 슬라임은 SlimeGraphic이 자기 Content를 옮기므로 비워 둔다")]
    [SerializeField] private RectTransform _content;

    private IJellyPressable _target;
    private bool _held;
    private int _pointerId;
    private float _pressed;          // 지금 들어간 정도(0~1)
    private float _shift;            // _content를 내려 둔 거리(px)
    private float _squishTime = -1f; // 손을 뗀 뒤 지난 시간. 출렁이는 중이 아니면 음수
    private float _squishStrength = 1f; // 출렁임 세기(1 = 손을 뗄 때와 같음)
    private float _bump;             // 코드가 눌러 둔 남은 시간(Bump)
    private float _bumpStrength;
    private Vector3 _restScale = Vector3.one;
    private bool _hasRestScale;

    public bool IsHeld => _held;

    // target에 붙이고(이미 있으면 그것의 설정만 바꾼다) 돌려준다.
    // 붙일 때의 배율을 제자리로 삼으므로 배율을 바꾸는 등장 연출을 시작하기 전에 붙인다.
    public static JellyPress Attach(Component target, bool squish = true, RectTransform content = null)
    {
        JellyPress press = target.GetComponent<JellyPress>();
        if (press == null) press = target.gameObject.AddComponent<JellyPress>();
        press._squish = squish;
        if (press._content != content)
        {
            press.Shift(0f);
            press._content = content;
        }
        return press;
    }

    private IJellyPressable Target
    {
        get
        {
            // 인터페이스로는 Unity의 null 비교가 되지 않아 지워진 그림을 따로 걸러 낸다.
            if (_target == null || (_target is Object alive && alive == null)) _target = GetComponentInChildren<IJellyPressable>();
            return _target;
        }
    }

    private void Awake()
    {
        RememberRestScale();
    }

    // 손이 아니라 코드가 한 번 눌렀다 놓는다(골드 코인이 구매 버튼에 도착했을 때, GameDesign 8.12).
    // strength는 출렁임 세기 0~1(1이면 손을 뗄 때와 같다). 꺼진 오브젝트는 반응하지 않는다.
    // 구매 직후 골드가 모자라 잠긴 색이 된 버튼도 출렁이므로 Selectable은 보지 않는다.
    public void Bump(float strength)
    {
        if (!isActiveAndEnabled) return;

        RememberRestScale();
        _bump = PressTime * 1.5f;
        _bumpStrength = Mathf.Clamp01(strength);
    }

    private void OnDisable()
    {
        _held = false;
        _bump = 0f;
        if (_pressed > 0f)
        {
            _pressed = 0f;
            ApplyPressed();
        }
        if (_squishTime >= 0f)
        {
            _squishTime = -1f;
            transform.localScale = _restScale;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (_held || eventData.button != PointerEventData.InputButton.Left) return;
        Selectable selectable = GetComponent<Selectable>();
        if (selectable != null && !selectable.IsInteractable()) return;

        RememberRestScale();
        _held = true;
        _pointerId = eventData.pointerId;
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left) LetGo(eventData.pointerId);
    }

    // 버튼 안의 글자·아이콘 위로 옮겨 간 것은 나간 것으로 보지 않는다.
    public void OnPointerExit(PointerEventData eventData)
    {
        GameObject over = eventData.pointerCurrentRaycast.gameObject;
        if (over != null && over.transform.IsChildOf(transform)) return;
        LetGo(eventData.pointerId);
    }

    // 누른 손가락만 뗄 수 있다(다른 손가락이 같이 눌렀다 떼도 그대로).
    private void LetGo(int pointerId)
    {
        if (!_held || pointerId != _pointerId) return;
        _held = false;
        if (_squish)
        {
            _squishTime = 0f;
            _squishStrength = 1f;
        }
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (_bump > 0f)
        {
            _bump -= dt;
            // 코드가 누른 시간이 끝나면 놓은 것처럼 출렁인다. 그 사이 손으로 누르고 있으면 손이 우선이다.
            if (_bump <= 0f && !_held && _squish)
            {
                _squishTime = 0f;
                _squishStrength = _bumpStrength;
            }
        }

        float goal = _held || _bump > 0f ? 1f : 0f;
        if (_pressed != goal)
        {
            _pressed = Mathf.MoveTowards(_pressed, goal, dt / PressTime);
            ApplyPressed();
        }

        if (_squishTime < 0f) return;
        _squishTime += dt;
        float p = _squishTime / JellyMotion.ReleaseDuration;
        if (p >= 1f)
        {
            _squishTime = -1f;
            transform.localScale = _restScale;
            return;
        }
        Vector2 scale = Vector2.Lerp(Vector2.one, JellyMotion.Release(p), _squishStrength);
        transform.localScale = new Vector3(_restScale.x * scale.x, _restScale.y * scale.y, _restScale.z);
    }

    private void ApplyPressed()
    {
        IJellyPressable target = Target;
        if (target == null)
        {
            Shift(0f);
            return;
        }
        target.Pressed = _pressed;
        Shift(-target.PressDepth * _pressed);
    }

    // _content를 제자리에서 shift만큼 옮겨 둔다. 다른 코드가 정한 자리를 덮지 않게 바뀐 만큼만 더한다.
    private void Shift(float shift)
    {
        if (_content == null)
        {
            _shift = 0f;
            return;
        }
        if (Mathf.Approximately(_shift, shift)) return;
        _content.anchoredPosition += new Vector2(0f, shift - _shift);
        _shift = shift;
    }

    private void RememberRestScale()
    {
        if (_hasRestScale) return;
        _restScale = transform.localScale;
        _hasRestScale = true;
    }
}
