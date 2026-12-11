using System.Collections;
using TMPro;
using UnityEngine;

// 보유 골드 표시. 금액이 바뀌면 숫자가 굴러간다. 늘 때는 칩이 살짝 튀고, 쓸 때(업그레이드 구매)는 튀지 않고 굴러 내려간다.
// 메인 화면 왼쪽 위와 업그레이드 팝업(GameDesign 8.10)에 쓴다.
public class GoldDisplay : MonoBehaviour
{
    private const float CountDuration = 0.5f;
    private const float PunchScale = 1.08f;

    [SerializeField] private TMP_Text _text;

    private int _shown;
    private Coroutine _anim;

    private void OnEnable()
    {
        _shown = CurrencyWallet.Gold;
        SetText(_shown);
        CurrencyWallet.Changed += OnChanged;
    }

    private void OnDisable()
    {
        CurrencyWallet.Changed -= OnChanged;
        if (_anim != null) StopCoroutine(_anim);
        _anim = null;
        transform.localScale = Vector3.one;
    }

    private void OnChanged(int gold, int delta)
    {
        if (_anim != null) StopCoroutine(_anim);
        transform.localScale = Vector3.one;
        if (delta == 0 || !isActiveAndEnabled)
        {
            _shown = gold;
            SetText(gold);
            return;
        }

        _anim = StartCoroutine(Count(_shown, gold, delta > 0));
    }

    private IEnumerator Count(int from, int to, bool punch)
    {
        for (float t = 0f; t < CountDuration; t += Time.unscaledDeltaTime)
        {
            float p = t / CountDuration;
            float eased = 1f - (1f - p) * (1f - p);
            _shown = Mathf.RoundToInt(Mathf.Lerp(from, to, eased));
            SetText(_shown);
            if (punch) transform.localScale = Vector3.one * Mathf.Lerp(PunchScale, 1f, p);
            yield return null;
        }

        _shown = to;
        SetText(to);
        transform.localScale = Vector3.one;
        _anim = null;
    }

    private void SetText(int value)
    {
        if (_text != null) _text.text = value.ToString("N0");
    }
}
