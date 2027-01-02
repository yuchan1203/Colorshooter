using UnityEngine;
using UnityEngine.SceneManagement;

// 게임 화면 배경음악(GameDesign 8.1). 다시 도전·다음 스테이지에서 끊기지 않도록 씬이 바뀌어도 남고,
// 메뉴 씬이 열리면 작아지며 사라진다. StageManager가 인트로를 시작할 때 Attach()를 부른다.
// 막마다 일반 곡 두 곡을 번갈아 쓰고, 보스가 나오면 보스 곡으로 넘어간다(막 보스는 보스 곡 1, 중간 보스는 보스 곡 2).
// 곡마다 재생기를 따로 두어, 보스 곡이 도는 동안 멈춘 일반 곡은 다음 스테이지에서 이어서 튼다.
// 클립은 SoundSet 에셋(GameAssets에서 참조)의 게임 곡이며, 없으면 소리 없이 넘어간다. 볼륨은 GameSettings.BgmVolume을 바로 따른다.
public class GameMusic : MonoBehaviour
{
    // 곡마다 기본 볼륨(일반 1, 일반 2, 보스 1, 보스 2, 최종 보스, 엔딩 순서로 SoundSet과 같다).
    // 메뉴 곡(0.5)과 같은 음량으로 들리게 잰 값이다(가져오기 정규화 뒤 통합 음량).
    private static readonly float[] Tracks = { 0.46f, 0.425f, 0.52f, 0.427f, 0.599f, 0.429f };
    private const int BossTrackOffset = 2;
    private const int FinalBossTrack = 4;       // 마지막 스테이지(50번)의 보스
    private const int EndingTrack = 5;          // 캠페인 클리어 결과 화면
    private const float EndingDelay = 3f;       // 캠페인 클리어 팡파레(약 3.3초)가 끝난 뒤에 커지기 시작한다

    private const float FadeInTime = 1.5f;      // 인트로에서 커지며 시작
    private const float CrossfadeTime = 1f;     // 막이 바뀌거나 보스가 나올 때
    private const float StopTime = 0.3f;        // 클리어·게임오버
    private const float LeaveTime = 0.6f;       // 메뉴로 돌아갈 때
    private const float EndingSceneFadeTime = 0.3f; // 엔딩 씬은 장면을 곡의 마디에 맞추므로 첫 박부터 들리게 빨리 켠다
    private const float PausedLevel = 0.3f;
    private const float PauseFadeTime = 0.2f;
    private const float MaxFrameTime = 0.1f;

    private static GameMusic _instance;

    private class Track
    {
        public AudioSource Source;
        public float Volume;
        public float Fade;
        public bool Started;
        public bool FadingIn;   // 다른 곡 없이 처음 커지는 중(크로스페이드보다 천천히)
    }

    private readonly Track[] _tracks = new Track[Tracks.Length];
    private readonly bool[] _missing = new bool[Tracks.Length];
    private StageManager _stage;
    private int _stageIndex;
    private float _pauseLevel = 1f;
    private float _clearAge;    // 캠페인 클리어 상태가 된 뒤 지난 시간(실제 시간)
    private bool _leaving;
    private bool _endingScene;  // 엔딩 씬(StageManager가 없다)에서 엔딩 곡을 트는 중

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _instance = null;

    public static void Attach(StageManager stage, int stageIndex)
    {
        EnsureInstance();
        _instance._stage = stage;
        _instance._stageIndex = stageIndex;
        _instance._leaving = false;
        _instance._endingScene = false;
    }

    // 엔딩 씬(GameDesign 8.13)에서 엔딩 곡을 처음부터 튼다. 다른 씬이 열리면 작아지며 사라진다.
    public static void PlayEnding()
    {
        EnsureInstance();
        _instance._leaving = false;
        _instance._endingScene = true;
    }

    private static void EnsureInstance()
    {
        if (_instance != null) return;
        GameObject obj = new GameObject("GameMusic");
        DontDestroyOnLoad(obj);
        _instance = obj.AddComponent<GameMusic>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && scene.name != CampaignProgress.GameSceneName) _leaving = true;
    }

    // 지금 들려야 할 곡. -1이면 모두 줄인다.
    private int DesiredTrack(out float fadeTime)
    {
        fadeTime = CrossfadeTime;
        if (_leaving)
        {
            fadeTime = LeaveTime;
            return -1;
        }

        if (_endingScene)
        {
            fadeTime = EndingSceneFadeTime;
            return EndingTrack;
        }

        int act = _stageIndex / CampaignProgress.StagesPerAct;
        switch (_stage.State)
        {
            case GameState.StageClear:
            case GameState.GameOver:
                fadeTime = StopTime;
                return -1;
            case GameState.CampaignClear:
                // 팡파레가 들리도록 먼저 멈추고, 끝난 뒤 엔딩 곡이 커진다(GameDesign 8.1). 엔딩 장면을 앞두었으면 그 장면에서 처음부터 튼다.
                fadeTime = StopTime;
                return !_stage.EndingPending && _clearAge >= EndingDelay ? EndingTrack : -1;
            case GameState.Playing:
                if (BossEnemy.Current != null)
                {
                    // 마지막 스테이지(50번)는 최종 보스 곡, 막 보스(10·20·…번)는 보스 곡 1, 중간 보스(5·15·…번)는 보스 곡 2(GameDesign 8.1)
                    if (_stageIndex + 1 == CampaignProgress.TotalStages) return FinalBossTrack;
                    return BossTrackOffset + (CampaignProgress.IsMidBossNumber(_stageIndex + 1) ? 1 : 0);
                }
                break;
        }
        return act % 2;
    }

    private void Update()
    {
        // 씬을 옮기는 사이(StageManager가 없을 때)에는 지금 상태를 그대로 둔다.
        if (_stage == null && !_leaving && !_endingScene) return;

        // 씬을 불러온 첫 프레임은 간격이 커서 페이드가 건너뛰어지므로 한 프레임 몫을 제한한다.
        float dt = Mathf.Min(Time.unscaledDeltaTime, MaxFrameTime);
        _clearAge = _stage != null && _stage.State == GameState.CampaignClear ? _clearAge + dt : 0f;
        int desired = DesiredTrack(out float fadeTime);
        bool anyAudible = false;

        for (int i = 0; i < _tracks.Length; i++)
        {
            Track track = _tracks[i];
            bool wanted = i == desired;
            if (track == null)
            {
                if (!wanted || _missing[i]) continue;
                track = _tracks[i] = CreateTrack(i);
                if (track == null)
                {
                    _missing[i] = true;
                    continue;
                }
            }

            if (wanted && !track.Source.isPlaying)
            {
                // 보스 곡·엔딩 곡은 나올 때마다 처음부터, 일반 곡은 멈춘 자리부터 튼다.
                if (!track.Started || i >= BossTrackOffset) track.Source.Play();
                else track.Source.UnPause();
                track.Started = true;
                track.FadingIn = track.Fade <= 0f && !AnyOtherAudible(i);
            }
            if (!wanted || track.Fade >= 1f) track.FadingIn = false;

            float time = track.FadingIn && !_endingScene ? FadeInTime : fadeTime;
            track.Fade = Mathf.MoveTowards(track.Fade, wanted ? 1f : 0f, dt / time);
            if (!wanted && track.Fade <= 0f && track.Source.isPlaying) track.Source.Pause();
            if (track.Fade > 0f) anyAudible = true;
        }

        bool paused = _stage != null && _stage.IsPaused;
        _pauseLevel = Mathf.MoveTowards(_pauseLevel, paused ? PausedLevel : 1f, dt / PauseFadeTime * (1f - PausedLevel));

        foreach (Track track in _tracks)
        {
            if (track != null) track.Source.volume = track.Volume * track.Fade * _pauseLevel * GameSettings.BgmVolume;
        }

        if (_leaving && !anyAudible) Destroy(gameObject);
    }

    private bool AnyOtherAudible(int index)
    {
        for (int i = 0; i < _tracks.Length; i++)
        {
            if (i != index && _tracks[i] != null && _tracks[i].Fade > 0f) return true;
        }
        return false;
    }

    private Track CreateTrack(int index)
    {
        AudioClip clip = GameAssets.Sounds != null ? GameAssets.Sounds.GameBgm(index) : null;
        if (clip == null) return null;

        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.loop = true;
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.priority = 0;   // 효과음이 몰려도 배경음악이 밀리지 않게 한다
        source.volume = 0f;
        return new Track { Source = source, Volume = Tracks[index] };
    }
}
