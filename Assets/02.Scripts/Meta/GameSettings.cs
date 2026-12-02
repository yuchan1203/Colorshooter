using UnityEngine;

// 사용자 설정값. 진행 데이터와 달리 진행 초기화로 지워지지 않는다.
public static class GameSettings
{
    private const string SfxVolumeKey = "ColorShooter.Settings.SfxVolume";

    private static float? _sfxVolume;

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
}
