using UnityEngine;

// 기체 색 표시 전용. 마지막으로 발사한 색을 보여준다.
public class PlayerColor : MonoBehaviour
{
    [SerializeField] private ColorType _displayColor = ColorType.Red;
    private SpriteRenderer _spriteRenderer;

    public ColorType CurrentColor => _displayColor;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        ApplyColor();
    }

    public void SetColor(ColorType colorType)
    {
        _displayColor = colorType;
        ApplyColor();
    }

    private void ApplyColor()
    {
        if (_spriteRenderer != null)
        {
            _spriteRenderer.color = _displayColor.ToColor();
        }
    }
}
