using UnityEngine;

// 게임 중 조이스틱 그림(GameDesign 4장). PlayerMovement의 스틱을 누르는 동안만 누른 자리에 그린다.
// GameHUD가 상단 HUD 캔버스(TopHud) 맨 아래 자식으로 만든다(적·탄 스프라이트 위, HUD 카드 아래).
// 누르는 동안 매 프레임 움직이므로 하위 Canvas로 두어 HUD 카드를 다시 묶지 않게 한다.
public class JoystickView : MonoBehaviour
{
    private RectTransform _root;
    private Camera _camera;
    private PlayerMovement _movement;
    private JoystickArt _art;

    public void Build(Camera camera)
    {
        _camera = camera;
        _root = (RectTransform)transform;
        MapUi.Stretch(_root);
        gameObject.AddComponent<Canvas>();
        _art = JoystickArt.Create(_root, "Stick");
        _art.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (_movement == null) _movement = FindAnyObjectByType<PlayerMovement>();
        VirtualStick stick = _movement != null && _movement.isActiveAndEnabled ? _movement.Stick : null;
        bool show = stick != null && stick.Active;
        if (_art.gameObject.activeSelf != show) _art.gameObject.SetActive(show);
        if (!show) return;

        Vector2 center = ToLocal(stick.Center);
        float radius = Mathf.Abs(ToLocal(stick.Center + new Vector2(stick.Radius, 0f)).x - center.x);
        _art.Rect.anchoredPosition = center;
        _art.SetRadius(radius);
        _art.SetKnob(ToLocal(stick.Center + stick.KnobOffset) - center);
    }

    private Vector2 ToLocal(Vector2 screen)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, _camera, out Vector2 local);
        return local;
    }
}
