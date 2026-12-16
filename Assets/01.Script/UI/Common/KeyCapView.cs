using TMPro;
using UnityEngine;

// 키보드 단축키 키캡: 작은 어두운 젤리 판에 흰 글자(발사 버튼 옆 J/K/L, 일시정지 팝업의 ESC/R/Q).
// 키캡은 모두 Create로 만든다. 보일지는 환경설정의 키보드 키 가이드(GameSettings.ShowKeyCaps) 하나로 정하고,
// 만든 키캡이 스스로 따르므로 키캡을 더하거나 없앨 때 표시 규칙은 건드리지 않는다. 규칙을 바꿀 때는 Visible만 고친다.
// 끄면 투명하게 만들 뿐 오브젝트는 켜 둔다(꺼진 오브젝트는 Update가 돌지 않아 설정을 켜도 다시 보이지 못한다).
public class KeyCapView : MonoBehaviour
{
    public const float DefaultWidth = 88f;
    public const float DefaultBodyHeight = 60f;

    private JellyBoxGraphic _box;
    private RectTransform _label;
    private float _labelY;
    private CanvasGroup _group;

    public static bool Visible => GameSettings.ShowKeyCaps;

    // anchor 한 점 기준으로 가운데를 position에 둔다. bodyHeight는 두께를 뺀 몸 높이다(버튼처럼 두께만큼 위에 뜬 모양).
    public static KeyCapView Create(Transform parent, string key, TMP_FontAsset font, Vector2 anchor, Vector2 position,
        float width = DefaultWidth, float bodyHeight = DefaultBodyHeight)
    {
        JellyBoxGraphic box = MapUi.New<JellyBoxGraphic>($"Key{key}", parent);
        box.Role = UIRole.Dark;
        box.raycastTarget = false;
        MapUi.Place(box.rectTransform, anchor, position, new Vector2(width, bodyHeight + box.Depth));

        TMP_Text label = JellyStyle.CreateText(box.rectTransform, "Label", key, font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, box.Depth * 0.5f + 2f), new Vector2(width - 8f, 56f));
        label.fontStyle = FontStyles.Bold;
        JellyStyle.Label(label, UIRole.Dark);

        KeyCapView view = box.gameObject.AddComponent<KeyCapView>();
        view._box = box;
        view._label = label.rectTransform;
        view._labelY = label.rectTransform.anchoredPosition.y;
        view._group = box.gameObject.AddComponent<CanvasGroup>();
        view.Refresh();
        return view;
    }

    // 키를 누르는 동안 버튼처럼 두께만큼 들어간다(0 ~ 1).
    public void SetPressed(float press)
    {
        _box.Pressed = press;
        _label.anchoredPosition = new Vector2(0f, _labelY - _box.PressDepth * press);
    }

    private void OnEnable() => Refresh();

    private void Update() => Refresh();

    private void Refresh()
    {
        if (_group == null) return;

        float alpha = Visible ? 1f : 0f;
        if (_group.alpha != alpha) _group.alpha = alpha;
    }
}
