using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 결과 팝업(클리어, 캠페인 클리어, 게임오버). 글 판에 메뉴 색 리본, 집·다시는 메뉴 색 원, 다음은 슬라임(GameDesign 7.3).
// 판·버튼 그림은 씬에 저장되어 있고, 글자색·밑그림자·누름 출렁임은 여기서 입힌다. 게임오버 때는 timeScale이 0이므로 모든 연출은 unscaled 시간으로 돈다.
// 소리는 클리어 징글(Juice) 위에 별 → 골드 → 최고 기록 순서로 겹치지 않게 낸다. 게임오버의 목표 알림은 이 연출이 끝난 뒤(IsPlayingSequence) 뜬다(클리어는 판이 끝나자마자 떠서 이 연출과 함께 난다).
public class StageResultPanel : MonoBehaviour
{
    private const float StarStartDelay = 0.3f;
    private const float StarInterval = 0.15f;
    private const float StarPopDuration = 0.35f;
    private const float GoldCountDuration = 0.6f;
    private const float NewBestHold = 0.5f;      // "최고 기록!"이 튀어나온 뒤 목표 알림까지 기다리는 시간

    // 1·2·3번째 별마다 음을 올린다(도·미·솔).
    private static readonly float[] StarPitches = { 1f, 1.26f, 1.5f };

    // 정보 글자는 글 판 글자색, "최고 기록!"은 돌아가기 윤곽색(주황)으로 강조한다.
    private static Color InfoColor => GameAssets.UIPalette.Get(UIRole.Paper).Text;
    private static Color BestColor => GameAssets.UIPalette.Get(UIRole.Back).Edge;

    // 게임오버는 별 줄이 없으므로 패널을 줄이고, 위쪽 묶음은 내리고 아래쪽 묶음은 올린다.
    private const float GameOverShrink = 380f;
    private const float GameOverScoreLift = 120f;

    [SerializeField] private CanvasGroup _group;
    [SerializeField] private RectTransform _panel;
    [SerializeField] private RectTransform _titleRibbon;
    [SerializeField] private RectTransform _buttonRow;
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _subtitle;
    [SerializeField] private GameObject _starRow;
    [SerializeField] private RectTransform[] _stars = new RectTransform[3];
    [SerializeField] private TMP_Text _score;
    [SerializeField] private TMP_Text _best;
    [SerializeField] private GameObject _goldRow;
    [SerializeField] private TMP_Text _goldText;
    [SerializeField] private Button _nextButton;
    [SerializeField] private Button _retryButton;
    [SerializeField] private Button _homeButton;

    public event Action NextRequested;
    public event Action RetryRequested;
    public event Action HomeRequested;

    private Coroutine _routine;
    private bool _layoutCached;
    private bool _locked;      // 막 공개 연출이 끝나기 전에는 버튼을 누를 수 없다

    // 별·골드·최고 기록 연출이 도는 중인지. 목표 알림이 이 연출과 소리가 겹치지 않도록 기다린다.
    public bool IsPlayingSequence => _routine != null;
    private float _panelHeight;
    private Vector2 _ribbonPos, _subtitlePos, _scorePos, _goldPos, _buttonsPos;

    // 씬에서는 꺼진 상태로 두고, 처음 켜질 때(Show*) 한 번 연결한다.
    private void Awake()
    {
        JellyStyle.Label(_title, UIRole.Menu);
        _subtitle.color = InfoColor;
        _score.color = InfoColor;
        MakeButton(_homeButton);
        MakeButton(_retryButton);
        MakeButton(_nextButton);

        UiAudio.AddClick(_nextButton);
        UiAudio.AddClick(_retryButton);
        UiAudio.AddClick(_homeButton);
        if (_nextButton != null) _nextButton.onClick.AddListener(() => NextRequested?.Invoke());
        if (_retryButton != null) _retryButton.onClick.AddListener(() => RetryRequested?.Invoke());
        if (_homeButton != null) _homeButton.onClick.AddListener(() => HomeRequested?.Invoke());
    }

    // 판 버튼은 아이콘(Icon)이 눌린 몸과 함께 내려간다. 슬라임 버튼은 SlimeGraphic이 자기 Content를 옮긴다.
    private static void MakeButton(Button button)
    {
        if (button == null) return;
        bool slime = button.GetComponent<SlimeGraphic>() != null;
        JellyStyle.MakeButton(button, slime ? null : button.transform.Find("Icon") as RectTransform);
    }

    // locked: 막 공개 연출(GameDesign 5.2)이 끝날 때까지 버튼을 잠근다(Unlock으로 푼다). nextOnly: 엔딩(8.13)으로 이어지므로 다음 버튼만 보인다.
    public void ShowClear(string title, string subtitle, int stars, int score, bool isNewBest, int bestScore,
        int gold, bool hasNext, bool locked = false, bool nextOnly = false)
    {
        _locked = locked;
        Prepare(title, subtitle);
        ApplyLayout(compact: false);

        _starRow.SetActive(true);
        _score.text = $"점수 {score:N0}";
        _best.gameObject.SetActive(true);
        _best.text = isNewBest ? "최고 기록!" : $"최고 {bestScore:N0}";
        _best.color = isNewBest ? BestColor : InfoColor;
        // 최고 기록은 별·골드 뒤에 소리와 함께 튀어나온다.
        _best.rectTransform.localScale = isNewBest ? Vector3.zero : Vector3.one;

        _nextButton.gameObject.SetActive(hasNext || nextOnly);
        _retryButton.gameObject.SetActive(!nextOnly);
        _homeButton.gameObject.SetActive(!nextOnly);

        _routine = StartCoroutine(Play(stars, gold, isNewBest));
    }

    public void ShowGameOver(string subtitle, int score, int gold)
    {
        _locked = false;
        Prepare("GAME OVER", subtitle);
        ApplyLayout(compact: true);

        _starRow.SetActive(false);
        _score.text = $"점수 {score:N0}";
        _best.gameObject.SetActive(false);

        _nextButton.gameObject.SetActive(false);
        _retryButton.gameObject.SetActive(true);
        _homeButton.gameObject.SetActive(true);

        _routine = StartCoroutine(Play(0, gold, false));
    }

    private void Prepare(string title, string subtitle)
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
        if (_routine != null) StopCoroutine(_routine);

        _title.text = title;
        _subtitle.text = subtitle;
        _subtitle.gameObject.SetActive(!string.IsNullOrEmpty(subtitle));

        // 얻은 별(보상 색)만 하나씩 튀어나오고, 그 뒤의 빈 칸 색 별 자리는 늘 보인다.
        foreach (RectTransform star in _stars) star.localScale = Vector3.zero;
        _goldText.text = "+0";
    }

    private void ApplyLayout(bool compact)
    {
        RectTransform subtitle = _subtitle.rectTransform;
        RectTransform score = _score.rectTransform;
        RectTransform gold = (RectTransform)_goldRow.transform;

        if (!_layoutCached)
        {
            _layoutCached = true;
            _panelHeight = _panel.sizeDelta.y;
            _ribbonPos = _titleRibbon.anchoredPosition;
            _subtitlePos = subtitle.anchoredPosition;
            _scorePos = score.anchoredPosition;
            _goldPos = gold.anchoredPosition;
            _buttonsPos = _buttonRow.anchoredPosition;
        }

        float half = compact ? GameOverShrink * 0.5f : 0f;
        _panel.sizeDelta = new Vector2(_panel.sizeDelta.x, _panelHeight - half * 2f);
        _titleRibbon.anchoredPosition = _ribbonPos + Vector2.down * half;
        subtitle.anchoredPosition = _subtitlePos + Vector2.down * half;
        score.anchoredPosition = _scorePos + Vector2.up * (compact ? GameOverScoreLift : 0f);
        gold.anchoredPosition = _goldPos + Vector2.up * half;
        _buttonRow.anchoredPosition = _buttonsPos + Vector2.up * half;
    }

    private IEnumerator Play(int stars, int gold, bool newBest)
    {
        _goldRow.SetActive(gold > 0);

        // 팝업 등장 (메인 화면 팝업과 같은 곡선)
        _group.alpha = 0f;
        _group.interactable = false;
        _group.blocksRaycasts = true;
        for (float t = 0f; t < JellyMotion.OpenDuration; t += Time.unscaledDeltaTime)
        {
            float p = t / JellyMotion.OpenDuration;
            Vector2 s = JellyMotion.Open(p);
            _panel.localScale = new Vector3(s.x, s.y, 1f);
            _group.alpha = Mathf.Clamp01(t / 0.12f);
            yield return null;
        }
        _panel.localScale = Vector3.one;
        _group.alpha = 1f;
        _group.interactable = !_locked;

        // 별: 하나씩 뿅
        float wait = StarStartDelay - JellyMotion.OpenDuration;
        if (wait > 0f) yield return WaitUnscaled(wait);
        for (int i = 0; i < _stars.Length && i < stars; i++)
        {
            StartCoroutine(Pop(_stars[i]));
            UiAudio.Play(SfxId.UiStar, StarPitches[Mathf.Min(i, StarPitches.Length - 1)]);
            yield return WaitUnscaled(StarInterval);
        }

        // 골드: 숫자가 올라간다
        if (gold > 0)
        {
            UiAudio.Play(SfxId.UiCoinCount);
            for (float t = 0f; t < GoldCountDuration; t += Time.unscaledDeltaTime)
            {
                float p = t / GoldCountDuration;
                float eased = 1f - (1f - p) * (1f - p);
                _goldText.text = $"+{Mathf.RoundToInt(gold * eased):N0}";
                yield return null;
            }
            _goldText.text = $"+{gold:N0}";
        }

        if (newBest)
        {
            StartCoroutine(Pop(_best.rectTransform));
            UiAudio.Play(SfxId.UiNewBest);
            yield return WaitUnscaled(NewBestHold);
        }

        _group.interactable = !_locked;
        _routine = null;
    }

    // 막 공개 연출 동안 팝업이 뒤로 물러난다(별·골드는 그대로 두고 작아지며 사라진다).
    public IEnumerator Recede()
    {
        _group.interactable = false;
        for (float t = 0f; t < JellyMotion.CloseDuration; t += Time.unscaledDeltaTime)
        {
            float p = t / JellyMotion.CloseDuration;
            Vector2 s = JellyMotion.Close(p);
            _panel.localScale = new Vector3(s.x, s.y, 1f);
            _group.alpha = JellyMotion.CloseAlpha(p);
            yield return null;
        }
        _group.alpha = 0f;
    }

    // 연출이 끝나면 팝업이 다시 열리고 버튼을 풀 수 있다. 별·골드·최고 기록은 다시 재생하지 않는다.
    public IEnumerator ReturnAndUnlock()
    {
        for (float t = 0f; t < JellyMotion.OpenDuration; t += Time.unscaledDeltaTime)
        {
            float p = t / JellyMotion.OpenDuration;
            Vector2 s = JellyMotion.Open(p);
            _panel.localScale = new Vector3(s.x, s.y, 1f);
            _group.alpha = Mathf.Clamp01(t / 0.12f);
            yield return null;
        }
        _panel.localScale = Vector3.one;
        _group.alpha = 1f;
        Unlock();
    }

    public void Unlock()
    {
        _locked = false;
        // 별·골드 연출 중에는 Play가 끝에서 푼다. 이미 열려 있으면 바로 푼다.
        if (_routine == null) _group.interactable = true;
    }

    // 별과 "최고 기록!" 문구가 0에서 튀어나온다.
    private static IEnumerator Pop(RectTransform target)
    {
        for (float t = 0f; t < StarPopDuration; t += Time.unscaledDeltaTime)
        {
            target.localScale = Vector3.one * JellyMotion.Pop(t / StarPopDuration);
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    private static IEnumerator WaitUnscaled(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
    }
}
