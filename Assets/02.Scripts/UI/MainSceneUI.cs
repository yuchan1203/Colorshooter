using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class MainSceneUI : MonoBehaviour
{
    // GameScene의 EnemySpawner가 참조할 정적 난이도 변수
    public static int SelectedDifficulty { get; private set; } = 1;

    [SerializeField] private Slider _difficultySlider;
    [SerializeField] private Button _startButton;
    [SerializeField] private TextMeshProUGUI _difficultyText; // (선택) 난이도 수치 표시용 텍스트

    private void Start()
    {
        if (_difficultySlider != null)
        {
            _difficultySlider.minValue = 1;
            _difficultySlider.maxValue = 3;
            _difficultySlider.wholeNumbers = true; // 정수 단위로만 조절
            _difficultySlider.onValueChanged.AddListener(OnSliderValueChanged);

            // 초기 슬라이더 값 반영
            OnSliderValueChanged(_difficultySlider.value);
        }

        if (_startButton != null)
        {
            _startButton.onClick.AddListener(OnStartButtonClicked);
        }
    }

    private void OnSliderValueChanged(float value)
    {
        SelectedDifficulty = Mathf.RoundToInt(value);

        if (_difficultyText != null)
        {
            _difficultyText.text = $"난이도 : {SelectedDifficulty}";
        }
    }

    private void OnStartButtonClicked()
    {
        // GameScene 로드 (File > Build Settings에 GameScene이 등록되어 있어야 함)
        SceneManager.LoadScene("GameScene");
    }
}