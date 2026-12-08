using UnityEngine;
using UnityEngine.UI;

// 조작 안내 그림(GameDesign 7): 원색을 소개하는 스테이지(1번)에서 글 대신 보인다.
// 플레이어 아래 터치 점이 좌우로 오가며 끌기 이동을 알리고(조금 움직이면 사라진다), 가장 낮은 적의 색에 맞는 버튼 위에
// 고리가 맥동하며 무엇을 누를지 알린다(처음 처치하면 사라진다). GameHUD의 Overlay에 만든다.
public class ControlGuide : MonoBehaviour
{
    private const float MoveToHide = 0.8f;
    private const float FadeTime = 0.3f;

    private RectTransform _root;
    private Camera _camera;
    private ControlStrip _strip;
    private RectTransform _drag;
    private RingGraphic _press;
    private Transform _player;
    private float _startX;
    private float _moved;
    private bool _dragDone;
    private bool _pressDone;
    private float _dragFade = 1f;
    private float _pressFade = 1f;
    private float _time;

    public void Build(Camera camera, ControlStrip strip)
    {
        _camera = camera;
        _strip = strip;
        _root = (RectTransform)transform;
        MapUi.Stretch(_root);

        _drag = MapUi.NewRect("Drag", _root);
        _drag.anchorMin = _drag.anchorMax = new Vector2(0.5f, 0.5f);
        _drag.sizeDelta = new Vector2(10f, 10f);
        Image dot = MapUi.NewImage("Dot", _drag, MapArt.Circle, new Color(1f, 1f, 1f, 0.9f));
        MapUi.Place(dot, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(70f, 70f));
        Image dotRing = MapUi.NewImage("DotShade", _drag, MapArt.Circle, new Color(1f, 1f, 1f, 0.3f));
        MapUi.Place(dotRing, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(120f, 120f));
        for (int side = -1; side <= 1; side += 2)
        {
            IconGraphic arrow = MapUi.New<IconGraphic>("Arrow", _drag);
            arrow.IconShape = IconGraphic.Shape.ArrowRight;
            arrow.color = new Color(1f, 1f, 1f, 0.85f);
            arrow.raycastTarget = false;
            MapUi.Place(arrow.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(side * 110f, 0f), new Vector2(64f, 64f));
            if (side < 0) arrow.rectTransform.localEulerAngles = new Vector3(0f, 0f, 180f);
        }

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

        UpdateDrag();
        UpdatePress();
        if (_dragFade <= 0f && _pressFade <= 0f) End();
    }

    private void UpdateDrag()
    {
        _drag.gameObject.SetActive(_dragFade > 0f && _player != null);
        if (!_drag.gameObject.activeSelf) return;
        Vector3 world = _player.position + new Vector3(Mathf.Sin(_time * 2.6f) * 0.9f, -0.9f, 0f);
        _drag.anchoredPosition = ToLocal(world);
        foreach (Graphic g in _drag.GetComponentsInChildren<Graphic>()) g.canvasRenderer.SetAlpha(_dragFade);
    }

    private void UpdatePress()
    {
        Enemy lowest = null;
        foreach (Enemy enemy in Enemy.All)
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
