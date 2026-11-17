using TMPro;
using UnityEngine;

// 게임 씬 HUD: 체력, 점수, 스테이지 이름, 안내 문구, 중앙 메시지
public class GameHUD : MonoBehaviour
{
    [SerializeField] private HealthComponent _playerHealth;
    [SerializeField] private TMP_Text _hpText;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _stageText;
    [SerializeField] private TMP_Text _hintText;
    [SerializeField] private TMP_Text _centerText;

    private void Update()
    {
        if (_playerHealth != null && _hpText != null)
        {
            _hpText.text = $"HP {_playerHealth.CurrentHealth}/{_playerHealth.MaxHealth}";
        }
    }

    public void SetScore(int score)
    {
        if (_scoreText != null) _scoreText.text = $"SCORE {score}";
    }

    public void SetStage(string text)
    {
        if (_stageText != null) _stageText.text = text;
    }

    public void SetHint(string text)
    {
        if (_hintText != null) _hintText.text = text;
    }

    public void ShowCenter(string text)
    {
        if (_centerText == null) return;
        _centerText.text = text;
        _centerText.gameObject.SetActive(true);
    }

    public void HideCenter()
    {
        if (_centerText != null) _centerText.gameObject.SetActive(false);
    }
}
