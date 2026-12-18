using System;
using UnityEngine;

// 효과음·배경음악 클립 목록. GameAssets에서 참조한다. 볼륨과 재생 규칙은 JuiceAudio·MenuMusic·GameMusic 코드에 있다.
// 클립은 미리 불러오기를 꺼 두어(preloadAudioData 0) 이 목록이 로드돼도 소리 데이터는 처음 재생할 때 읽는다.
[CreateAssetMenu(menuName = "ColorShooter/Sound Set", fileName = "SoundSet")]
public class SoundSet : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public SfxId Id;
        public AudioClip Clip;
    }

    [SerializeField] private Entry[] _sfx;

    [Header("배경음악")]
    [SerializeField] private AudioClip _menuBgm;
    [Tooltip("일반 1, 일반 2, 보스 1, 보스 2, 최종 보스, 엔딩 순서")]
    [SerializeField] private AudioClip[] _gameBgm;

    public AudioClip MenuBgm => _menuBgm;

    public AudioClip Sfx(SfxId id)
    {
        if (_sfx == null) return null;
        foreach (Entry entry in _sfx)
        {
            if (entry != null && entry.Id == id) return entry.Clip;
        }
        return null;
    }

    public AudioClip GameBgm(int index) =>
        _gameBgm != null && index >= 0 && index < _gameBgm.Length ? _gameBgm[index] : null;
}
