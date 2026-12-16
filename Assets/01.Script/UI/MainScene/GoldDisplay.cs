using System.Collections;
using TMPro;
using UnityEngine;

// 보유 골드 표시. 금액이 바뀌면 숫자가 굴러간다. 늘 때는 칩이 살짝 튀고, 쓸 때(업그레이드 구매)는 튀지 않고 굴러 내려간다.
// 메인 화면 왼쪽 위에 둔다. 업그레이드 팝업(GameDesign 8.10)이 열려 있는 동안에는 팝업의 어두운 막 위로 올려 그대로 보인다.
public class GoldDisplay : MonoBehaviour
{
    private const float CountDuration = 0.5f;
    private const float PunchScale = 1.08f;
    private const int RaisedSortingOrder = 5;   // 팝업 레이어(부모 캔버스, 0)보다 위

    [SerializeField] private TMP_Text _text;

    private int _shown;
    private Coroutine _anim;
    private Canvas _canvas;

    // 팝업의 어두운 막 위로 올리거나 내린다. 막은 같은 캔버스 안 팝업 레이어에 있어 순서만으로는 덮이므로,
    // 정렬 순서를 따로 준 캔버스로 만들어 그 위에 그린다. 내려 둔 동안은 부모 캔버스 순서를 그대로 따라 모양이 같다.
    public void SetRaised(bool raised)
    {
        if (_canvas == null)
        {
            if (!raised) return;
            _canvas = gameObject.GetComponent<Canvas>();
            if (_canvas == null) _canvas = gameObject.AddComponent<Canvas>();
        }

        _canvas.overrideSorting = raised;
        if (!raised) return;

        _canvas.sortingOrder = RaisedSortingOrder;
        // 글자 재질이 쓰는 추가 셰이더 채널을 부모 캔버스와 맞춘다(새 캔버스는 비어 있다).
        Canvas root = _canvas.rootCanvas;
        if (root != null && root != _canvas) _canvas.additionalShaderChannels = root.additionalShaderChannels;
    }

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
