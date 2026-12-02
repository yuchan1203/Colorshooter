using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 환경설정: 배경음악·효과음 볼륨, 진행 초기화(두 번 눌러 확인), 개발자 모드와 개발용 전체 해금, 버전 표시.
public class SettingsPopup : PopupBase
{
    private const float ResetConfirmWindow = 3f;
    private const string ResetLabel = "진행 초기화";
    private const string ResetConfirmLabel = "한 번 더 누르면 초기화";

    [SerializeField] private Slider _bgmSlider;
    [SerializeField] private TMP_Text _bgmValue;
    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private TMP_Text _sfxValue;
    [SerializeField] private Button _resetButton;
    [SerializeField] private TMP_Text _resetLabel;
    [SerializeField] private Button _devModeButton;
    [SerializeField] private TMP_Text _devModeLabel;
    [SerializeField] private Button _devUnlockButton;
    [SerializeField] private TMP_Text _devUnlockLabel;
    [SerializeField] private TMP_Text _version;

    private float _resetArmedUntil = -1f;

    // 진행이 바뀌었을 때(초기화, 개발용 해금) 메인 화면이 표시를 갱신하도록 알린다.
    public event Action ProgressChanged;

    private void Awake()
    {
        SetupVolumeSlider(_bgmSlider, OnBgmChanged);
        SetupVolumeSlider(_sfxSlider, OnSfxChanged);

        if (_resetButton != null) _resetButton.onClick.AddListener(OnResetClicked);
        if (_devModeButton != null) _devModeButton.onClick.AddListener(OnDevModeClicked);
        if (_devUnlockButton != null) _devUnlockButton.onClick.AddListener(OnDevUnlockClicked);
    }

    private static void SetupVolumeSlider(Slider slider, UnityEngine.Events.UnityAction<float> onChanged)
    {
        if (slider == null) return;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.onValueChanged.AddListener(onChanged);
    }

    protected override void OnOpened()
    {
        if (_bgmSlider != null) _bgmSlider.SetValueWithoutNotify(GameSettings.BgmVolume);
        if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        RefreshVolumeLabels();
        DisarmReset();

        if (_devModeButton != null) _devModeButton.gameObject.SetActive(GameSettings.IsDevModeAvailable);
        RefreshDev();

        if (_version != null) _version.text = "v" + Application.version;
    }

    protected override void OnClosed()
    {
        DisarmReset();
    }

    private void Update()
    {
        if (_resetArmedUntil > 0f && Time.unscaledTime > _resetArmedUntil) DisarmReset();
    }

    private void OnBgmChanged(float value)
    {
        GameSettings.BgmVolume = value;
        RefreshVolumeLabels();
    }

    private void OnSfxChanged(float value)
    {
        GameSettings.SfxVolume = value;
        RefreshVolumeLabels();
    }

    private void RefreshVolumeLabels()
    {
        if (_bgmValue != null) _bgmValue.text = Percent(GameSettings.BgmVolume);
        if (_sfxValue != null) _sfxValue.text = Percent(GameSettings.SfxVolume);
    }

    private static string Percent(float volume) => Mathf.RoundToInt(volume * 100f) + "%";

    private void OnResetClicked()
    {
        if (_resetArmedUntil < 0f)
        {
            _resetArmedUntil = Time.unscaledTime + ResetConfirmWindow;
            if (_resetLabel != null) _resetLabel.text = ResetConfirmLabel;
            return;
        }

        DisarmReset();
        CampaignProgress.ResetAll();
        ProgressChanged?.Invoke();
        if (_resetLabel != null) _resetLabel.text = "초기화했습니다";
    }

    private void DisarmReset()
    {
        _resetArmedUntil = -1f;
        if (_resetLabel != null) _resetLabel.text = ResetLabel;
    }

    // 개발자 모드를 끄면 전체 해금도 효과가 사라지므로 진행 표시를 갱신한다.
    private void OnDevModeClicked()
    {
        GameSettings.DevMode = !GameSettings.DevMode;
        RefreshDev();
        ProgressChanged?.Invoke();
    }

    private void OnDevUnlockClicked()
    {
        CampaignProgress.DevUnlockAll = !CampaignProgress.DevUnlockAll;
        RefreshDev();
        ProgressChanged?.Invoke();
    }

    private void RefreshDev()
    {
        bool on = GameSettings.DevMode;
        if (_devModeLabel != null) _devModeLabel.text = on ? "개발자 모드 ON" : "개발자 모드 OFF";

        UITheme theme = UIThemeStyle.Theme;
        if (_devModeButton != null && theme != null)
        {
            ((Image)_devModeButton.targetGraphic).sprite = on ? theme.ButtonGreen : theme.ButtonNavy;
        }

        if (_devUnlockButton != null) _devUnlockButton.gameObject.SetActive(CampaignProgress.IsDevUnlockAvailable);
        if (_devUnlockLabel != null)
        {
            _devUnlockLabel.text = CampaignProgress.DevUnlockAll ? "[DEV] 전체 해금 ON" : "[DEV] 전체 해금 OFF";
        }
    }
}
