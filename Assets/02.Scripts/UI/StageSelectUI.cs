using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 스테이지 선택 화면. 10개 슬롯의 상태(잠김/준비 중/플레이 가능/클리어)를 표시한다.
public class StageSelectUI : MonoBehaviour
{
    [SerializeField] private CampaignConfig _campaign;
    [SerializeField] private Button[] _stageButtons;
    [SerializeField] private TMP_Text[] _stageLabels;
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _resetButton;
    [SerializeField] private GridLayoutGroup _grid;
    [SerializeField] private Button _devUnlockButton;
    [SerializeField] private TMP_Text _devUnlockLabel;

    [Header("Colors")]
    [SerializeField] private Color _playableColor = new Color(0.85f, 0.9f, 1f);
    [SerializeField] private Color _clearedColor = new Color(0.55f, 1f, 0.65f);
    [SerializeField] private Color _disabledColor = new Color(0.35f, 0.35f, 0.4f);
    [SerializeField] private Color _enabledTextColor = new Color(0.08f, 0.08f, 0.15f);
    [SerializeField] private Color _disabledTextColor = new Color(0.8f, 0.8f, 0.85f);

    // 가로 화면은 5열 x 2행, 세로 화면은 2열 x 5행으로 배치한다.
    private void ApplyLayout()
    {
        if (_grid == null) return;

        bool landscape = Screen.width > Screen.height;
        int columns = landscape ? 5 : 2;
        int rows = Mathf.CeilToInt(_stageButtons.Length / (float)columns);
        Vector2 cell = landscape ? new Vector2(320f, 300f) : new Vector2(440f, 240f);
        Vector2 spacing = new Vector2(20f, 20f);

        _grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        _grid.constraintCount = columns;
        _grid.cellSize = cell;
        _grid.spacing = spacing;

        RectTransform rect = (RectTransform)_grid.transform;
        rect.anchoredPosition = new Vector2(0f, landscape ? 40f : -20f);
        rect.sizeDelta = new Vector2(
            columns * cell.x + (columns - 1) * spacing.x,
            rows * cell.y + (rows - 1) * spacing.y);
    }

    private void Start()
    {
        ApplyLayout();

        for (int i = 0; i < _stageButtons.Length; i++)
        {
            int index = i; // 클로저 캡처용
            _stageButtons[i].onClick.AddListener(() => OnStageClicked(index));
        }

        if (_backButton != null) _backButton.onClick.AddListener(() => SceneManager.LoadScene(CampaignProgress.MainSceneName));
        if (_resetButton != null) _resetButton.onClick.AddListener(OnResetClicked);

        // 개발용 우회 버튼은 에디터/Development Build에서만 보인다.
        if (_devUnlockButton != null)
        {
            _devUnlockButton.gameObject.SetActive(CampaignProgress.IsDevUnlockAvailable);
            _devUnlockButton.onClick.AddListener(OnDevUnlockClicked);
        }

        Refresh();
    }

    private void OnDevUnlockClicked()
    {
        CampaignProgress.DevUnlockAll = !CampaignProgress.DevUnlockAll;
        Refresh();
    }

    private void Refresh()
    {
        if (_devUnlockLabel != null)
        {
            _devUnlockLabel.text = CampaignProgress.DevUnlockAll ? "[DEV] 전체 해금 ON" : "[DEV] 전체 해금 OFF";
        }

        for (int i = 0; i < _stageButtons.Length; i++)
        {
            StageConfig stage = _campaign != null ? _campaign.GetStage(i) : null;
            Button button = _stageButtons[i];
            Image image = button.GetComponent<Image>();
            string label;
            Color color;
            bool interactable;

            if (stage == null)
            {
                label = $"{i + 1}\n준비 중";
                color = _disabledColor;
                interactable = false;
            }
            else if (!CampaignProgress.IsUnlocked(i))
            {
                label = $"{i + 1}\n잠김";
                color = _disabledColor;
                interactable = false;
            }
            else if (CampaignProgress.IsCleared(i))
            {
                label = $"{i + 1}\n{stage.StageName}\nCLEAR  {CampaignProgress.GetBestScore(i)}";
                color = _clearedColor;
                interactable = true;
            }
            else
            {
                label = $"{i + 1}\n{stage.StageName}";
                color = _playableColor;
                interactable = true;
            }

            button.interactable = interactable;
            if (image != null) image.color = color;
            if (i < _stageLabels.Length && _stageLabels[i] != null)
            {
                _stageLabels[i].text = label;
                _stageLabels[i].color = interactable ? _enabledTextColor : _disabledTextColor;
            }
        }
    }

    private void OnStageClicked(int index)
    {
        CampaignProgress.SelectedStageIndex = index;
        SceneManager.LoadScene(CampaignProgress.GameSceneName);
    }

    private void OnResetClicked()
    {
        CampaignProgress.ResetAll();
        Refresh();
    }
}
