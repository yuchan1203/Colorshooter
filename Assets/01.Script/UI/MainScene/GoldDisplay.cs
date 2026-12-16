using System.Collections;
using TMPro;
using UnityEngine;

// 보유 골드 표시. 금액이 바뀌면 숫자가 굴러간다. 늘 때는 칩이 살짝 튀고, 쓸 때(업그레이드 구매)는 튀지 않고 굴러 내려간다.
// 메인 화면 왼쪽 위에 둔다. 골드가 오가는 팝업(GameDesign 8.12)이 열려 있는 동안에는 팝업의 어두운 막 위로 올려 그대로 보인다.
// 코인 연출(GoldFx)이 숫자를 맡는 동안에는 BeginHold로 굴리기를 멈추고, 코인이 도착·출발할 때마다 AddShown으로 직접 올리고 내린다.
public class GoldDisplay : MonoBehaviour
{
    private const float CountDuration = 0.5f;
    private const float PunchScale = 1.08f;
    private const float PulseDuration = 0.18f;
    private const int RaisedSortingOrder = 5;   // 팝업 레이어(부모 캔버스, 0)보다 위

    [SerializeField] private TMP_Text _text;
    [SerializeField] private RectTransform _coinAnchor;   // 코인이 날아와 닿거나 떠나는 칩 안 동전 아이콘

    private int _shown;
    private int _holds;
    private Coroutine _anim;
    private Coroutine _pulse;
    private Canvas _canvas;

    // 코인이 오가는 자리. 연결이 없으면 칩 전체의 가운데다.
    public RectTransform CoinAnchor => _coinAnchor != null ? _coinAnchor : (RectTransform)transform;

    public bool IsHeld => _holds > 0;

    // 코인 연출이 숫자를 맡기 시작한다. 부르는 시점의 지갑 값(이번 변화가 일어나기 전 값)으로 표시값을 맞추고 굴리기를 멈춘다.
    // 연출이 겹치면 두 번째부터는 표시값을 건드리지 않는다(앞 연출이 아직 몫을 다 반영하지 못했을 수 있다).
    public void BeginHold()
    {
        if (_holds == 0)
        {
            StopRoll();
            SetShown(CurrencyWallet.Gold);
        }
        _holds++;
    }

    public void EndHold()
    {
        if (_holds > 0) _holds--;
    }

    public void SetShown(int value)
    {
        _shown = Mathf.Max(0, value);
        SetText(_shown);
    }

    // 코인 하나의 몫만큼 표시값을 올리거나(양수) 내린다(음수).
    public void AddShown(int delta) => SetShown(_shown + delta);

    // 연출이 끝났거나 취소됐을 때(씬 이탈, 진행 초기화): 보류를 모두 풀고 표시값을 지갑 값으로 맞춘다.
    public void SyncToWallet()
    {
        _holds = 0;
        StopRoll();
        if (_pulse != null) StopCoroutine(_pulse);
        _pulse = null;
        transform.localScale = Vector3.one;
        SetShown(CurrencyWallet.Gold);
    }

    // 보류 중이라 굴리지 못한 채 보류가 풀렸을 때(연출 없이 끝난 예약) 지금 보유 골드까지 굴린다.
    public void RollToWallet()
    {
        if (_holds > 0 || !isActiveAndEnabled) return;

        int gold = CurrencyWallet.Gold;
        if (gold == _shown) return;

        StopRoll();
        transform.localScale = Vector3.one;
        _anim = StartCoroutine(Count(_shown, gold, gold > _shown));
    }

    // 칩이 튀거나(peakScale > 1) 움찔한다(peakScale < 1). 처음 크기에서 시작해 peakScale까지 갔다가 1로 돌아온다.
    public void Pulse(float peakScale)
    {
        if (!isActiveAndEnabled) return;
        if (_pulse != null) StopCoroutine(_pulse);
        _pulse = StartCoroutine(PulseRoutine(peakScale));
    }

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
        _holds = 0;
        _shown = CurrencyWallet.Gold;
        SetText(_shown);
        CurrencyWallet.Changed += OnChanged;
    }

    private void OnDisable()
    {
        CurrencyWallet.Changed -= OnChanged;
        StopRoll();
        if (_pulse != null) StopCoroutine(_pulse);
        _pulse = null;
        _holds = 0;
        transform.localScale = Vector3.one;
    }

    private void OnChanged(int gold, int delta)
    {
        // 변화량 0은 진행 초기화 같은 통지다. 연출 중이어도 숫자를 바로 맞춘다.
        if (delta == 0)
        {
            SyncToWallet();
            return;
        }

        // 코인 연출이 숫자를 맡고 있으면 굴리지 않는다.
        if (_holds > 0) return;

        StopRoll();
        transform.localScale = Vector3.one;
        _anim = StartCoroutine(Count(_shown, gold, delta > 0));
    }

    private void StopRoll()
    {
        if (_anim != null) StopCoroutine(_anim);
        _anim = null;
    }

    private IEnumerator PulseRoutine(float peakScale)
    {
        for (float t = 0f; t < PulseDuration; t += Time.unscaledDeltaTime)
        {
            float p = t / PulseDuration;
            float eased = 1f - (1f - p) * (1f - p);
            transform.localScale = Vector3.one * Mathf.LerpUnclamped(peakScale, 1f, eased);
            yield return null;
        }

        transform.localScale = Vector3.one;
        _pulse = null;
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
