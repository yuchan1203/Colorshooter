using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 엔딩(GameDesign 8.13): 50번 스테이지를 깨고 처음 한 번, 되찾은 색이 세상으로 돌아가는 네 장면을 보여 주고 마무리 카드를 띄운다.
// 장면 길이는 엔딩 곡(100 BPM)의 마디에 맞춘다. 화면을 누르면 다음 장면, 건너뛰기·Esc는 마무리 카드로 간다.
// 프롤로그처럼 모습은 장면 시간으로 정하고, 물감이 터지는 것처럼 한 번만 생기는 일은 그 시각을 지날 때 한 번 일어난다.
public class EndingDirector : MonoBehaviour
{
    public const float Bar = 2.4f;
    private const float Beat = Bar / 4f;

    public static readonly IReadOnlyList<string> Lines = new[]
    {
        "무지개의 주인이 삼켰던 색을 모두 뱉어 냈어요.",
        "빼앗긴 색이 하나씩 세상으로 돌아갔어요.",
        "색을 돌려준 슬라임들은 색 회수꾼의 친구가 되었어요.",
        "세상은 다시 색으로 가득해요.",
    };

    public static readonly IReadOnlyList<float> SceneDurations = new[] { Bar * 3f, Bar * 5f, Bar * 4f, Bar * 4f };

    private const int KingScene = 0;
    private const int ReturnScene = 1;
    private const int FriendsScene = 2;
    private const int LeaveScene = 3;
    private const int CardScene = 4;

    private static readonly ColorType[] Colors =
        { ColorType.Red, ColorType.Yellow, ColorType.Green, ColorType.Cyan, ColorType.Blue, ColorType.Magenta };
    private const ColorType AllTanks = ColorType.Red | ColorType.Green | ColorType.Blue;
    private const float CoverTime = 0.8f;

    // 장면 1: 무지개의 주인이 첫 마디 가운데부터 박자마다 한 색씩 뱉고, 셋째 마디에 작아진다.
    private static readonly Vector2 KingSpot = new Vector2(0f, 1.2f);
    private const float BurstStart = Bar * 0.5f;
    private const float ShrinkStart = Bar * 2f;
    private const float ShrinkTime = 0.7f;
    private const float KingScale = 2.2f;
    private const float FriendScale = 0.95f;
    private const float BurstRadius = 1.85f;

    // 장면 2: 작아진 왕은 길을 따라 뒤로 흘러가고, 주인공이 달리는 동안 마디마다 다음 막으로 넘어간다.
    private const float KingDriftTime = 2f;
    private const float KingDriftX = 1.5f;
    private const float HideY = -6.5f;
    private const float RunInTime = 1.2f;
    private const float CrossTime = 0.9f;
    private static readonly Vector2 HeroStart = new Vector2(0f, -2f);

    // 장면 3: 슬라임 여섯과 왕이 아래에서 올라와 주인공 둘레에서 함께 뛴다.
    private static readonly Vector2 HeroSpot = new Vector2(0f, -0.6f);
    private static readonly Vector2[] FriendSpots =
        { new Vector2(-1.4f, 1.2f), new Vector2(1.4f, 1.2f), new Vector2(-1.45f, -0.5f), new Vector2(1.45f, -0.5f),
          new Vector2(-1.15f, -2.1f), new Vector2(1.15f, -2.1f), new Vector2(0f, 2.5f) };
    private const float JoinGap = Beat / 2f;
    private const float JoinTime = 1f;
    private const float FriendAlpha = 0.55f;
    private const float HopHeight = 0.28f;
    private const float SwayAmount = 0.22f;

    // 장면 4: 마지막 마디에 주인공이 먼저, 슬라임들이 뒤따라 위로 달려 나간다.
    private const float LeaveStart = Bar * 3f;
    private const float LeaveTime = 1.1f;
    private const float LeaveGap = 0.1f;
    private const float LeaveTop = 7f;

    [SerializeField] private StoryBackground _background;
    [SerializeField] private PlayerLook _hero;
    [SerializeField] private Transform _slimeRoot;
    [SerializeField] private TMP_Text _caption;
    [SerializeField] private CanvasGroup _captionGroup;
    [SerializeField] private Button _skipButton;
    [SerializeField] private Button _tapArea;

    private static bool _replay;

    private readonly List<StorySlime> _friends = new List<StorySlime>();
    private StorySlime _king;
    private StoryCaption _captionView;
    private Image _cover;
    private float _coverAge;
    private int _scene = -1;
    private float _sceneTime;
    private int _nextEvent;
    private bool _heroLeft;
    private bool _leaving;

    public int Scene => _scene;
    public float SceneTime => _sceneTime;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _replay = false;

    // 개발자 모드의 다시 보기: 본 표시를 바꾸지 않고 엔딩을 보여 준 뒤 메인 화면으로 돌아온다.
    public static void Replay()
    {
        _replay = true;
        SceneManager.LoadScene(CampaignProgress.EndingSceneName);
    }

    private void Awake()
    {
        EnemyArtSet art = GameAssets.EnemyArt;
        foreach (ColorType color in Colors) _friends.Add(StorySlime.Create(_slimeRoot, color, new Vector3(0f, HideY, 0f)));
        _king = StorySlime.Create(_slimeRoot, ColorType.White, KingSpot, art != null ? art.FindBoss(BossType.Rainbow) : null);
        _friends.Add(_king);
        foreach (StorySlime friend in _friends)
        {
            friend.SetBodyAlpha(FriendAlpha);
            friend.gameObject.SetActive(false);
        }
        _hero.gameObject.SetActive(false);

        _captionView = new StoryCaption(_caption, _captionGroup);
        UiAudio.AddClick(_skipButton);
        JellyStyle.MakeButton(_skipButton, _skipButton.transform.childCount > 0 ? (RectTransform)_skipButton.transform.GetChild(0) : null);
        _skipButton.onClick.AddListener(OpenCard);
        _tapArea.onClick.AddListener(Next);

        // 결과 팝업에서 넘어온 화면을 하얗게 덮었다가 걷는다.
        _cover = MapUi.NewImage("Cover", _tapArea.transform.parent, null, Color.white);
        MapUi.Stretch(_cover.rectTransform);
    }

    private void Start()
    {
        GameMusic.PlayEnding();
        Juice.Warmup();
        EnterScene(KingScene, 0f);
    }

    // 화면 누름: 다음 장면으로. 마지막 장면이면 마무리 카드로.
    public void Next()
    {
        if (_scene < CardScene) EnterScene(_scene + 1, 0f);
    }

    // 마무리 카드(끝까지 봄·건너뜀). 여기서 본 표시를 남긴다.
    public void OpenCard()
    {
        if (_scene < CardScene) EnterScene(CardScene, 0f);
    }

    private void GoHome()
    {
        if (_leaving) return;
        _leaving = true;
        _replay = false;
        SceneManager.LoadScene(CampaignProgress.MainSceneName);
    }

    private void EnterScene(int scene, float time)
    {
        _scene = scene;
        _sceneTime = time;
        _nextEvent = 0;
        _captionView.Show(scene < Lines.Count ? Lines[scene] : null);

        if (scene == ReturnScene)
        {
            _hero.gameObject.SetActive(true);
            _hero.transform.position = HeroStart;
            _hero.TankOverride = AllTanks;
            _hero.RunIn(RunInTime);
        }
        else if (scene == FriendsScene)
        {
            _hero.FinishRunIn();
            Juice.Sfx(SfxId.NewElement);
        }
        else if (scene == CardScene)
        {
            if (!_replay && !CampaignProgress.EndingSeen)
            {
                CampaignProgress.EndingSeen = true;
                SaveStore.Save();
            }
            _hero.gameObject.SetActive(false);
            _skipButton.gameObject.SetActive(false);
            EndingCard.Open(_skipButton.transform.parent, _caption.font, GoHome);
        }
        Apply();
    }

    private void Update()
    {
        if (_leaving || _scene < 0) return;

        _sceneTime += Time.deltaTime;
        if (_scene < CardScene && _sceneTime >= SceneDurations[_scene]) EnterScene(_scene + 1, _sceneTime - SceneDurations[_scene]);

        RunEvents();
        Apply();
        _captionView.Tick(Time.unscaledDeltaTime);
        UpdateCover(Time.unscaledDeltaTime);

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (_scene < CardScene) OpenCard();
            else GoHome();
        }
    }

    private void UpdateCover(float dt)
    {
        if (!_cover.enabled) return;
        _coverAge += Mathf.Min(dt, 0.1f);
        float p = _coverAge / CoverTime;
        _cover.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(p));
        _cover.enabled = p < 1f;
    }

    // ── 한 번만 생기는 일 ──

    private void RunEvents()
    {
        switch (_scene)
        {
            case KingScene:
                while (_nextEvent < Colors.Length && _sceneTime >= BurstStart + Beat * _nextEvent) SpitColor(_nextEvent++);
                if (_nextEvent == Colors.Length && _sceneTime >= ShrinkStart)
                {
                    _nextEvent++;
                    Juice.PaintBurst(KingSpot, Color.white, 2f);
                    Juice.Sfx(SfxId.ShellBreak);
                }
                break;
            case ReturnScene:
                while (_nextEvent < CampaignProgress.TotalActs && _sceneTime >= Bar * _nextEvent) ReturnColor(_nextEvent++);
                break;
            case LeaveScene:
                if (_heroLeft || _sceneTime < LeaveStart) break;
                _heroLeft = true;
                _hero.RunOut(LeaveTime);
                break;
        }
    }

    // 왕 둘레에서 색 하나가 터진다. 위에서부터 시계 방향으로 돌고, 음이 점점 오른다.
    private void SpitColor(int index)
    {
        float angle = Mathf.PI * 0.5f - index * 2f * Mathf.PI / Colors.Length;
        Vector2 at = KingSpot + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * BurstRadius;
        Juice.PaintBurst(at, Colors[index].ToColor());
        Juice.Sfx(SfxId.Kill, 1f + 0.08f * index, 0.8f);
    }

    // 막이 넘어갈 때 그 막의 색이 터진다(마지막 무지개 하늘은 여섯 색 모두).
    private void ReturnColor(int act)
    {
        _background.Preload(Mathf.Min(act + 2, CampaignProgress.TotalActs));
        if (act == 0) return;

        Juice.Sfx(SfxId.Kill, 1f + 0.1f * act, 0.8f);
        if (act == CampaignProgress.TotalActs - 1)
        {
            for (int i = 0; i < Colors.Length; i++)
            {
                float angle = i * 2f * Mathf.PI / Colors.Length;
                Juice.PaintBurst(new Vector2(Mathf.Cos(angle) * 1.6f, 1.2f + Mathf.Sin(angle) * 1.6f), Colors[i].ToColor());
            }
            return;
        }

        Color color = ActColor(act).ToColor();
        Juice.PaintBurst(new Vector2(-1.4f, 1.9f), color, 1.5f);
        Juice.PaintBurst(new Vector2(1.4f, 0.7f), color, 1.2f);
    }

    // 초원 초록, 꿀빛 언덕 노랑, 밤하늘 파랑
    private static ColorType ActColor(int act) => act == 1 ? ColorType.Green : act == 2 ? ColorType.Yellow : ColorType.Blue;

    // ── 장면 시간으로 정해지는 모습 ──

    private void Apply()
    {
        ApplyBackground();
        ApplyKing();
        if (_scene >= FriendsScene) ApplyFriends();

        if (_scene == FriendsScene || (_scene == LeaveScene && !_heroLeft))
        {
            float p = _scene == FriendsScene ? Smooth(_sceneTime / Bar) : 1f;
            _hero.transform.position = Vector2.Lerp(HeroStart, HeroSpot, p) + Vector2.right * (Sway(0f) * p);
        }
    }

    private void ApplyBackground()
    {
        int last = CampaignProgress.TotalActs;
        if (_scene == KingScene)
        {
            _background.Set(1, 1, 0f);
        }
        else if (_scene == ReturnScene)
        {
            int act = Mathf.Min(Mathf.FloorToInt(_sceneTime / Bar), last - 1);
            _background.Set(Mathf.Max(1, act), act + 1, Smooth((_sceneTime - act * Bar) / CrossTime));
        }
        else
        {
            _background.Set(last, last, 0f);
        }
    }

    // 장면 1·2의 왕. 장면 3부터는 친구들과 함께 ApplyFriends가 움직인다.
    private void ApplyKing()
    {
        if (_scene > ReturnScene)
        {
            _king.SetScale(FriendScale);
            _king.SetPartsAlpha(0f);
            _king.SetBodyAlpha(FriendAlpha);
            _king.SetEyesShut(false);
            return;
        }

        float shrink = _scene > KingScene ? 1f : Mathf.Clamp01((_sceneTime - ShrinkStart) / ShrinkTime);
        float beat = (_sceneTime - BurstStart) / Beat;
        bool spitting = _scene == KingScene && beat >= 0f && beat < Colors.Length;
        float pulse = spitting ? 0.14f * (1f - Mathf.Repeat(beat, 1f)) : 0f;
        _king.SetScale(Mathf.Lerp(KingScale, FriendScale, 1f - (1f - shrink) * (1f - shrink)) + pulse * KingScale);
        _king.SetPartsAlpha(1f - shrink);
        _king.SetBodyAlpha(Mathf.Lerp(1f, FriendAlpha, shrink));
        _king.SetEyesShut(shrink < 1f);

        float drift = _scene == KingScene ? 0f : Mathf.Clamp01(_sceneTime / KingDriftTime);
        _king.Place(new Vector3(KingSpot.x + KingDriftX * Smooth(drift * 2f), Mathf.Lerp(KingSpot.y, HideY, drift * drift), 0f), 0f);
        _king.gameObject.SetActive(drift < 1f);
    }

    private void ApplyFriends()
    {
        for (int i = 0; i < _friends.Count; i++)
        {
            float join = _scene == FriendsScene ? Mathf.Clamp01((_sceneTime - i * JoinGap) / JoinTime) : 1f;
            float leave = _scene == CardScene ? 1f
                : _scene == LeaveScene ? Mathf.Clamp01((_sceneTime - LeaveStart - 0.2f - i * LeaveGap) / LeaveTime) : 0f;
            StorySlime friend = _friends[i];
            friend.gameObject.SetActive(join > 0f && leave < 1f);

            Vector2 spot = FriendSpots[i];
            float y = Mathf.LerpUnclamped(HideY, spot.y, JellyMotion.BackOut(join));
            y = Mathf.Lerp(y, LeaveTop, leave * leave);
            // 한 박자에 한 번 뛰고, 좌우 슬라임은 반 박자 엇갈린다.
            float hop = Mathf.Abs(Mathf.Sin(Mathf.PI * (_sceneTime / Beat + (i % 2) * 0.5f))) * HopHeight;
            friend.Place(new Vector3(spot.x + Sway(i * 0.35f), y, 0f), hop);
        }
    }

    // 두 마디에 한 번 좌우로 흔들린다. 장면 3과 4의 길이가 두 마디의 배수라 장면이 바뀌어도 이어진다.
    private float Sway(float phase) => Mathf.Sin(Mathf.PI * _sceneTime / Bar - phase) * SwayAmount;

    private static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }
}
