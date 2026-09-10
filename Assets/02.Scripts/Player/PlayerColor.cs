using UnityEngine;

public class PlayerColor : MonoBehaviour
{
    [SerializeField] private ColorType _currentColor = ColorType.Red;
    private SpriteRenderer _spriteRenderer;

    public ColorType CurrentColor => _currentColor;

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
        ApplyColor(_currentColor);
    }

    private void Update()
    {
        // 숫자 키 1~4로 색상 변경
        if (Input.GetKeyDown(KeyCode.Alpha1)) SetColor(ColorType.Red);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SetColor(ColorType.Yellow);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SetColor(ColorType.Green);
        if (Input.GetKeyDown(KeyCode.Alpha4)) SetColor(ColorType.Blue);
    }

    public void SetColor(ColorType colorType)
    {
        _currentColor = colorType;
        ApplyColor(_currentColor);
    }

    private void ApplyColor(ColorType colorType)
    {
        _spriteRenderer.color = GetUnityEngineColor(colorType);
    }

    // ColorType을 실제 UnityEngine.Color로 변환하는 헬퍼 메서드
    public static Color GetUnityEngineColor(ColorType colorType)
    {
        return colorType switch
        {
            ColorType.Red => Color.red,
            ColorType.Yellow => Color.yellow,
            ColorType.Green => Color.green,
            ColorType.Blue => Color.blue,
            _ => Color.white
        };
    }
}