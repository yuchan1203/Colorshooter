using UnityEngine;

// 조작 안내 그림(GameDesign 7): 원색을 소개하는 스테이지(1번)에서 글 대신 보인다.
// 조이스틱이 생기는 화면 왼쪽 절반 아래쪽에 조이스틱 그림이 나타나 손잡이가 좌우로 기울며 이동을 알리고(조금 움직이면 사라진다), 가장 낮은 적의 색에 맞는 버튼 위에
// 고리가 맥동하며 무엇을 누를지 알린다(처음 처치하면 사라진다). GameHUD의 Overlay에 만든다.
public class ControlGuide : MonoBehaviour
{
    private const float MoveToHide = 0.8f;
    private const float FadeTime = 0.3f;
    private const float StickRadius = 95f;        // 안내 그림 바탕 반지름(캔버스 단위)
    private const float StickBottom = 420f;       // 화면 아래에서 안내 그림 가운데까지(캔버스 단위)

    private RectTransform _root;
    private Camera _camera;
    private FireButtonColumn _strip;
    private JoystickArt _stick;
    private RingGraphic _press;
    private Transform _player;
    private float _startX;
    private float _moved;
    private bool _dragDone;
    private bool _pressDone;
    private float _dragFade = 1f;
    private float _pressFade = 1f;
    private float _time;

    public void Build(Camera camera, FireButtonColumn strip)
    {
        _camera = camera;
        _strip = strip;
        _root = (RectTransform)transform;
        MapUi.Stretch(_root);

        _stick = JoystickArt.Create(_root, "Stick");
        _stick.SetRadius(StickRadius);

        _press = MapUi.New<RingGraphic>("Press", _root);
        _press.raycastTarget = false;
        _press.Thickness = 12f;
        _press.color = Color.white;
        gameObject.SetActive(false);
    }

    public void Begin()
    {
        Player player = FindAnyObjectByType<Player>();
        _player = player != null ? player.transform : null;
        _startX = _player != null ? _player.position.x : 0f;
        _moved = 0f;
        _dragDone = _pressDone = false;
        _dragFade = _pressFade = 1f;
        _time = 0f;
        Enemy.Killed -= OnKilled;
        Enemy.Killed += OnKilled;
        gameObject.SetActive(true);
    }

    public void End()
    {
        Enemy.Killed -= OnKilled;
        gameObject.SetActive(false);
    }

    private void OnDisable() => Enemy.Killed -= OnKilled;

    private void OnKilled(Enemy enemy) => _pressDone = true;

    private void Update()
    {
        _time += Time.deltaTime;
        if (_player != null)
        {
            _moved = Mathf.Max(_moved, Mathf.Abs(_player.position.x - _startX));
            if (_moved > MoveToHide) _dragDone = true;
        }
        if (_dragDone) _dragFade = Mathf.Max(0f, _dragFade - Time.deltaTime / FadeTime);
        if (_pressDone) _pressFade = Mathf.Max(0f, _pressFade - Time.deltaTime / FadeTime);

        UpdateStick();
        UpdatePress();
        if (_dragFade <= 0f && _pressFade <= 0f) End();
    }

    // 스틱은 왼쪽 절반 가운데 아래쪽에 두고 손잡이만 좌우로 기울인다(가장자리에서 잠깐 머물게 사인 값을 조금 부풀려 자른다).
    private void UpdateStick()
    {
        _stick.gameObject.SetActive(_dragFade > 0f && _player != null);
        if (!_stick.gameObject.activeSelf) return;
        Rect area = _root.rect;
        _stick.Rect.anchoredPosition = new Vector2(area.center.x - area.width * 0.25f, area.yMin + StickBottom);
        float tilt = Mathf.Clamp(Mathf.Sin(_time * 2.6f) * 1.3f, -1f, 1f);
        _stick.SetKnob(new Vector2(tilt * StickRadius, 0f));
        _stick.SetAlpha(_dragFade);
    }

    private void UpdatePress()
    {
        Enemy lowest = null;
        foreach (Enemy enemy in EnemyRegistry.All)
        {
            if (enemy == null || enemy.transform.position.y > PlayfieldCamera.FieldTop) continue;
            if (lowest == null || enemy.transform.position.y < lowest.transform.position.y) lowest = enemy;
        }
        RectTransform button = lowest != null && _strip != null ? _strip.ButtonRect(lowest.CurrentColor) : null;
        _press.gameObject.SetActive(_pressFade > 0f && button != null);
        if (!_press.gameObject.activeSelf) return;

        Vector3 world = button.TransformPoint(button.rect.center);
        Vector3 local = _root.InverseTransformPoint(world);
        _press.rectTransform.anchorMin = _press.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
        _press.rectTransform.anchoredPosition = (Vector2)local - _root.rect.center;
        float pulse = Mathf.Repeat(_time * 1.6f, 1f);
        _press.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(250f, 330f, pulse);
        _press.canvasRenderer.SetAlpha((1f - pulse) * _pressFade);
    }

    private Vector2 ToLocal(Vector3 world)
    {
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(_camera, world);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, _camera, out Vector2 local);
        return local;
    }
}
