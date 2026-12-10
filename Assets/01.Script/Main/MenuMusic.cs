using UnityEngine;
using UnityEngine.SceneManagement;

// 메뉴 화면(메인, 스테이지 선택) 배경음악. 두 화면을 오가는 동안 끊기지 않도록 씬이 바뀌어도 남고,
// 게임 화면이 열리면 소리를 줄이며 사라진다. 메뉴 씬의 UI 스크립트가 시작할 때 Play()를 부른다.
// 클립은 SoundSet 에셋(GameAssets에서 참조)의 메뉴 곡이며, 없으면 소리 없이 넘어간다. 볼륨은 GameSettings.BgmVolume을 바로 따른다.
public class MenuMusic : MonoBehaviour
{
    private const float BaseVolume = 0.5f;
    private const float FadeInDuration = 1.5f;
    private const float FadeOutDuration = 0.6f;

    private static MenuMusic _instance;

    private AudioSource _source;
    private float _fade;
    private bool _stopping;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _instance = null;

    // 이미 재생 중이면 그대로 이어서 튼다.
    public static void Play()
    {
        if (_instance != null)
        {
            _instance._stopping = false;
            return;
        }

        AudioClip clip = GameAssets.Sounds != null ? GameAssets.Sounds.MenuBgm : null;
        if (clip == null) return;

        GameObject obj = new GameObject("MenuMusic");
        DontDestroyOnLoad(obj);
        _instance = obj.AddComponent<MenuMusic>();
        _instance.Begin(clip);
    }

    private void Begin(AudioClip clip)
    {
        _source = gameObject.AddComponent<AudioSource>();
        _source.clip = clip;
        _source.loop = true;
        _source.playOnAwake = false;
        _source.spatialBlend = 0f;
        _source.priority = 0;   // 효과음이 몰려도 배경음악이 밀리지 않게 한다
        _source.volume = 0f;
        _source.Play();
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

    private static bool IsMenuScene(string sceneName) =>
        sceneName == CampaignProgress.MainSceneName || sceneName == CampaignProgress.StageSelectSceneName ||
        sceneName == CampaignProgress.PrologueSceneName;

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && !IsMenuScene(scene.name)) _stopping = true;
    }

    private void Update()
    {
        if (_source == null) return;

        // 씬을 불러온 첫 프레임은 간격이 커서 페이드가 건너뛰어지므로 한 프레임 몫을 제한한다.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
        _fade = _stopping
            ? Mathf.MoveTowards(_fade, 0f, dt / FadeOutDuration)
            : Mathf.MoveTowards(_fade, 1f, dt / FadeInDuration);

        if (_stopping && _fade <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        _source.volume = BaseVolume * _fade * GameSettings.BgmVolume;
    }
}
