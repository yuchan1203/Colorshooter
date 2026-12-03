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
    // 개발자 모드의 진행 속도 표시. 적 위에 보이도록 정렬 순서가 높은 별도 Canvas(DevPace) 안에 있다.
    [SerializeField] private TMP_Text _devPaceText;
    [SerializeField] private float _toastDuration = 2f;

    private readonly StringBuilder _builder = new StringBuilder();
    private float _toastTimer;
    private (int Current, int Max) _shownHealth = (-1, -1);
    private (int Boss, bool Shield, int Safe, int Pierce, int Spread, int Slow, int Wild, bool Flipped) _shownEffects;
    private bool _effectsShown;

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
        UIThemeStyle.AddBacking(_devPaceText, theme.Chip, chip, 2f, chipMargin);
        UIThemeStyle.AddBacking(_hintText, theme.BarDark, new Color(1f, 1f, 1f, 0.85f), 1.5f, new Vector4(30f, 12f, 30f, 12f));
        UIThemeStyle.AddBacking(_toastText, theme.PillPurple, Color.white, 1.5f, new Vector4(30f, 0f, 30f, 0f));
        UIThemeStyle.AddBacking(_centerText, theme.PanelLarge, new Color(1f, 1f, 1f, 0.97f), 1f, new Vector4(60f, 60f, 60f, 60f));
    }

    private void HandleBossShellBroken(int shellsLeft)
    {
        ShowToast($"껍질 파괴! 남은 껍질 {shellsLeft}");
    }

    // 빈 값이면 숨긴다(배경은 TextBacking이 함께 숨긴다).
    public void SetDevPace(string text)
    {
        if (_devPaceText == null) return;

        bool show = !string.IsNullOrEmpty(text);
        if (_devPaceText.gameObject.activeSelf != show) _devPaceText.gameObject.SetActive(show);
        if (show) _devPaceText.text = text;
    }

    private void Update()
    {
        UpdateHealthText();
        UpdateEffectText();
        UpdateToast();
    }

    // 값이 바뀐 프레임에만 텍스트를 다시 만든다.
    private void UpdateHealthText()
    {
        if (_playerHealth == null || _hpText == null) return;

        var health = (_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
        if (health == _shownHealth) return;

        _shownHealth = health;
        _hpText.text = $"HP {health.CurrentHealth}/{health.MaxHealth}";
        _hpText.color = Color.Lerp(new Color(1f, 0.35f, 0.35f), Color.white, _playerHealth.HealthRatio);
    }

    // 남은 시간은 0.1초 단위로 표시되므로 그 단위로 변화를 비교한다.
    private static int Tenths(float remaining) => remaining > 0f ? Mathf.RoundToInt(remaining * 10f) + 1 : 0;

    private void UpdateEffectText()
    {
        if (_effectText == null || _playerEffects == null) return;

        BossEnemy boss = BossEnemy.Current;
        var state = (boss != null ? boss.ShellsLeft + 1 : 0, _playerEffects.HasShield,
            Tenths(_playerEffects.SafeZoneRemaining), Tenths(_playerEffects.PierceRemaining),
            Tenths(_playerEffects.SpreadRemaining), Tenths(_playerEffects.SlowRemaining),
            PlayerEffects.WildCharges, GameRules.Flipped);
        if (_effectsShown && state == _shownEffects) return;

        _effectsShown = true;
        _shownEffects = state;
        _builder.Clear();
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
