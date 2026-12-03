using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 공통 팝업: 열고 닫는 애니메이션, 배경(Dim)·닫기 버튼으로 닫기. 열기와 닫기는 PopupManager를 거친다.
public class PopupBase : MonoBehaviour
{
    // 열기: 작게 시작해 살짝 넘쳤다가(약 4%) 한 번 출렁이고 멈춘다. 세로로 조금 먼저 늘어나서 말랑한 느낌을 준다.
    private const float OpenDuration = 0.38f;
    private const float OpenStartScale = 0.8f;
    private const float OpenFadeDuration = 0.12f;
    private const float Damping = 4f;
    private const float Wobbles = 2.5f;     // 반 주기 수. 끝에서 cos가 0이 되도록 0.5 단위로 둔다.
    private const float Squash = 0.03f;

    // 닫기: 살짝 부풀었다가(3%) 작아지며 사라진다.
    private const float CloseDuration = 0.18f;
    private const float ClosePopScale = 1.03f;
    private const float CloseEndScale = 0.8f;
    private const float ClosePopRatio = 0.3f;

    [SerializeField] private Button _dimButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] protected RectTransform _panel;

    private PopupManager _manager;
    private CanvasGroup _group;
    private Coroutine _anim;

    public bool IsOpen { get; private set; }

    public void Bind(PopupManager manager)
    {
        _manager = manager;
        _group = GetComponent<CanvasGroup>();
        if (_group == null) _group = gameObject.AddComponent<CanvasGroup>();

        if (_dimButton != null) _dimButton.onClick.AddListener(RequestClose);
        if (_closeButton != null) _closeButton.onClick.AddListener(RequestClose);
        gameObject.SetActive(false);
    }

    public void RequestClose()
    {
        if (_manager != null) _manager.Close(this);
    }

    // 팝업을 여는 버튼과 닫기 버튼·배경은 클릭음 없이 열기·닫기 소리만 낸다.
    internal void Show()
    {
        IsOpen = true;
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        OnOpened();
        UiAudio.Play(SfxId.UiPopupOpen);
        Play(OpenRoutine());
    }

    internal void Hide()
    {
        IsOpen = false;
        OnClosed();
        UiAudio.Play(SfxId.UiPopupClose);
        if (gameObject.activeInHierarchy) Play(CloseRoutine());
    }

    protected virtual void OnOpened() { }
    protected virtual void OnClosed() { }

    // 열기 곡선. p는 0~1. 반환값은 (가로, 세로) 배율이며 p=1에서 정확히 1이 된다.
    public static Vector2 OpenScale(float p)
    {
        float decay = Mathf.Exp(-Damping * p);
        float angle = Wobbles * Mathf.PI * p;
        float s = 1f + (OpenStartScale - 1f) * decay * Mathf.Cos(angle);
        float stretch = Squash * decay * Mathf.Sin(angle);
        return new Vector2(s - stretch, s + stretch);
    }

    // 닫기 곡선. 앞 30% 동안 부풀고, 나머지 동안 가속하며 줄어든다.
    public static float CloseScale(float p)
    {
        if (p < ClosePopRatio)
        {
            float q = p / ClosePopRatio;
            return Mathf.Lerp(1f, ClosePopScale, 1f - (1f - q) * (1f - q));
        }

        float r = (p - ClosePopRatio) / (1f - ClosePopRatio);
        return Mathf.Lerp(ClosePopScale, CloseEndScale, r * r);
    }

    private void Play(IEnumerator routine)
    {
        if (_anim != null) StopCoroutine(_anim);
        _anim = StartCoroutine(routine);
    }

    private IEnumerator OpenRoutine()
    {
        Transform target = PanelOrSelf;
        SetGroup(0f, true);

        for (float t = 0f; t < OpenDuration; t += Time.unscaledDeltaTime)
        {
            Vector2 s = OpenScale(t / OpenDuration);
            target.localScale = new Vector3(s.x, s.y, 1f);
            SetGroup(Mathf.Clamp01(t / OpenFadeDuration), true);
            yield return null;
        }

        target.localScale = Vector3.one;
        SetGroup(1f, true);
        _anim = null;
    }

    private IEnumerator CloseRoutine()
    {
        Transform target = PanelOrSelf;
        // 닫히는 동안 다시 눌리지 않게 막는다.
        SetGroup(1f, false);

        for (float t = 0f; t < CloseDuration; t += Time.unscaledDeltaTime)
        {
            float p = t / CloseDuration;
            target.localScale = Vector3.one * CloseScale(p);
            float fade = p < ClosePopRatio ? 1f : 1f - (p - ClosePopRatio) / (1f - ClosePopRatio);
            SetGroup(fade, false);
            yield return null;
        }

        target.localScale = Vector3.one;
        SetGroup(1f, true);
        _anim = null;
        gameObject.SetActive(false);
    }

    private Transform PanelOrSelf => _panel != null ? _panel : transform;

    private void SetGroup(float alpha, bool interactable)
    {
        if (_group == null) return;
        _group.alpha = alpha;
        _group.blocksRaycasts = interactable;
    }
}
