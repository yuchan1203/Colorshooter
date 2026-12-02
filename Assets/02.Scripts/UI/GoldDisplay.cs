using System.Collections;
using TMPro;
using UnityEngine;

// 보유 골드 표시. 금액이 바뀌면 숫자가 굴러가듯 올라가고 칩이 살짝 튄다.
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
        if (delta <= 0)
        {
            _shown = gold;
            SetText(gold);
            transform.localScale = Vector3.one;
            return;
        }

        _anim = StartCoroutine(CountUp(_shown, gold));
    }

    private IEnumerator CountUp(int from, int to)
    {
        for (float t = 0f; t < CountDuration; t += Time.unscaledDeltaTime)
        {
            float p = t / CountDuration;
            float eased = 1f - (1f - p) * (1f - p);
            _shown = Mathf.RoundToInt(Mathf.Lerp(from, to, eased));
            SetText(_shown);
            transform.localScale = Vector3.one * Mathf.Lerp(PunchScale, 1f, p);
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
