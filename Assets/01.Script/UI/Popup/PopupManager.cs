using UnityEngine;
using UnityEngine.InputSystem;

// PopupLayer에 붙는다. 팝업은 한 번에 하나만 열고, Esc(안드로이드 뒤로가기)로 닫는다.
// 골드가 오가는 팝업이 열려 있는 동안 왼쪽 위 골드 칩을 어두운 막 위로 올린다(GameDesign 8.12).
public class PopupManager : MonoBehaviour
{
    [SerializeField] private GoldDisplay _gold;

    private PopupBase _current;
    private PopupBase _goldRaiser;   // 지금 칩을 올려 둔 팝업

    public bool HasOpenPopup => _current != null;

    // 열 때 올리고 닫는 연출이 끝났을 때 내린다. 다음 팝업이 먼저 올렸다면(열리는 팝업과 닫히는 팝업이 겹칠 때)
    // 올린 쪽만 내릴 수 있어서, 닫히던 팝업이 새 팝업의 칩을 내려 버리지 않는다.
    public void SetGoldRaised(PopupBase popup, bool raised)
    {
        if (_gold == null) return;

        if (raised)
        {
            _goldRaiser = popup;
            _gold.SetRaised(true);
        }
        else if (_goldRaiser == popup)
        {
            _goldRaiser = null;
            _gold.SetRaised(false);
        }
    }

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
