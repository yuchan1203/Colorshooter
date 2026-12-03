using UnityEngine;
using UnityEngine.UI;

// 화면과 무관하게 쓰는 UI 효과음 재생기. 버튼을 누르자마자 씬을 옮겨도 소리가 끊기지 않도록 씬이 바뀌어도 남는다.
// 게임이 시작될 때 만들어 두어 첫 클릭에 클립을 읽느라 멈칫하지 않는다. 오디오는 timeScale과 무관하게 재생된다(일시정지·게임오버 화면도 소리가 난다).
// 소리 목록과 기본 볼륨은 JuiceAudio 표에 함께 있고, 효과음 볼륨을 따른다. 별 소리처럼 음을 맞춰 올리는 소리가 있어 음높이를 흔들지 않는다.
public class UiAudio : MonoBehaviour
{
    private const int SourceCount = 8;

    private static UiAudio _instance;
    private static bool _quitting;

    private JuiceAudio _audio;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _quitting = false;
        Application.quitting -= OnQuitting;
        Application.quitting += OnQuitting;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Warmup() => _ = Instance;

    private static void OnQuitting() => _quitting = true;

    private static UiAudio Instance
    {
        get
        {
            if (_instance != null) return _instance;
            if (_quitting || !Application.isPlaying) return null;

            GameObject obj = new GameObject("UiAudio");
            DontDestroyOnLoad(obj);
            _instance = obj.AddComponent<UiAudio>();
            return _instance;
        }
    }

    private void Awake()
    {
        _audio = new JuiceAudio(gameObject, SourceCount, 0f);
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    public static void Play(SfxId id, float pitch = 1f, float volume = 1f)
    {
        UiAudio instance = Instance;
        if (instance != null) instance._audio.Play(id, pitch, volume);
    }

    public static void Click() => Play(SfxId.UiClick);

    // 버튼에 기본 클릭음을 붙인다. 자기 소리가 따로 있는 버튼(받기, 시작, 팝업 열기·닫기 등)에는 붙이지 않는다.
    public static void AddClick(Button button)
    {
        if (button != null) button.onClick.AddListener(Click);
    }
}
