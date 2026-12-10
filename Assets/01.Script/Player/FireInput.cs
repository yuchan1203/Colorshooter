using UnityEngine;
using UnityEngine.InputSystem;

// 발사 입력: 키보드 J/K/L과 화면 조작 띠의 R/G/B 버튼(FireButton)을 합친다. PlayerAttack은 이것만 읽는다.
// 화면 버튼은 UI 이벤트로 들어와 PlayerAttack.Update와 실행 순서가 정해져 있지 않으므로,
// 새로 누름은 프레임 번호 대신 "읽을 때까지 남는 표시"로 넘겨 혼합탄 합치기 시간이 그대로 동작하게 한다.
public static class FireInput
{
    private static ColorType _screenHeld;
    private static bool _screenNewPress;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _screenHeld = ColorType.None;
        _screenNewPress = false;
    }

    // 키보드와 화면 버튼에서 지금 누르고 있는 색
    public static ColorType Held => KeyboardHeld | _screenHeld;

    public static ColorType KeyboardHeld
    {
        get
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return ColorType.None;

            ColorType mask = ColorType.None;
            if (keyboard.jKey.isPressed) mask |= ColorType.Red;
            if (keyboard.kKey.isPressed) mask |= ColorType.Green;
            if (keyboard.lKey.isPressed) mask |= ColorType.Blue;
            return mask;
        }
    }

    // 이번에 새로 누른 색이 있는지. 화면 버튼의 누름 표시는 읽으면 지워진다.
    public static bool ConsumeNewPress()
    {
        bool screen = _screenNewPress;
        _screenNewPress = false;

        Keyboard keyboard = Keyboard.current;
        bool key = keyboard != null && (keyboard.jKey.wasPressedThisFrame
                                        || keyboard.kKey.wasPressedThisFrame
                                        || keyboard.lKey.wasPressedThisFrame);
        return key || screen;
    }

    // FireButton이 누르는 손가락이 바뀔 때마다 화면 버튼 전체의 색을 넘긴다.
    public static void SetScreenHeld(ColorType mask)
    {
        if ((mask & ~_screenHeld) != ColorType.None) _screenNewPress = true;
        if (mask == ColorType.None) _screenNewPress = false;
        _screenHeld = mask;
    }
}
