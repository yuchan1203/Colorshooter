using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

// 메인 화면: 로고, 오른쪽 위 서브 메뉴(환경설정·통계·업적·퀘스트·업그레이드), 하단 스테이지 선택 버튼.
// 배경 도형 놀이(MainSceneAmbient)에서 같은 색 3연속이 나오면 로고 글자를 잠깐 그 색으로 물들인다.
public class MainSceneUI : MonoBehaviour
{
    // 로고 첫 줄 글자와 색. 둘째 줄(SHOOTER)은 흰색이다.
    private static readonly string[] TitleLetters = { "C", "O", "L", "O", "R" };
    private static readonly Color32[] TitleColors =
    {
        new Color32(0x00, 0xFF, 0xFF, 0xFF), new Color32(0xFF, 0x3B, 0x3B, 0xFF), new Color32(0x3B, 0xFF, 0x6B, 0xFF),
        new Color32(0x3B, 0x8C, 0xFF, 0xFF), new Color32(0xFF, 0xE2, 0x3B, 0xFF)
    };

    private const float TitleSize = 130f;       // 로고는 글자 네 단계(UiText) 밖의 그림으로 본다
    private const float SubtitleWhiten = 0.4f;  // 부제 색: 메뉴 바탕색을 흰색 쪽으로 섞는 비율

    private const float TintDuration = 1f;      // 물들었다가 돌아오기까지 전체 시간
    private const float TintInTime = 0.12f;
    private const float TintOutTime = 0.3f;
    private const float TintPunchTime = 0.35f;
    private const float TintPunchScale = 0.06f;

    [FormerlySerializedAs("_startButton")]
    [SerializeField] private Button _stageSelectButton;
    [SerializeField] private RectTransform _titleRoot;

    [Header("서브 메뉴")]
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _statsButton;
    [SerializeField] private Button _achievementButton;
    [SerializeField] private Button _questButton;
    [SerializeField] private Button _upgradeButton;
    [SerializeField] private GameObject _achievementBadge;
    [SerializeField] private GameObject _questBadge;

    [Header("팝업")]
    [SerializeField] private PopupManager _popupManager;
    [SerializeField] private SettingsPopup _settingsPopup;
    [SerializeField] private StatsPopup _statsPopup;
    [SerializeField] private GoalListPopup _questPopup;
    [SerializeField] private GoalListPopup _achievementPopup;
    [SerializeField] private UpgradePopup _upgradePopup;

    [Header("배경")]
    [SerializeField] private MainSceneAmbient _ambient;

    private TMP_Text _gameTitle;
    private TMP_Text _gameSubtitle;
    private Coroutine _tint;

    // 앱을 켜고 메인 화면에 처음 들어올 때 프롤로그를 아직 안 봤으면 먼저 보여 준다(GameDesign 8.9).
    // 등장 연출을 시작하지 않으므로 프롤로그 뒤 메인 화면에서 긴 등장 연출이 나온다. 씬이 바뀌기 전 한 프레임은 화면을 비워 둔다.
    private bool OpenPrologueIfNeeded()
    {
        if (CampaignProgress.PrologueSeen || MainSceneIntro.HasPlayedOnce) return false;

        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
        foreach (Camera camera in FindObjectsByType<Camera>(FindObjectsSortMode.None)) camera.cullingMask = 0;
        SceneManager.LoadScene(CampaignProgress.PrologueSceneName);
        return true;
    }

    private void Start()
    {
        if (OpenPrologueIfNeeded()) return;

        // 서브 메뉴 버튼은 팝업 열기 소리만 내므로 클릭음을 붙이지 않는다.
        UiAudio.AddClick(_stageSelectButton);
        if (_stageSelectButton != null) _stageSelectButton.onClick.AddListener(OnStageSelectClicked);
        if (_settingsButton != null) _settingsButton.onClick.AddListener(OnSettingsClicked);
        if (_statsButton != null) _statsButton.onClick.AddListener(OnStatsClicked);
        if (_achievementButton != null) _achievementButton.onClick.AddListener(OnAchievementClicked);
        if (_questButton != null) _questButton.onClick.AddListener(OnQuestClicked);
        if (_upgradeButton != null) _upgradeButton.onClick.AddListener(OnUpgradeClicked);
        if (_settingsPopup != null) _settingsPopup.ProgressChanged += RefreshStageSelectLabel;
        if (_ambient != null) _ambient.StreakCompleted += OnStreakCompleted;
        GoalTracker.Changed += RefreshBadges;

        // 이전 버전 저장이나 메인 화면 밖에서 바뀐 진행으로 이미 조건을 넘긴 목표를 맞춘다.
        GoalTracker.Evaluate();

        ApplyTheme();
        RefreshStageSelectLabel();
        RefreshBadges();
        MenuMusic.Play();
        PlayEntrance();
    }

    // 로고 글자 → 메뉴 버튼 → 스테이지 선택 버튼 순으로 등장한다(GameDesign 8.1).
    private void PlayEntrance()
    {
        MainSceneIntro intro = gameObject.AddComponent<MainSceneIntro>();
        intro.Play(_gameTitle, _gameSubtitle,
            new Component[] { _settingsButton, _statsButton, _achievementButton, _questButton, _upgradeButton, _stageSelectButton });
    }

    // 판·슬라임 모양은 씬에 저장돼 있다. 여기서는 실행 중에만 만들 수 있는 것(글자 밑그림자 재질, 로고)을 입힌다.
    private void ApplyTheme()
    {
        JellyStyle.SetMenuBackground(Camera.main);

        // 메뉴 이름은 배경 위 흰 글자라 메뉴 윤곽색 밑그림자를 깐다.
        foreach (Button button in new[] { _settingsButton, _statsButton, _achievementButton, _questButton, _upgradeButton })
        {
            TMP_Text name = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
            if (name != null) JellyStyle.Label(name, UIRole.Menu);
        }

        if (_stageSelectButton == null) return;
        TMP_Text label = _stageSelectButton.GetComponentInChildren<TMP_Text>(true);
        Transform root = _titleRoot != null ? _titleRoot : _stageSelectButton.transform.parent;
        if (label == null || root == null) return;
        JellyStyle.Label(label, UIRole.Primary);

        // 오른쪽 위 메뉴 열과 겹치지 않도록 로고 폭을 가운데로 좁힌다.
        // 메뉴 열(오른쪽 약 180px)만큼 왼쪽으로 비켜서 남은 폭의 가운데에 둔다.
        _gameTitle = JellyStyle.CreateText(root, "GameTitle", BuildTitle(Color.white, 0f), label.font, TitleSize, Color.white,
            new Vector2(0.5f, 1f), new Vector2(-70f, -380f), new Vector2(700f, 320f));
        Color subtitle = Color.Lerp(GameAssets.UIPalette.Get(UIRole.Menu).Fill, Color.white, SubtitleWhiten);
        _gameSubtitle = JellyStyle.CreateText(root, "GameSubtitle", "색을 빼고 더해서 0으로 만들어라", label.font, UiText.Body,
            subtitle, new Vector2(0.5f, 1f), new Vector2(-70f, -590f), new Vector2(700f, 80f));
    }

    private void RefreshStageSelectLabel()
    {
        if (_stageSelectButton == null) return;

        TMP_Text label = _stageSelectButton.GetComponentInChildren<TMP_Text>(true);
        if (label == null) return;

        // 버튼 글자 크기(제목)는 씬에 정해 두고, 둘째 줄만 작은 글 크기로 줄인다.
        int cleared = Mathf.Min(CampaignProgress.ClearedCount, CampaignProgress.TotalStages);
        label.richText = true;
        label.text = $"스테이지 선택\n<size={UiText.Small:0}>{cleared} / {CampaignProgress.TotalStages} 클리어</size>";
    }

    private void OnDestroy()
    {
        GoalTracker.Changed -= RefreshBadges;
        if (_ambient != null) _ambient.StreakCompleted -= OnStreakCompleted;
    }

    // 글자별 색을 tint 쪽으로 amount(0~1)만큼 섞은 로고 문자열. amount가 0이면 원래 로고다.
    private static string BuildTitle(Color tint, float amount)
    {
        StringBuilder sb = new StringBuilder(160);
        for (int i = 0; i < TitleLetters.Length; i++) AppendColored(sb, TitleLetters[i], Color.Lerp(TitleColors[i], tint, amount));
        sb.Append('\n');
        AppendColored(sb, "SHOOTER", Color.Lerp(Color.white, tint, amount));
        return sb.ToString();
    }

    private static void AppendColored(StringBuilder sb, string text, Color color)
    {
        sb.Append("<color=#").Append(ColorUtility.ToHtmlStringRGB(color)).Append('>').Append(text).Append("</color>");
    }

    // 같은 색 3연속: 로고 글자가 1초 동안 그 색으로 물들었다가 돌아온다(GameDesign 8.8).
    private void OnStreakCompleted(ColorType color)
    {
        if (_gameTitle == null) return;
        if (_tint != null) StopCoroutine(_tint);
        _tint = StartCoroutine(TintTitle(MainSceneAmbient.DisplayColor(color)));
    }

    private IEnumerator TintTitle(Color tint)
    {
        RectTransform rect = _gameTitle.rectTransform;
        for (float t = 0f; t < TintDuration; t += Time.unscaledDeltaTime)
        {
            float amount = Mathf.Min(Mathf.Clamp01(t / TintInTime), Mathf.Clamp01((TintDuration - t) / TintOutTime));
            _gameTitle.text = BuildTitle(tint, amount);

            // 물드는 순간 한 번 살짝 튄다.
            float punch = Mathf.Sin(Mathf.Clamp01(t / TintPunchTime) * Mathf.PI);
            rect.localScale = Vector3.one * (1f + TintPunchScale * punch);
            yield return null;
        }

        _gameTitle.text = BuildTitle(Color.white, 0f);
        rect.localScale = Vector3.one;
        _tint = null;
    }

    // 받을 보상이 있을 때 빨간 점을 켠다. 업그레이드에는 빨간 점이 없다(GameDesign 8.10).
    private void RefreshBadges()
    {
        if (_achievementBadge != null) _achievementBadge.SetActive(GoalTracker.HasClaimable(GoalKind.Achievement));
        if (_questBadge != null) _questBadge.SetActive(GoalTracker.HasClaimable(GoalKind.Quest));
    }

    private void OnSettingsClicked()
    {
        if (_popupManager != null) _popupManager.Open(_settingsPopup);
    }

    private void OnStatsClicked()
    {
        if (_popupManager != null) _popupManager.Open(_statsPopup);
    }

    private void OnQuestClicked()
    {
        if (_popupManager != null) _popupManager.Open(_questPopup);
    }

    private void OnUpgradeClicked()
    {
        if (_popupManager != null) _popupManager.Open(_upgradePopup);
    }

    private void OnAchievementClicked()
    {
        if (_popupManager != null) _popupManager.Open(_achievementPopup);
    }

    private void OnStageSelectClicked()
    {
        // File > Build Settings에 StageSelectScene이 등록되어 있어야 한다.
        SceneManager.LoadScene(CampaignProgress.StageSelectSceneName);
    }
}
