using UnityEngine;

// 사용자 설정값. 진행 데이터와 달리 진행 초기화로 지워지지 않는다.
// 볼륨은 슬라이더를 끄는 동안 자주 바뀌므로 값만 바꾸고, 저장(Save)은 환경설정이 손을 뗄 때와 닫을 때 부른다.
// 켜기/끄기 설정은 바꿀 때 바로 저장한다.
public static class GameSettings
{
    private const string SfxVolumeKey = "ColorShooter.Settings.SfxVolume";
    private const string BgmVolumeKey = "ColorShooter.Settings.BgmVolume";
    private const string DevModeKey = "ColorShooter.Settings.DevMode";
    private const string DevClearButtonKey = "ColorShooter.Settings.DevClearButton";
    private const string DevPaceDisplayKey = "ColorShooter.Settings.DevPaceDisplay";
    private const string ScreenShakeKey = "ColorShooter.Settings.ScreenShake";
    private const string ShowKeyCapsKey = "ColorShooter.Settings.ShowKeyCaps";

    // 볼륨은 5% 단위(20칸)로 맞춘다.
    public const int VolumeSteps = 20;

    private static float? _sfxVolume;
    private static float? _bgmVolume;
    private static bool? _screenShake;
    private static bool? _showKeyCaps;

    // 도메인 리로드가 꺼져 있어도 플레이를 시작할 때마다 저장에서 다시 읽는다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _sfxVolume = null;
        _bgmVolume = null;
        _screenShake = null;
        _showKeyCaps = null;
    }

#if UNITY_EDITOR
    // 에디터에서 릴리스 빌드 화면(개발자 항목 없음)을 확인할 때만 켠다. 저장하지 않는다.
    public static bool EditorSimulateRelease;
#endif

    // 개발자 모드는 에디터·디버그 빌드에서만 켤 수 있다. 릴리스 빌드에서는 항상 꺼진 것으로 취급한다.
    public static bool IsDevModeAvailable
    {
        get
        {
#if UNITY_EDITOR
            if (EditorSimulateRelease) return false;
#endif
            return Application.isEditor || Debug.isDebugBuild;
        }
    }

    // 켜면 개발용 기능(스테이지 전체 해금, 게임 화면의 즉시 클리어 버튼·진행 속도 표시)을 쓸 수 있다.
    public static bool DevMode
    {
        get => IsDevModeAvailable && SaveStore.GetInt(DevModeKey, 0) == 1;
        set
        {
            if (!IsDevModeAvailable) return;
            SetBool(DevModeKey, value);
        }
    }

    // 개발자 모드일 때 게임 화면 오른쪽 위에 [DEV] 클리어 버튼을 보일지. 기본은 보인다.
    public static bool DevClearButton
    {
        get => SaveStore.GetInt(DevClearButtonKey, 1) == 1;
        set => SetBool(DevClearButtonKey, value);
    }

    // 개발자 모드일 때 게임 화면에 진행 속도 보정 값([DEV] 속도·지표)을 보일지. 기본은 보인다.
    // 보정을 눈치채는지 확인하며 플레이할 때는 끈다.
    public static bool DevPaceDisplay
    {
        get => SaveStore.GetInt(DevPaceDisplayKey, 1) == 1;
        set => SetBool(DevPaceDisplayKey, value);
    }

    // 피격·처치 때 카메라 흔들림. 멀미나 눈 피로가 있는 사람을 위해 끌 수 있다. 기본은 켜짐.
    public static bool ScreenShake
    {
        get
        {
            if (_screenShake == null) _screenShake = SaveStore.GetInt(ScreenShakeKey, 1) == 1;
            return _screenShake.Value;
        }
        set
        {
            _screenShake = value;
            SetBool(ScreenShakeKey, value);
        }
    }

    // PC용 키보드 키 가이드(KeyCapView: 발사 버튼 옆 J/K/L, 일시정지 팝업의 ESC/R/Q)를 보일지. 기본은 꺼짐.
    // 켜면 키보드가 없어도 보인다(켜고 끄는 것은 사용자가 정한다).
    public static bool ShowKeyCaps
    {
        get
        {
            if (_showKeyCaps == null) _showKeyCaps = SaveStore.GetInt(ShowKeyCapsKey, 0) == 1;
            return _showKeyCaps.Value;
        }
        set
        {
            _showKeyCaps = value;
            SetBool(ShowKeyCapsKey, value);
        }
    }

    // 0 ~ 1. 효과음 전체에 곱해진다.
    public static float SfxVolume
    {
        get
        {
            if (_sfxVolume == null) _sfxVolume = Mathf.Clamp01(SaveStore.GetFloat(SfxVolumeKey, 1f));
            return _sfxVolume.Value;
        }
        set
        {
            _sfxVolume = Mathf.Clamp01(value);
            SaveStore.SetFloat(SfxVolumeKey, _sfxVolume.Value);
        }
    }

    // 0 ~ 1. 배경음악(MenuMusic)에 곱해지며, 재생 중에도 바로 반영된다.
    public static float BgmVolume
    {
        get
        {
            if (_bgmVolume == null) _bgmVolume = Mathf.Clamp01(SaveStore.GetFloat(BgmVolumeKey, 1f));
            return _bgmVolume.Value;
        }
        set
        {
            _bgmVolume = Mathf.Clamp01(value);
            SaveStore.SetFloat(BgmVolumeKey, _bgmVolume.Value);
        }
    }

    public static void Save() => SaveStore.Save();

    private static void SetBool(string key, bool value)
    {
        SaveStore.SetInt(key, value ? 1 : 0);
        SaveStore.Save();
    }
}
