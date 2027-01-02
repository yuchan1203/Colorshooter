using TMPro;
using UnityEngine;

// 게임 화면 HUD의 점수. 오를 때 숫자가 굴러 올라가며 살짝 튄다(메인 화면 골드 칩과 같은 방식). 실제 시간으로 돈다.
public class HudScore : MonoBehaviour
{
    private const float CountDuration = 0.35f;
    private const float PunchScale = 1.12f;
    private const float AutoSizeMinRatio = 0.5f;

    private TMP_Text _text;
    private RectTransform _punchTarget;
    private int _shown;
    private int _from;
    private int _target;
    private float _time = -1f;
    private int _textValue = int.MinValue;

    public void Bind(TMP_Text text)
    {
        _text = text;
        _punchTarget = text.rectTransform;

        // 칸은 고정하고, 자릿수가 늘어 칸을 넘칠 때만 글자를 줄인다(기본 크기가 최대).
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.fontSizeMax = text.fontSize;
        text.fontSizeMin = text.fontSize * AutoSizeMinRatio;
        text.enableAutoSizing = true;
        SetText(0);
    }

    public void SetScore(int score)
    {
        if (score <= _shown || _text == null)
        {
            _shown = _target = score;
            _time = -1f;
            SetText(score);
            if (_punchTarget != null) _punchTarget.localScale = Vector3.one;
            return;
        }

        _from = _shown;
        _target = score;
        _time = 0f;
    }

    private void Update()
    {
        if (_time < 0f) return;

        _time += Time.unscaledDeltaTime;
        float p = Mathf.Clamp01(_time / CountDuration);
        float eased = 1f - (1f - p) * (1f - p);
        _shown = Mathf.RoundToInt(Mathf.Lerp(_from, _target, eased));
        SetText(_shown);
        _punchTarget.localScale = Vector3.one * Mathf.Lerp(PunchScale, 1f, p);
        if (p >= 1f) _time = -1f;
    }

    // 숫자가 굴러가는 동안 값이 그대로인 프레임에는 글자를 다시 만들지 않는다.
    private void SetText(int value)
    {
        if (_text == null || value == _textValue) return;
        _textValue = value;
        _text.text = value.ToString("N0");
    }
}
