using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainSceneUI : MonoBehaviour
{
    [SerializeField] private Button _startButton;

    private void Start()
    {
        if (_startButton != null)
        {
            _startButton.onClick.AddListener(OnStartButtonClicked);
        }
    }

    private void OnStartButtonClicked()
    {
        // File > Build Settings에 StageSelectScene이 등록되어 있어야 한다.
        SceneManager.LoadScene(CampaignProgress.StageSelectSceneName);
    }
}
