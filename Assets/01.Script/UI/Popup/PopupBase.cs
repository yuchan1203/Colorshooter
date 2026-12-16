using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 공통 팝업: 열고 닫는 애니메이션, 배경(Dim)·닫기 버튼으로 닫기. 열기와 닫기는 PopupManager를 거친다.
// 납작한 젤리가 부풀듯 열리고 쪼그라들며 닫힌다(JellyMotion, GameDesign 7.3).
public class PopupBase : MonoBehaviour
{
    private const float OpenFadeDuration = 0.12f;

    [SerializeField] private Button _dimButton;
    [SerializeField] private Button _closeButton;
    [SerializeField] protected RectTransform _panel;

    private PopupManager _manager;
    private CanvasGroup _group;
    private Coroutine _anim;

    public bool IsOpen { get; private set; }

    // 골드가 오가는 팝업(받기·구매)은 참으로 둔다. 열려 있는 동안 메인 화면 왼쪽 위 골드 칩을 어두운 막 위로 올린다(GameDesign 8.12).
    protected virtual bool RaisesGold => false;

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
        SetGoldRaised(true);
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
        else SetGoldRaised(false);
    }

    // 닫는 연출이 끝나 막이 완전히 사라진 뒤에 내린다(닫는 동안 칩만 어두워졌다 밝아지는 깜빡임을 막는다).
    private void SetGoldRaised(bool raised)
    {
        if (RaisesGold && _manager != null) _manager.SetGoldRaised(this, raised);
    }

    protected virtual void OnOpened() { }
    protected virtual void OnClosed() { }

    private void Play(IEnumerator routine)
    {
        if (_anim != null) StopCoroutine(_anim);
        _anim = StartCoroutine(routine);
    }

    private IEnumerator OpenRoutine()
    {
        Transform target = PanelOrSelf;
        SetGroup(0f, true);

        for (float t = 0f; t < JellyMotion.OpenDuration; t += Time.unscaledDeltaTime)
        {
            Vector2 s = JellyMotion.Open(t / JellyMotion.OpenDuration);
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

        for (float t = 0f; t < JellyMotion.CloseDuration; t += Time.unscaledDeltaTime)
        {
            float p = t / JellyMotion.CloseDuration;
            Vector2 s = JellyMotion.Close(p);
            target.localScale = new Vector3(s.x, s.y, 1f);
            SetGroup(JellyMotion.CloseAlpha(p), false);
            yield return null;
        }

        target.localScale = Vector3.one;
        SetGroup(1f, true);
        _anim = null;
        SetGoldRaised(false);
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
