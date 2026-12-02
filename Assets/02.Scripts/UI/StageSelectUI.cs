using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 고정 버튼(뒤로, 초기화, 개발용 해금)만 담당한다. 노드와 스크롤은 StageMapView가 만든다.
public class StageSelectUI : MonoBehaviour
{
    [SerializeField] private StageMapView _map;
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _resetButton;
    [SerializeField] private Button _devUnlockButton;
    [SerializeField] private TMP_Text _devUnlockLabel;
    [SerializeField] private TMP_Text _title;

    private void Start()
    {
        ApplyTheme();

        if (_backButton != null) _backButton.onClick.AddListener(() => SceneManager.LoadScene(CampaignProgress.MainSceneName));
        if (_resetButton != null) _resetButton.onClick.AddListener(OnResetClicked);

        if (_devUnlockButton != null)
        {
            _devUnlockButton.gameObject.SetActive(CampaignProgress.IsDevUnlockAvailable);
            _devUnlockButton.onClick.AddListener(OnDevUnlockClicked);
        }

        Refresh();

        // 메인 화면에서 넘어왔으면 같은 곡이 이어지고, 게임 화면에서 돌아왔으면 새로 시작한다.
        MenuMusic.Play();
    }

    private void ApplyTheme()
    {
        UITheme theme = UIThemeStyle.Theme;
        if (theme == null) return;

        UIThemeStyle.SetMenuBackground();
        UIThemeStyle.StyleButton(_backButton, theme.ButtonOrange);
        UIThemeStyle.StyleButton(_resetButton, theme.ButtonRed);
        UIThemeStyle.StyleButton(_devUnlockButton, theme.ButtonNavy);

        if (_title != null)
        {
            _title.color = Color.white;
            UIThemeStyle.AddBacking(_title, theme.PillPurple, Color.white, 1f, new Vector4(30f, 0f, 30f, 0f));
        }
    }

    private void OnDevUnlockClicked()
    {
        CampaignProgress.DevUnlockAll = !CampaignProgress.DevUnlockAll;
        Refresh();
    }

    private void OnResetClicked()
    {
        CampaignProgress.ResetAll();
        Refresh();
    }

    private void Refresh()
    {
        if (_devUnlockLabel != null)
        {
            _devUnlockLabel.text = CampaignProgress.DevUnlockAll ? "[DEV] 전체 해금 ON" : "[DEV] 전체 해금 OFF";
        }

        if (_map != null) _map.Refresh();
    }
}
