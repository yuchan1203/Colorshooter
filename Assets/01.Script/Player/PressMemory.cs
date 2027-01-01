// 발사 간격이 끝나기 전에 누른 색을 잠깐 기억한다(GameDesign 4장). 한 번 누르면 한 발이라, 기억하지 않으면 빠르게 누른 발이 사라진다.
// 마지막에 누른 색 하나만 남고, 기억 시간이 지나면 잊는다.
public class PressMemory
{
    public const float Duration = 0.15f;

    private ColorType _color;
    private float _remaining;

    public void Press(ColorType color)
    {
        if (color == ColorType.None) return;
        _color = color;
        _remaining = Duration;
    }

    public void Tick(float dt)
    {
        if (_color == ColorType.None) return;
        _remaining -= dt;
        if (_remaining <= 0f) Clear();
    }

    // 기억한 색을 꺼내고 잊는다. 없으면 무색.
    public ColorType Take()
    {
        ColorType color = _color;
        Clear();
        return color;
    }

    public void Clear()
    {
        _color = ColorType.None;
        _remaining = 0f;
    }
}
