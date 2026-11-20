using System.Text;
using TMPro;
using UnityEngine;

public class GameHUD : MonoBehaviour
{
    [SerializeField] private HealthComponent _playerHealth;
    [SerializeField] private PlayerEffects _playerEffects;
    [SerializeField] private TMP_Text _hpText;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _stageText;
    [SerializeField] private TMP_Text _hintText;
    [SerializeField] private TMP_Text _centerText;
    [SerializeField] private TMP_Text _effectText;
    [SerializeField] private TMP_Text _toastText;
    [SerializeField] private float _toastDuration = 2f;

    private readonly StringBuilder _builder = new StringBuilder();
    private float _toastTimer;

    private void OnEnable()
    {
        if (_playerEffects != null) _playerEffects.Message += ShowToast;
        BossEnemy.ShellBroken += HandleBossShellBroken;
    }

    private void OnDisable()
    {
        if (_playerEffects != null) _playerEffects.Message -= ShowToast;
        BossEnemy.ShellBroken -= HandleBossShellBroken;
    }

    private void Start()
    {
        ApplyTheme();
    }

    private void ApplyTheme()
    {
        UITheme theme = UIThemeStyle.Theme;
        if (theme == null) return;

        Color chip = new Color(1f, 1f, 1f, 0.95f);
        Vector4 chipMargin = new Vector4(24f, 0f, 24f, 0f);
        UIThemeStyle.AddBacking(_hpText, theme.Chip, chip, 2f, chipMargin);
        UIThemeStyle.AddBacking(_scoreText, theme.Chip, chip, 2f, chipMargin);
        UIThemeStyle.AddBacking(_stageText, theme.Chip, chip, 2f, chipMargin);
        UIThemeStyle.AddBacking(_effectText, theme.Chip, chip, 2f, chipMargin);
        UIThemeStyle.AddBacking(_hintText, theme.BarDark, new Color(1f, 1f, 1f, 0.85f), 1.5f, new Vector4(30f, 12f, 30f, 12f));
        UIThemeStyle.AddBacking(_toastText, theme.PillPurple, Color.white, 1.5f, new Vector4(30f, 0f, 30f, 0f));
        UIThemeStyle.AddBacking(_centerText, theme.PanelLarge, new Color(1f, 1f, 1f, 0.97f), 1f, new Vector4(60f, 60f, 60f, 60f));
    }

    private void HandleBossShellBroken(int shellsLeft)
    {
        ShowToast($"껍질 파괴! 남은 껍질 {shellsLeft}");
    }

    private void Update()
    {
        if (_playerHealth != null && _hpText != null)
        {
            _hpText.text = $"HP {_playerHealth.CurrentHealth}/{_playerHealth.MaxHealth}";
            _hpText.color = Color.Lerp(new Color(1f, 0.35f, 0.35f), Color.white, _playerHealth.HealthRatio);
        }

        UpdateEffectText();
        UpdateToast();
    }

    private void UpdateEffectText()
    {
        if (_effectText == null || _playerEffects == null) return;

        _builder.Clear();
        BossEnemy boss = BossEnemy.Current;
        if (boss != null) _builder.AppendLine($"BOSS 껍질 {boss.ShellsLeft}/{boss.ShellCount}");
        if (_playerEffects.HasShield) _builder.AppendLine("방어막");
        if (_playerEffects.SafeZoneRemaining > 0f)
        {
            _builder.AppendLine($"안전 구역 {_playerEffects.SafeZoneRemaining:0.0}초");
        }
        if (_playerEffects.PierceRemaining > 0f) _builder.AppendLine($"관통 {_playerEffects.PierceRemaining:0.0}초");
        if (_playerEffects.SpreadRemaining > 0f) _builder.AppendLine($"분광 {_playerEffects.SpreadRemaining:0.0}초");
        if (_playerEffects.SlowRemaining > 0f) _builder.AppendLine($"감속 {_playerEffects.SlowRemaining:0.0}초");
        if (PlayerEffects.WildCharges > 0) _builder.AppendLine($"필살탄 x{PlayerEffects.WildCharges}");
        if (GameRules.Flipped) _builder.AppendLine("규칙 반전 중");
        _effectText.text = _builder.ToString();
    }

    private void UpdateToast()
    {
        if (_toastText == null || _toastTimer <= 0f) return;

        _toastTimer -= Time.unscaledDeltaTime;
        if (_toastTimer <= 0f) _toastText.text = string.Empty;
    }

    public void ShowToast(string text)
    {
        if (_toastText == null) return;
        _toastText.text = text;
        _toastTimer = _toastDuration;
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
