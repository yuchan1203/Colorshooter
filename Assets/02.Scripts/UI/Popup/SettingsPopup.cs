using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 환경설정: 효과음 볼륨, 진행 초기화(두 번 눌러 확인), 개발용 전체 해금, 버전 표시.
public class SettingsPopup : PopupBase
{
    private const float ResetConfirmWindow = 3f;
    private const string ResetLabel = "진행 초기화";
    private const string ResetConfirmLabel = "한 번 더 누르면 초기화";

    [SerializeField] private Slider _sfxSlider;
    [SerializeField] private TMP_Text _sfxValue;
    [SerializeField] private Button _resetButton;
    [SerializeField] private TMP_Text _resetLabel;
    [SerializeField] private Button _devUnlockButton;
    [SerializeField] private TMP_Text _devUnlockLabel;
    [SerializeField] private TMP_Text _version;

    private float _resetArmedUntil = -1f;

    // 진행이 바뀌었을 때(초기화, 개발용 해금) 메인 화면이 표시를 갱신하도록 알린다.
    public event Action ProgressChanged;

    private void Awake()
    {
        if (_sfxSlider != null)
        {
            _sfxSlider.minValue = 0f;
            _sfxSlider.maxValue = 1f;
            _sfxSlider.onValueChanged.AddListener(OnSfxChanged);
        }

        if (_resetButton != null) _resetButton.onClick.AddListener(OnResetClicked);
        if (_devUnlockButton != null) _devUnlockButton.onClick.AddListener(OnDevUnlockClicked);
    }

    protected override void OnOpened()
    {
        if (_sfxSlider != null) _sfxSlider.SetValueWithoutNotify(GameSettings.SfxVolume);
        RefreshSfxLabel();
        DisarmReset();

        if (_devUnlockButton != null) _devUnlockButton.gameObject.SetActive(CampaignProgress.IsDevUnlockAvailable);
        RefreshDevUnlockLabel();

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

    private void OnSfxChanged(float value)
    {
        GameSettings.SfxVolume = value;
        RefreshSfxLabel();
    }

    private void RefreshSfxLabel()
    {
        if (_sfxValue != null) _sfxValue.text = Mathf.RoundToInt(GameSettings.SfxVolume * 100f) + "%";
    }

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

    private void OnDevUnlockClicked()
    {
        CampaignProgress.DevUnlockAll = !CampaignProgress.DevUnlockAll;
        RefreshDevUnlockLabel();
        ProgressChanged?.Invoke();
    }

    private void RefreshDevUnlockLabel()
    {
        if (_devUnlockLabel != null)
        {
            _devUnlockLabel.text = CampaignProgress.DevUnlockAll ? "[DEV] 전체 해금 ON" : "[DEV] 전체 해금 OFF";
        }
    }
}
