using UnityEngine;

public class Bullet : MonoBehaviour
{
    private SpriteRenderer _spriteRenderer;
    public ColorType CurrentColor { get; private set; }

    private void Awake()
    {
        _spriteRenderer = GetComponent<SpriteRenderer>();
    }

    // 총알 생성(Instantiate) 후 초기화 메서드 호출
    public void Init(ColorType colorType)
    {
        CurrentColor = colorType;
        _spriteRenderer.color = PlayerColor.GetUnityEngineColor(colorType);
    }
}