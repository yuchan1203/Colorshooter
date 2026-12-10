using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 프롤로그(GameDesign 8.9): 세계관을 네 장면, 약 18초로 보여 주고 메인 화면으로 넘어간다.
// 장면마다 글 한 줄이 아래 어두운 판에 뜬다. 화면을 누르면 다음 장면, 오른쪽 위 건너뛰기는 바로 끝낸다.
// 장면 안의 모습(슬라임 위치, 배경 색, 물감 통)은 장면 시간으로 정하므로 누름으로 장면을 넘겨도 앞 장면이 끝난 모습에서 이어진다.
// 한 번만 생기는 일(주인공 등장, 발사, 터짐)은 장면 시간이 그 시각을 지날 때 한 번 일어난다.
public class PrologueDirector : MonoBehaviour
{
    public static readonly IReadOnlyList<string> Lines = new[]
    {
        "세상은 색으로 가득했어요.",
        "어느 날, 색을 먹는 슬라임들이 세상의 색을 삼켜 버렸어요.",
        "색 회수꾼이 물감 대포를 메고 나섰어요.",
        "같은 색을 맞히면 빼앗긴 색이 돌아와요.",
    };

    public static readonly IReadOnlyList<float> SceneDurations = new[] { 4f, 5f, 5f, 4f };

    // 장면 2: 슬라임 떼가 내려오고, 풍경의 색이 빠지며 슬라임 몸 색이 진해진다.
    private static readonly ColorType[] SlimeColors =
        { ColorType.Red, ColorType.Green, ColorType.Blue, ColorType.Yellow, ColorType.Magenta, ColorType.Cyan };
    private static readonly Vector2[] SlimeSpots =
        { new Vector2(0f, 1.1f), new Vector2(-1.6f, 0.8f), new Vector2(1.6f, 0.8f),
          new Vector2(-1.6f, 2.8f), new Vector2(0f, 3.1f), new Vector2(1.6f, 2.8f) };
    private const float SlimeStartY = 6.5f;
    private const float SlimeDropStart = 0.3f;
    private const float SlimeDropGap = 0.12f;
    private const float SlimeDropTime = 1.1f;
    private const float DrainStart = 1.2f;
    private const float DrainTime = 2.4f;
    private const float SlimeStartAlpha = 0.5f;

    // 장면 3: 주인공이 달려 들어오고 물감 통이 R → R+G → R+G+B로 켜진다.
    private const float RunInTime = 1.2f;
    private const float TankStart = 1.6f;
    private const float TankGap = 0.4f;
    private static readonly ColorType[] TankSteps =
        { ColorType.Red, ColorType.Red | ColorType.Green, ColorType.Red | ColorType.Green | ColorType.Blue };

    // 장면 4: 빨간 탄이 빨간 슬라임을 맞혀 터뜨리고, 빠져나온 빨강이 풍경을 물들인다.
    private const float ShotAt = 0.5f;
    private const float BulletTime = 0.3f;
    private const float StainTime = 0.8f;
    private const float StainRadius = 2.5f;
    private const float StainAlpha = 0.35f;
    private const float BulletScale = 0.5f;

    private const float CaptionFadeOut = 0.15f;
    private const float CaptionFadeIn = 0.25f;

    [SerializeField] private PrologueBackground _background;
    [SerializeField] private PlayerLook _hero;
    [SerializeField] private Transform _slimeRoot;
    [SerializeField] private TMP_Text _caption;
    [SerializeField] private CanvasGroup _captionGroup;
    [SerializeField] private Button _skipButton;
    [SerializeField] private Button _tapArea;

    [Header("내 탄 그림 (Bullet 프리팹과 같다)")]
    [SerializeField] private Sprite _bulletBody;
    [SerializeField] private Sprite _bulletShine;

    private readonly List<PrologueSlime> _slimes = new List<PrologueSlime>();
    private PrologueSlime _target;
    private Transform _bullet;
    private Vector3 _bulletFrom;
    private int _scene = -1;
    private float _sceneTime;
    private int _captionShown = -1;
    private bool _fired;
    private bool _popped;
    private bool _leaving;

    public int Scene => _scene;
    public float SceneTime => _sceneTime;
    public bool IsLeaving => _leaving;

    // 환경설정의 다시 보기: 프롤로그를 보여 준 뒤 메인 화면으로 돌아온다.
    public static void Replay() => SceneManager.LoadScene(CampaignProgress.PrologueSceneName);

    private void Awake()
    {
        for (int i = 0; i < SlimeColors.Length; i++)
        {
            PrologueSlime slime = PrologueSlime.Create(_slimeRoot, SlimeColors[i], new Vector3(SlimeSpots[i].x, SlimeStartY, 0f));
            slime.gameObject.SetActive(false);
            _slimes.Add(slime);
        }
        _target = _slimes[0];
        _bullet = CreateBullet();
        if (_hero != null) _hero.gameObject.SetActive(false);

        if (_captionGroup != null) _captionGroup.alpha = 0f;
        if (_skipButton != null)
        {
            UiAudio.AddClick(_skipButton);
            JellyStyle.MakeButton(_skipButton, _skipButton.transform.childCount > 0 ? (RectTransform)_skipButton.transform.GetChild(0) : null);
            _skipButton.onClick.AddListener(() => Skip());
        }
        if (_tapArea != null) _tapArea.onClick.AddListener(Next);
    }

    private void Start()
    {
        MenuMusic.Play();
        Juice.Warmup();
        EnterScene(0);
    }

    private Transform CreateBullet()
    {
        Transform bullet = new GameObject("Bullet").transform;
        bullet.SetParent(transform, false);
        bullet.localScale = Vector3.one * BulletScale;
        bullet.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = 5;
        SpriteRenderer body = bullet.gameObject.AddComponent<SpriteRenderer>();
        body.sprite = _bulletBody;
        body.color = ColorType.Red.ToColor();

        SpriteRenderer shine = new GameObject("Shine").AddComponent<SpriteRenderer>();
        shine.transform.SetParent(bullet, false);
        shine.sprite = _bulletShine;
        shine.sortingOrder = 1;
        bullet.gameObject.SetActive(false);
        return bullet;
    }

    // 화면 누름: 다음 장면으로. 마지막 장면이면 끝낸다.
    public void Next()
    {
        if (_leaving) return;
        if (_scene >= SceneDurations.Count - 1) Skip();
        else EnterScene(_scene + 1);
    }

    // 끝내기(건너뛰기·마지막 장면 끝). 본 표시를 남기고 메인 화면으로 한 번만 넘어간다. 이미 끝내는 중이면 false.
    public bool Skip()
    {
        if (_leaving) return false;
        _leaving = true;
        CampaignProgress.PrologueSeen = true;
        PlayerPrefs.Save();
        SceneManager.LoadScene(CampaignProgress.MainSceneName);
        return true;
    }

    private void EnterScene(int scene)
    {
        _scene = scene;
        _sceneTime = 0f;

        switch (scene)
        {
            case 1:
                Juice.Sfx(SfxId.NewElement);
                break;
            case 2:
                if (_hero == null) break;
                _hero.gameObject.SetActive(true);
                _hero.RunIn(RunInTime);
                break;
            case 3:
                if (_hero == null) break;
                _hero.FinishRunIn();
                _hero.TankOverride = ColorType.Red;
                break;
        }
        Apply();
    }

    private void Update()
    {
        if (_leaving || _scene < 0) return;

        _sceneTime += Time.deltaTime;
        if (_scene == 3) UpdateShot();
        Apply();
        UpdateCaption(Time.unscaledDeltaTime);

        if (_sceneTime >= SceneDurations[_scene]) Next();
    }

    // 장면 시간으로 정해지는 모습: 슬라임 자리·진하기, 배경 색, 물감 통.
    private void Apply()
    {
        float drain = _scene < 1 ? 0f : _scene == 1 ? Smooth((_sceneTime - DrainStart) / DrainTime) : 1f;
        if (_background != null) _background.SetColorAlpha(1f - drain);

        for (int i = 0; i < _slimes.Count; i++)
        {
            PrologueSlime slime = _slimes[i];
            if (slime == _target && _popped) continue;

            float drop = _scene < 1 ? 0f : _scene == 1 ? Mathf.Clamp01((_sceneTime - SlimeDropStart - i * SlimeDropGap) / SlimeDropTime) : 1f;
            slime.gameObject.SetActive(drop > 0f);
            float y = Mathf.LerpUnclamped(SlimeStartY, SlimeSpots[i].y, EaseOutBack(drop));
            slime.transform.localPosition = new Vector3(SlimeSpots[i].x, y, 0f);
            slime.SetBodyAlpha(Mathf.Lerp(SlimeStartAlpha, 1f, drain));
        }

        if (_hero != null && _scene == 2)
        {
            int step = Mathf.FloorToInt((_sceneTime - TankStart) / TankGap);
            _hero.TankOverride = step < 0 ? ColorType.None : TankSteps[Mathf.Min(step, TankSteps.Length - 1)];
        }
    }

    // 장면 4: 쏘고, 탄이 날아가 맞히고, 빨강이 퍼진다.
    private void UpdateShot()
    {
        if (!_fired && _sceneTime >= ShotAt)
        {
            _fired = true;
            Vector3 muzzle = _hero != null ? _hero.Muzzle.position : Vector3.zero;
            if (_hero != null) _hero.PlayFireKick(ColorType.Red);
            Juice.Fire(muzzle, ColorType.Red);
            _bulletFrom = muzzle;
            _bullet.gameObject.SetActive(true);
        }

        Vector3 target = _target.transform.position;
        if (_fired && !_popped)
        {
            float p = Mathf.Clamp01((_sceneTime - ShotAt) / BulletTime);
            _bullet.position = Vector3.Lerp(_bulletFrom, target, p);
            if (p >= 1f)
            {
                _popped = true;
                _bullet.gameObject.SetActive(false);
                _target.Pop();
                Juice.EnemyKilled(target, ColorType.Red, false, 1);
            }
        }

        if (!_popped || _background == null) return;
        float spread = Mathf.Clamp01((_sceneTime - ShotAt - BulletTime) / StainTime);
        float eased = 1f - (1f - spread) * (1f - spread);
        _background.SetStain(target, ColorType.Red.ToColor(), StainRadius * eased, StainAlpha);
    }

    // 글은 장면이 바뀌면 잠깐 사라졌다가 새 문장으로 나타난다.
    private void UpdateCaption(float dt)
    {
        if (_caption == null || _captionGroup == null) return;

        if (_captionShown != _scene)
        {
            _captionGroup.alpha = Mathf.MoveTowards(_captionGroup.alpha, 0f, dt / CaptionFadeOut);
            if (_captionGroup.alpha > 0f) return;
            _captionShown = _scene;
            _caption.text = Balanced(Lines[_scene]);
        }
        _captionGroup.alpha = Mathf.MoveTowards(_captionGroup.alpha, 1f, dt / CaptionFadeIn);
    }

    // 한 줄에 다 안 들어가면 가운데에 가장 가까운 띄어쓰기에서 줄을 바꾼다(한글이 낱자 단위로 끊기지 않게).
    private string Balanced(string line)
    {
        float width = _caption.rectTransform.rect.width;
        if (width <= 0f || _caption.GetPreferredValues(line).x <= width) return line;

        int best = -1;
        for (int i = 0; i < line.Length; i++)
        {
            if (line[i] != ' ') continue;
            if (best < 0 || Mathf.Abs(i - line.Length / 2) < Mathf.Abs(best - line.Length / 2)) best = i;
        }
        return best < 0 ? line : line.Substring(0, best) + "\n" + line.Substring(best + 1);
    }

    private static float Smooth(float t)
    {
        t = Mathf.Clamp01(t);
        return t * t * (3f - 2f * t);
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.2f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
