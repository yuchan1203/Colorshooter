using UnityEngine;

// 사용자 설정값. 진행 데이터와 달리 진행 초기화로 지워지지 않는다.
public static class GameSettings
{
    private const string SfxVolumeKey = "ColorShooter.Settings.SfxVolume";
    private const string BgmVolumeKey = "ColorShooter.Settings.BgmVolume";
    private const string DevModeKey = "ColorShooter.Settings.DevMode";

    private static float? _sfxVolume;
    private static float? _bgmVolume;

    // 개발자 모드는 에디터·디버그 빌드에서만 켤 수 있다. 릴리스 빌드에서는 항상 꺼진 것으로 취급한다.
    public static bool IsDevModeAvailable => Application.isEditor || Debug.isDebugBuild;

    // 켜면 개발용 기능(전체 해금 버튼, 게임 화면의 즉시 클리어 버튼)이 보인다.
    public static bool DevMode
    {
        get => IsDevModeAvailable && PlayerPrefs.GetInt(DevModeKey, 0) == 1;
        set
        {
            if (!IsDevModeAvailable) return;
            PlayerPrefs.SetInt(DevModeKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    // 0 ~ 1. 효과음 전체에 곱해진다.
    public static float SfxVolume
    {
        get
        {
            if (_sfxVolume == null) _sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumeKey, 1f));
            return _sfxVolume.Value;
        }
        set
        {
            _sfxVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(SfxVolumeKey, _sfxVolume.Value);
            PlayerPrefs.Save();
        }
    }

    // 0 ~ 1. 배경음악(MenuMusic)에 곱해지며, 재생 중에도 바로 반영된다.
    public static float BgmVolume
    {
        get
        {
            if (_bgmVolume == null) _bgmVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(BgmVolumeKey, 1f));
            return _bgmVolume.Value;
        }
        set
        {
            _bgmVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(BgmVolumeKey, _bgmVolume.Value);
            PlayerPrefs.Save();
        }
    }
}
