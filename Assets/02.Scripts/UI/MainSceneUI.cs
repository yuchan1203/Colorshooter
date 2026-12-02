using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

// 메인 화면: 로고, 오른쪽 위 서브 메뉴(환경설정·통계·업적·퀘스트), 하단 스테이지 선택 버튼.
public class MainSceneUI : MonoBehaviour
{
    private const string Title =
        "<color=#00FFFF>C</color><color=#FF3B3B>O</color><color=#3BFF6B>L</color>" +
        "<color=#3B8CFF>O</color><color=#FFE23B>R</color>\nSHOOTER";

    [FormerlySerializedAs("_startButton")]
    [SerializeField] private Button _stageSelectButton;
    [SerializeField] private RectTransform _titleRoot;

    [Header("서브 메뉴")]
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _statsButton;
    [SerializeField] private Button _achievementButton;
    [SerializeField] private Button _questButton;
    [SerializeField] private GameObject _achievementBadge;
    [SerializeField] private GameObject _questBadge;

    [Header("팝업")]
    [SerializeField] private PopupManager _popupManager;
    [SerializeField] private SettingsPopup _settingsPopup;
    [SerializeField] private StatsPopup _statsPopup;
    [SerializeField] private GoalListPopup _questPopup;
    [SerializeField] private InfoPopup _infoPopup;

    private void Start()
    {
        if (_stageSelectButton != null) _stageSelectButton.onClick.AddListener(OnStageSelectClicked);
        if (_settingsButton != null) _settingsButton.onClick.AddListener(OnSettingsClicked);
        if (_statsButton != null) _statsButton.onClick.AddListener(OnStatsClicked);
        if (_achievementButton != null) _achievementButton.onClick.AddListener(() => OpenInfo("업적"));
        if (_questButton != null) _questButton.onClick.AddListener(OnQuestClicked);
        if (_settingsPopup != null) _settingsPopup.ProgressChanged += RefreshStageSelectLabel;
        GoalTracker.Changed += RefreshBadges;

        // 이전 버전 저장이나 메인 화면 밖에서 바뀐 진행으로 이미 조건을 넘긴 목표를 맞춘다.
        GoalTracker.Evaluate();

        ApplyTheme();
        RefreshStageSelectLabel();
        RefreshBadges();
    }

    private void ApplyTheme()
    {
        UITheme theme = UIThemeStyle.Theme;
        if (theme == null) return;

        UIThemeStyle.SetMenuBackground();
        if (_stageSelectButton == null) return;

        UIThemeStyle.StyleButton(_stageSelectButton, theme.ButtonGreen);

        TMP_Text label = _stageSelectButton.GetComponentInChildren<TMP_Text>(true);
        Transform root = _titleRoot != null ? _titleRoot : _stageSelectButton.transform.parent;
        if (label == null || root == null) return;

        // 오른쪽 위 메뉴 열과 겹치지 않도록 로고 폭을 가운데로 좁힌다.
        // 메뉴 열(오른쪽 약 180px)만큼 왼쪽으로 비켜서 남은 폭의 가운데에 둔다.
        UIThemeStyle.CreateText(root, "GameTitle", Title, label.font, 130f, Color.white,
            new Vector2(0.5f, 1f), new Vector2(-70f, -380f), new Vector2(700f, 320f));
        UIThemeStyle.CreateText(root, "GameSubtitle", "색을 빼고 더해서 0으로 만들어라", label.font, 38f,
            new Color(0.75f, 0.85f, 1f),
            new Vector2(0.5f, 1f), new Vector2(-70f, -590f), new Vector2(700f, 80f));
    }

    private void RefreshStageSelectLabel()
    {
        if (_stageSelectButton == null) return;

        TMP_Text label = _stageSelectButton.GetComponentInChildren<TMP_Text>(true);
        if (label == null) return;

        int cleared = Mathf.Min(CampaignProgress.ClearedCount, CampaignProgress.TotalStages);
        label.richText = true;
        label.text = $"스테이지 선택\n<size=55%>{cleared} / {CampaignProgress.TotalStages} 클리어</size>";
    }

    private void OnDestroy()
    {
        GoalTracker.Changed -= RefreshBadges;
    }

    // 받을 보상이 있을 때 빨간 점을 켠다.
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

    // 업적 팝업은 6단계에서 전용 팝업으로 바뀐다.
    private void OpenInfo(string menuName)
    {
        if (_popupManager == null || _infoPopup == null) return;

        _infoPopup.SetContent(menuName, "준비 중입니다.");
        _popupManager.Open(_infoPopup);
    }

    private void OnStageSelectClicked()
    {
        // File > Build Settings에 StageSelectScene이 등록되어 있어야 한다.
        SceneManager.LoadScene(CampaignProgress.StageSelectSceneName);
    }
}
