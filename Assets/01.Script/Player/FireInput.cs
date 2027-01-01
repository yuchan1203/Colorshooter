using UnityEngine;
using UnityEngine.InputSystem;

// 발사 입력: 키보드 J/K/L과 화면 조작 띠의 R/G/B 버튼(FireButton)을 합친다. PlayerAttack은 이것만 읽는다.
// 화면 버튼은 UI 이벤트로 들어와 PlayerAttack.Update와 실행 순서가 정해져 있지 않으므로,
// 새로 누름은 프레임 번호 대신 "읽을 때까지 남는 표시"로 넘겨 읽는 순서와 상관없이 놓치지 않게 한다.
// 혼합탄이 꺼져 있으면(GameRules.MixedShots) 여러 색을 함께 눌러도 나중에 누른 색 하나만 쏜다(GameDesign 4장 함께 누르기).
// 단 색연필·무지개 붓 효과 중에는 허용된 합성탄(PlayerEffects.CanMix)을 섞어 쏜다.
public static class FireInput
{
    private static readonly ColorType[] Primaries = { ColorType.Red, ColorType.Green, ColorType.Blue };

    private static ColorType _screenHeld;
    private static ColorType _screenPressed;   // 화면 버튼으로 새로 누른 색. 읽을 때까지 남는다
    // 색마다 마지막으로 눌린 순번(클수록 나중). 키보드와 화면 버튼이 같은 순번을 쓴다.
    private static readonly int[] _pressOrder = new int[3];
    private static int _pressCounter;
    private static int _keyboardFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _screenHeld = ColorType.None;
        _screenPressed = ColorType.None;
        _pressCounter = 0;
        _keyboardFrame = -1;
        for (int i = 0; i < _pressOrder.Length; i++) _pressOrder[i] = 0;
    }

    // 누르고 있는 색에서 나올 탄 색(물감 통 표시). 실제 발사는 새로 누를 때만 한다(TakePress).
    public static ColorType Shot => Resolve(Held);

    // 누른 색(mask)에서 쏠 색. 혼합탄이 켜져 있으면 모두 섞고, 꺼져 있으면 가장 나중에 누른 것 하나다.
    public static ColorType Resolve(ColorType mask)
    {
        if (GameRules.MixedShots) return mask;
        // 색연필·무지개 붓 효과 중에는 허용된 합성탄만 섞고, 허용되지 않은 조합은 기본 규칙대로 한 색만 쏜다(GameDesign 6.2).
        if (mask.BitCount() >= 2 && PlayerEffects.CanMix(mask)) return mask;
        StampKeyboardPresses();
        return PickLatest(mask, _pressOrder[0], _pressOrder[1], _pressOrder[2]);
    }

    // 누르고 있는 원색(held) 가운데 순번이 가장 큰 것. 순번은 빨강·초록·파랑 순이다. 같으면 앞 색이다.
    public static ColorType PickLatest(ColorType held, int redOrder, int greenOrder, int blueOrder)
    {
        int[] orders = { redOrder, greenOrder, blueOrder };
        ColorType best = ColorType.None;
        int bestOrder = int.MinValue;
        for (int i = 0; i < Primaries.Length; i++)
        {
            if (!held.Has(Primaries[i]) || orders[i] <= bestOrder) continue;
            best = Primaries[i];
            bestOrder = orders[i];
        }
        return best;
    }

    // 이번 프레임에 새로 눌린 키에 순번을 매긴다. 한 프레임에 여러 번 불려도 한 번만 센다.
    private static void StampKeyboardPresses()
    {
        if (_keyboardFrame == Time.frameCount) return;
        _keyboardFrame = Time.frameCount;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;
        if (keyboard.jKey.wasPressedThisFrame) Stamp(0);
        if (keyboard.kKey.wasPressedThisFrame) Stamp(1);
        if (keyboard.lKey.wasPressedThisFrame) Stamp(2);
    }

    private static void Stamp(int index) => _pressOrder[index] = ++_pressCounter;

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

    // 새로 누른 것이 있으면 쏠 색, 없으면 무색. 화면 버튼의 누름은 읽으면 지워진다.
    // 한 프레임 안에 눌렀다 떼어 지금은 누르고 있지 않은 색도 친다.
    public static ColorType TakePress()
    {
        ColorType pressed = _screenPressed;
        _screenPressed = ColorType.None;

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.jKey.wasPressedThisFrame) pressed |= ColorType.Red;
            if (keyboard.kKey.wasPressedThisFrame) pressed |= ColorType.Green;
            if (keyboard.lKey.wasPressedThisFrame) pressed |= ColorType.Blue;
        }
        return pressed == ColorType.None ? ColorType.None : Resolve(Held | pressed);
    }

    // 아직 읽지 않은 화면 버튼 누름을 버린다(인트로·일시정지 중에 누른 것이 나중에 나가지 않게).
    public static void DiscardPresses() => _screenPressed = ColorType.None;

    // FireButton이 누르는 손가락이 바뀔 때마다 화면 버튼 전체의 색을 넘긴다.
    public static void SetScreenHeld(ColorType mask)
    {
        ColorType added = mask & ~_screenHeld;
        _screenPressed |= added;
        for (int i = 0; i < Primaries.Length; i++)
        {
            if (added.Has(Primaries[i])) Stamp(i);
        }
        _screenHeld = mask;
    }
}
