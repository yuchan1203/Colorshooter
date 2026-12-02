using UnityEngine;
using UnityEngine.InputSystem;

// PopupLayer에 붙는다. 팝업은 한 번에 하나만 열고, Esc(안드로이드 뒤로가기)로 닫는다.
public class PopupManager : MonoBehaviour
{
    private PopupBase _current;

    public bool HasOpenPopup => _current != null;

    private void Awake()
    {
        foreach (PopupBase popup in GetComponentsInChildren<PopupBase>(true)) popup.Bind(this);
    }

    private void Update()
    {
        if (_current != null && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close(_current);
        }
    }

    public void Open(PopupBase popup)
    {
        if (popup == null || popup == _current) return;
        if (_current != null) _current.Hide();

        _current = popup;
        popup.Show();
    }

    public void Close(PopupBase popup)
    {
        if (popup == null || popup != _current) return;

        _current = null;
        popup.Hide();
    }
}
