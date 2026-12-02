using UnityEngine;

// 붙은 RectTransform을 기기의 안전 영역(노치, 홈 인디케이터 제외)에 맞춘다.
[RequireComponent(typeof(RectTransform))]
public class SafeArea : MonoBehaviour
{
    private RectTransform _rect;
    private Rect _applied;
    private Vector2Int _screenSize;

    private void Awake()
    {
        _rect = (RectTransform)transform;
        Apply();
    }

    private void Update()
    {
        // 회전이나 해상도 변경에 대응한다.
        if (Screen.safeArea != _applied || Screen.width != _screenSize.x || Screen.height != _screenSize.y)
        {
            Apply();
        }
    }

    private void Apply()
    {
        Rect area = Screen.safeArea;
        _applied = area;
        _screenSize = new Vector2Int(Screen.width, Screen.height);
        if (Screen.width <= 0 || Screen.height <= 0) return;

        _rect.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
        _rect.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        _rect.offsetMin = Vector2.zero;
        _rect.offsetMax = Vector2.zero;
    }
}
