using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 스테이지 선택 화면의 고정 버튼(뒤로, 초기화, 개발용 해금)을 담당한다.
// 스테이지 노드와 스크롤은 StageMapView가 만든다.
public class StageSelectUI : MonoBehaviour
{
    [SerializeField] private StageMapView _map;
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _resetButton;
    [SerializeField] private Button _devUnlockButton;
    [SerializeField] private TMP_Text _devUnlockLabel;

    private void Start()
    {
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
