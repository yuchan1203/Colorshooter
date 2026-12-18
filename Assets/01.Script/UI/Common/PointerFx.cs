using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

// 마우스 커서와 클릭 피드백(원 이펙트)을 맡는 전역 객체. 씬이 바뀌어도 남고 게임이 시작될 때 만든다.
// - 커서: 시스템 커서를 숨기고 GameCursor의 128px 그림을 마우스를 따라다니게 그린다(하드웨어 커서는 32px 한도라 거칠다).
//   왼쪽 버튼을 누르는 동안 눌린 모양으로 바꾼다. 터치 기기에서는 마우스를 움직이기 전까지 보이지 않는다.
// - 클릭 이펙트: 마우스 클릭과 터치 시작 지점에 ClickRippleMath 곡선의 원을 낸다.
//   모든 캔버스 위(정렬 1000)의 오버레이 캔버스에 그리고 누름을 받지 않으므로 아래 UI 동작에 영향이 없다.
// 시간은 실제 시간이라 일시정지·결과 화면에서도 보인다.
public class PointerFx : MonoBehaviour
{
    private const int SortingOrder = 1000;
    private const int PoolSize = 10;
    private const float ReferenceWidth = 1080f;
    private const float ReferenceHeight = 1920f;
    private const float MinPixelScale = 0.6f;
    private const float MaxPixelScale = 2f;
    // 커서 한 칸(단위)이 화면에서 차지하는 px = PixelScale × 이 값
    private const float CursorSizeRatio = 3f;

    private class Ripple
    {
        public RectTransform Rect;
        public RippleGraphic Graphic;
        public float Time;
        public bool Active;
    }

    private static PointerFx _instance;
    private static bool _quitting;

    private Ripple[] _ripples;
    private int _next;
    private bool _cursorPressed;
    private RawImage _cursor;
    private RectTransform _cursorRect;
    private Vector2 _lastMouse = new Vector2(-1f, -1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _quitting = false;
        Application.quitting -= OnQuitting;
        Application.quitting += OnQuitting;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if (_instance != null || _quitting || !Application.isPlaying) return;

        GameObject obj = new GameObject("PointerFx", typeof(RectTransform), typeof(Canvas));
        DontDestroyOnLoad(obj);
        _instance = obj.AddComponent<PointerFx>();
    }

    private static void OnQuitting() => _quitting = true;

    private void Awake()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;

        UIPalette palette = GameAssets.UIPalette;
        Color ring = palette.Get(UIRole.Paper).Fill;
        Color edge = palette.Ink;
        Color dot = palette.Get(UIRole.Reward).Fill;

        _ripples = new Ripple[PoolSize];
        for (int i = 0; i < PoolSize; i++)
        {
            RectTransform rect = MapUi.NewRect("Ripple", transform);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0.5f, 0.5f);
            RippleGraphic graphic = rect.gameObject.AddComponent<RippleGraphic>();
            graphic.raycastTarget = false;
            graphic.Setup(ring, edge, dot);
            rect.gameObject.SetActive(false);
            _ripples[i] = new Ripple { Rect = rect, Graphic = graphic };
        }

        RectTransform cursorRect = MapUi.NewRect("Cursor", transform);
        cursorRect.anchorMin = Vector2.zero;
        cursorRect.anchorMax = Vector2.zero;
        cursorRect.pivot = new Vector2(0f, 1f);
        _cursorRect = cursorRect;
        _cursor = cursorRect.gameObject.AddComponent<RawImage>();
        _cursor.raycastTarget = false;
        _cursor.texture = GameCursor.Normal;
        _cursor.enabled = false;
    }

    private void OnDisable()
    {
        Cursor.visible = true;
    }

    private void OnDestroy()
    {
        Cursor.visible = true;
        if (_instance == this) _instance = null;
    }

    private void Update()
    {
        ReadInput();
        UpdateCursor();
        Advance(Time.unscaledDeltaTime);
    }

    private void ReadInput()
    {
        bool touched = false;
        Touchscreen touchscreen = Touchscreen.current;
        if (touchscreen != null)
        {
            foreach (TouchControl touch in touchscreen.touches)
            {
                if (!touch.press.wasPressedThisFrame) continue;
                Spawn(touch.position.ReadValue());
                touched = true;
            }
        }

        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        // 웹에서 터치가 마우스 입력으로도 오면 한 번만 낸다.
        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (!touched) Spawn(mouse.position.ReadValue());
            SetCursorPressed(true);
        }
        else if (mouse.leftButton.wasReleasedThisFrame)
        {
            SetCursorPressed(false);
        }
    }

    private void SetCursorPressed(bool pressed)
    {
        if (_cursorPressed == pressed) return;
        _cursorPressed = pressed;
        _cursor.texture = pressed ? GameCursor.Pressed : GameCursor.Normal;
    }

    // 시스템 커서는 숨기고 그림 커서를 마우스 위치에 둔다. 한 번이라도 마우스가 움직여야 보인다.
    private void UpdateCursor()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null) return;

        Vector2 position = mouse.position.ReadValue();
        if (position != _lastMouse)
        {
            if (_lastMouse.x >= 0f) _cursor.enabled = true;
            _lastMouse = position;
        }

        Cursor.visible = !_cursor.enabled;
        float k = PixelScale() * CursorSizeRatio;
        float size = GameCursor.Size * k;
        _cursorRect.sizeDelta = new Vector2(size, size);
        _cursorRect.anchoredPosition = position + new Vector2(-GameCursor.Hotspot.x, GameCursor.Hotspot.y) * k;
    }

    // 화면 좌표(px, 왼쪽 아래 원점)에 원을 낸다. 풀이 꽉 차면 가장 오래된 것을 다시 쓴다.
    private void Spawn(Vector2 screenPosition)
    {
        Ripple ripple = _ripples[_next];
        _next = (_next + 1) % _ripples.Length;

        float scale = PixelScale();
        ripple.Time = 0f;
        ripple.Active = true;
        ripple.Rect.anchoredPosition = screenPosition;
        float size = ClickRippleMath.FieldSize * scale;
        ripple.Rect.sizeDelta = new Vector2(size, size);
        ripple.Graphic.SetProgress(0f, scale);
        ripple.Rect.gameObject.SetActive(true);
    }

    private void Advance(float deltaTime)
    {
        float scale = PixelScale();
        foreach (Ripple ripple in _ripples)
        {
            if (!ripple.Active) continue;

            ripple.Time += deltaTime;
            float t = ripple.Time / ClickRippleMath.Duration;
            if (t >= 1f)
            {
                ripple.Active = false;
                ripple.Rect.gameObject.SetActive(false);
                continue;
            }
            ripple.Graphic.SetProgress(t, scale);
        }
    }

    // 오버레이 캔버스는 배율이 1이라 단위가 화면 px이다. 9:16 게임 화면이 차지하는 크기에 맞춰 키운다.
    private static float PixelScale()
    {
        float scale = Mathf.Min(Screen.width / ReferenceWidth, Screen.height / ReferenceHeight);
        return Mathf.Clamp(scale, MinPixelScale, MaxPixelScale);
    }
}
