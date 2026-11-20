using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainSceneUI : MonoBehaviour
{
    private const string Title =
        "<color=#00FFFF>C</color><color=#FF3B3B>O</color><color=#3BFF6B>L</color>" +
        "<color=#3B8CFF>O</color><color=#FFE23B>R</color>\nSHOOTER";

    [SerializeField] private Button _startButton;

    private void Start()
    {
        if (_startButton != null)
        {
            _startButton.onClick.AddListener(OnStartButtonClicked);
        }

        ApplyTheme();
    }

    private void ApplyTheme()
    {
        UITheme theme = UIThemeStyle.Theme;
        if (theme == null) return;

        UIThemeStyle.SetMenuBackground();
        if (_startButton == null) return;

        UIThemeStyle.StyleButton(_startButton, theme.ButtonGreen);

        TMP_Text label = _startButton.GetComponentInChildren<TMP_Text>(true);
        Transform canvas = _startButton.transform.parent;
        if (label == null || canvas == null) return;

        // 세로 1080 폭에 맞도록 두 줄로 나눈다.
        UIThemeStyle.CreateText(canvas, "GameTitle", Title, label.font, 190f, Color.white,
            new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(1000f, 440f));
        UIThemeStyle.CreateText(canvas, "GameSubtitle", "색을 빼고 더해서 0으로 만들어라", label.font, 46f,
            new Color(0.75f, 0.85f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -740f), new Vector2(1000f, 90f));
    }

    private void OnStartButtonClicked()
    {
        // File > Build Settings에 StageSelectScene이 등록되어 있어야 한다.
        SceneManager.LoadScene(CampaignProgress.StageSelectSceneName);
    }
}
