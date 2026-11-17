using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 효과음 ID. 클립은 Resources/Sfx/<파일명>.wav 에서 불러오며, 없으면 조용히 건너뛴다.
public enum SfxId
{
    Fire,
    Hit,
    Penalty,
    Deflect,
    Kill,
    ShellBreak,
    BossKill,
    PlayerHit,
    ShieldBreak,
    ItemPickup,
    ItemHeal,
    ItemBomb,
    GameOver,
    StageClear,
    Split,
    LaserWarn,
    LaserFire,
    RuleFlip,
    DashWarn,
    MedicHeal
}

// 인게임 연출(FEEL) 총괄. 파티클, 화면 흔들림, 히트스톱, 콤보, 효과음을 한곳에서 처리한다.
// 씬에 따로 배치할 필요 없이 처음 호출될 때 자동으로 만들어진다. (정적 메서드로 호출)
public class Juice : MonoBehaviour
{
    private static Juice _instance;
    private static bool _quitting;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _quitting = false;
        Application.quitting -= OnQuitting;
        Application.quitting += OnQuitting;
    }

    private static void OnQuitting() => _quitting = true;

    private static Juice Instance
    {
        get
        {
            if (_instance != null) return _instance;
            if (_quitting) return null;
            _instance = new GameObject("Juice").AddComponent<Juice>();
            return _instance;
        }
    }

    // 씬 시작 때 미리 만들어 첫 발사 때 끊기지 않게 한다.
    public static void Warmup() => _ = Instance;

    // ---------- 공개 API ----------

    public static void Fire(Vector2 pos, ColorType color) => Instance?.DoFire(pos, color);
    public static void EnemyHit(Vector2 pos, ColorType newColor) => Instance?.DoEnemyHit(pos, newColor);
    public static void EnemyPenalty(Vector2 pos) => Instance?.DoPenalty(pos);
    public static void Deflect(Vector2 pos) => Instance?.DoDeflect(pos);
    public static void EnemyKilled(Vector2 pos, ColorType color, bool big, bool byItem) => Instance?.DoKilled(pos, color, big, byItem);
    public static void EnemyCrash(Vector2 pos, ColorType color) => Instance?.DoCrash(pos, color);
    public static void ShellBreak(Vector2 pos) => Instance?.DoShellBreak(pos);
    public static void BulletCancel(Vector2 pos, ColorType color) => Instance?.DoBulletCancel(pos, color);
    public static void PlayerHit(Vector2 pos) => Instance?.DoPlayerHit(pos);
    public static void PlayerDeath(Vector2 pos) => Instance?.DoPlayerDeath(pos);
    public static void ShieldBreak(Vector2 pos) => Instance?.DoShieldBreak(pos);
    public static void ItemPickup(ItemType type, Vector2 pos) => Instance?.DoItemPickup(type, pos);
    public static void StageClear() => Instance?.DoStageClear();
    public static void Split(Vector2 pos, ColorType color) => Instance?.DoSplit(pos, color);
    public static void Chameleon(Vector2 pos, ColorType color) => Instance?.DoChameleon(pos, color);
    public static void MedicHeal(Vector2 from, Vector2 to) => Instance?.DoMedicHeal(from, to);
    public static void LaserFire(float x) => Instance?.DoLaserFire(x);
    public static void RuleFlip(bool nowToggle) => Instance?.DoRuleFlip(nowToggle);

    // 이번 스테이지에서 달성한 최대 콤보 (별 평가용)
    public static int MaxCombo => _instance != null ? _instance._maxCombo : 0;
    public static void Sfx(SfxId id, float pitch = 1f, float volume = 1f) => Instance?.PlaySfx(id, pitch, volume);

    // ---------- 설정 ----------

    private const int MaxParticles = 320;
    private const float ComboWindow = 2f;
    private const float HitStopScale = 0.05f;
    private const float MaxShakeOffset = 0.35f;
    private const float MasterVolume = 0.8f;
    private const int SourceCount = 12;

    // 콤보가 쌓일수록 올라가는 음계 (펜타토닉, 반음 단위)
    private static readonly int[] ComboSemitones = { 0, 2, 4, 7, 9, 12 };

    private static readonly string[] SfxFiles =
    {
        "sfx_fire", "sfx_hit", "sfx_penalty", "sfx_deflect", "sfx_kill",
        "sfx_boss_shell_break", "sfx_boss_kill", "sfx_player_hit", "sfx_shield_break",
        "sfx_item_pickup", "sfx_item_heal", "sfx_item_bomb", "sfx_game_over", "sfx_stage_clear",
        "sfx_split", "sfx_laser_warn", "sfx_laser_fire", "sfx_rule_flip", "sfx_dash_warn", "sfx_medic_heal"
    };

    private static readonly float[] SfxVolumes =
    {
        0.45f, 0.7f, 0.8f, 0.6f, 0.8f,
        1f, 1f, 1f, 0.9f,
        0.8f, 0.8f, 1f, 1f, 1f,
        0.8f, 0.7f, 1f, 0.9f, 0.7f, 0.7f
    };

    // ---------- 상태 ----------

    private sealed class Particle
    {
        public Transform T;
        public SpriteRenderer R;
        public Vector2 Vel;
        public float Life, MaxLife, Drag, Scale0, Scale1;
        public Color Color;
    }

    private sealed class Popup
    {
        public TextMeshPro Text;
        public Vector3 Start;
        public float Life, MaxLife, BaseScale;
        public Color Color;
    }

    private readonly List<Particle> _active = new List<Particle>();
    private readonly Stack<Particle> _pool = new Stack<Particle>();
    private readonly List<Popup> _popups = new List<Popup>();
    private readonly Stack<Popup> _popupPool = new Stack<Popup>();

    private Sprite _circle, _ring, _vignetteSprite;

    private AudioSource[] _sources;
    private AudioClip[] _clips;
    private float[] _lastPlay;
    private int _nextSource;

    private Image _vignette, _flash;
    private Color _flashColor;
    private float _flashRemaining, _flashDuration = 0.01f;
    private float _hurtRemaining;
    private const float HurtDuration = 0.5f;

    private Camera _camera;
    private float _trauma;
    private Vector3 _shakeOffset;

    private bool _hitStopActive;
    private float _hitStopEnd;

    private int _combo;
    private int _maxCombo;
    private float _comboTimer;

    // ---------- 초기화 ----------

    private void Awake()
    {
        _circle = CreateSprite(64, (x, y) => Mathf.Clamp01((1f - Mathf.Sqrt(x * x + y * y)) * 6f));
        _ring = CreateSprite(128, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            float outer = Mathf.Clamp01((1f - d) * 14f);
            float inner = Mathf.Clamp01((d - 0.78f) * 14f);
            return outer * inner;
        });
        _vignetteSprite = CreateSprite(64, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.3f, d));
        });

        BuildOverlay();
        BuildAudio();
    }

    private void OnDisable()
    {
        ReleaseHitStop();
        ResetCamera();
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
        ReleaseHitStop();
    }

    // 알파 값 함수로 흰색 스프라이트를 만든다. (x, y는 -1~1)
    private static Sprite CreateSprite(int size, System.Func<float, float, float> alpha)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp
        };

        Color32[] pixels = new Color32[size * size];
        for (int py = 0; py < size; py++)
        {
            for (int px = 0; px < size; px++)
            {
                float x = (px + 0.5f) / size * 2f - 1f;
                float y = (py + 0.5f) / size * 2f - 1f;
                byte a = (byte)(Mathf.Clamp01(alpha(x, y)) * 255f);
                pixels[py * size + px] = new Color32(255, 255, 255, a);
            }
        }

        texture.SetPixels32(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private void BuildOverlay()
    {
        GameObject canvasObj = new GameObject("JuiceOverlay");
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;

        _vignette = CreateFullImage("Vignette", canvasObj.transform, _vignetteSprite);
        _flash = CreateFullImage("Flash", canvasObj.transform, null);
    }

    private static Image CreateFullImage(string name, Transform parent, Sprite sprite)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        Image image = obj.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        image.color = Color.clear;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return image;
    }

    private void BuildAudio()
    {
        _sources = new AudioSource[SourceCount];
        for (int i = 0; i < SourceCount; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            _sources[i] = source;
        }

        _clips = new AudioClip[SfxFiles.Length];
        _lastPlay = new float[SfxFiles.Length];
        for (int i = 0; i < SfxFiles.Length; i++)
        {
            _clips[i] = Resources.Load<AudioClip>("Sfx/" + SfxFiles[i]);
            _lastPlay[i] = -10f;
        }
    }

    // ---------- 매 프레임 ----------

    private void Update()
    {
        UpdateParticles(Time.deltaTime);
        UpdatePopups(Time.deltaTime);
        UpdateOverlay(Time.unscaledDeltaTime);
        UpdateHitStop();

        if (_combo > 0)
        {
            _comboTimer -= Time.deltaTime;
            if (_comboTimer <= 0f) _combo = 0;
        }
    }

    private void LateUpdate()
    {
        ApplyShake(Time.unscaledDeltaTime);
    }

    private void UpdateParticles(float dt)
    {
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            Particle p = _active[i];
            p.Life -= dt;
            if (p.Life <= 0f)
            {
                p.R.enabled = false;
                _pool.Push(p);
                _active[i] = _active[_active.Count - 1];
                _active.RemoveAt(_active.Count - 1);
                continue;
            }

            float t = 1f - p.Life / p.MaxLife;
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);

            p.Vel *= Mathf.Max(0f, 1f - p.Drag * dt);
            p.T.position += (Vector3)(p.Vel * dt);
            p.T.localScale = Vector3.one * Mathf.Lerp(p.Scale0, p.Scale1, eased);

            Color c = p.Color;
            c.a *= 1f - t * t;
            p.R.color = c;
        }
    }

    private void UpdatePopups(float dt)
    {
        for (int i = _popups.Count - 1; i >= 0; i--)
        {
            Popup popup = _popups[i];
            popup.Life -= dt;
            if (popup.Life <= 0f)
            {
                popup.Text.gameObject.SetActive(false);
                _popupPool.Push(popup);
                _popups.RemoveAt(i);
                continue;
            }

            float t = 1f - popup.Life / popup.MaxLife;
            float pop = t < 0.15f ? Mathf.Lerp(0.5f, 1.3f, t / 0.15f) : Mathf.Lerp(1.3f, 1f, Mathf.Clamp01((t - 0.15f) / 0.2f));
            popup.Text.transform.position = popup.Start + Vector3.up * (t * 1.1f);
            popup.Text.transform.localScale = Vector3.one * (popup.BaseScale * pop);

            Color c = popup.Color;
            c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            popup.Text.color = c;
        }
    }

    private void UpdateOverlay(float dt)
    {
        // 전체 화면 플래시
        if (_flashRemaining > 0f)
        {
            _flashRemaining -= dt;
            float t = Mathf.Clamp01(_flashRemaining / _flashDuration);
            Color c = _flashColor;
            c.a *= t * t;
            _flash.color = c;
        }
        else if (_flash.color.a > 0f)
        {
            _flash.color = Color.clear;
        }

        // 가장자리 비네트: 피격(붉은색)이 우선, 아니면 안전 구역(청록색 맥동)
        if (_hurtRemaining > 0f)
        {
            _hurtRemaining -= dt;
            _vignette.color = new Color(1f, 0.05f, 0.05f, 0.8f * Mathf.Clamp01(_hurtRemaining / HurtDuration));
        }
        else if (GameRules.Flipped)
        {
            // 룰 반전 중: 주황색 테두리가 맥동한다.
            float pulse = 0.3f + 0.1f * Mathf.Sin(Time.unscaledTime * 6f);
            _vignette.color = new Color(1f, 0.5f, 0.1f, pulse);
        }
        else if (PlayerEffects.SafeZoneActive)
        {
            float pulse = 0.28f + 0.1f * Mathf.Sin(Time.unscaledTime * 4f);
            _vignette.color = new Color(0.3f, 0.95f, 0.85f, pulse);
        }
        else if (_vignette.color.a > 0f)
        {
            _vignette.color = Color.clear;
        }
    }

    // ---------- 화면 흔들림 / 히트스톱 ----------

    private void AddShake(float amount)
    {
        _trauma = Mathf.Min(1f, Mathf.Max(_trauma, amount));
    }

    private void ApplyShake(float dt)
    {
        if (_camera == null) _camera = Camera.main;
        if (_camera == null) return;

        // 지난 프레임에 더한 흔들림을 먼저 걷어낸다.
        _camera.transform.position -= _shakeOffset;
        _shakeOffset = Vector3.zero;

        if (_trauma <= 0f) return;

        float power = _trauma * _trauma;
        float time = Time.unscaledTime * 45f;
        _shakeOffset = new Vector3(
            (Mathf.PerlinNoise(time, 0.3f) - 0.5f) * 2f,
            (Mathf.PerlinNoise(0.7f, time) - 0.5f) * 2f,
            0f) * (MaxShakeOffset * power);
        _camera.transform.position += _shakeOffset;

        _trauma = Mathf.Max(0f, _trauma - 1.8f * dt);
    }

    private void ResetCamera()
    {
        if (_camera != null) _camera.transform.position -= _shakeOffset;
        _shakeOffset = Vector3.zero;
    }

    // 짧게 시간을 늦춘다. 일시정지/게임오버(timeScale 0) 중에는 건드리지 않는다.
    private void HitStop(float duration)
    {
        if (!_hitStopActive && Time.timeScale < 0.99f) return;

        _hitStopEnd = Mathf.Max(_hitStopEnd, Time.unscaledTime + duration);
        if (!_hitStopActive)
        {
            _hitStopActive = true;
            Time.timeScale = HitStopScale;
        }
    }

    private void UpdateHitStop()
    {
        if (_hitStopActive && Time.unscaledTime >= _hitStopEnd) ReleaseHitStop();
    }

    private void ReleaseHitStop()
    {
        if (!_hitStopActive) return;

        _hitStopActive = false;
        // 그 사이 일시정지/게임오버가 timeScale을 바꿨다면 그대로 둔다.
        if (Mathf.Approximately(Time.timeScale, HitStopScale)) Time.timeScale = 1f;
    }

    private void Flash(Color color, float duration)
    {
        _flashColor = color;
        _flashDuration = duration;
        _flashRemaining = duration;
    }

    // ---------- 파티클 ----------

    private Particle SpawnParticle(Sprite sprite, Vector2 pos, Color color, float scale0, float scale1,
        float life, Vector2 vel, float drag, int order)
    {
        if (_active.Count >= MaxParticles) return null;

        Particle p;
        if (_pool.Count > 0)
        {
            p = _pool.Pop();
        }
        else
        {
            GameObject obj = new GameObject("P");
            obj.transform.SetParent(transform, false);
            p = new Particle { T = obj.transform, R = obj.AddComponent<SpriteRenderer>() };
        }

        p.R.sprite = sprite;
        p.R.sortingOrder = order;
        p.R.color = color;
        p.R.enabled = true;
        p.T.position = new Vector3(pos.x, pos.y, 0f);
        p.T.localScale = Vector3.one * scale0;
        p.Vel = vel;
        p.Life = p.MaxLife = life;
        p.Drag = drag;
        p.Scale0 = scale0;
        p.Scale1 = scale1;
        p.Color = color;
        _active.Add(p);
        return p;
    }

    private void SpawnBurst(Vector2 pos, Color color, int count, float speed, float size, float life)
    {
        for (int i = 0; i < count; i++)
        {
            float angle = Random.value * Mathf.PI * 2f;
            float s = speed * Random.Range(0.35f, 1f);
            Vector2 vel = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * s;
            Color c = Color.Lerp(color, Color.white, Random.Range(0f, 0.35f));
            float scale = size * Random.Range(0.6f, 1.2f);
            SpawnParticle(_circle, pos, c, scale, 0f, life * Random.Range(0.7f, 1.2f), vel, 3.5f, 60);
        }
    }

    private void SpawnRing(Vector2 pos, Color color, float from, float to, float life)
    {
        SpawnParticle(_ring, pos, color, from, to, life, Vector2.zero, 0f, 59);
    }

    private void SpawnFlash(Vector2 pos, float size, float life)
    {
        SpawnParticle(_circle, pos, Color.white, size * 0.4f, size, life, Vector2.zero, 0f, 61);
    }

    private void SpawnPopup(Vector2 pos, string text, Color color, float scale)
    {
        Popup popup;
        if (_popupPool.Count > 0)
        {
            popup = _popupPool.Pop();
            popup.Text.gameObject.SetActive(true);
        }
        else
        {
            GameObject obj = new GameObject("Popup");
            obj.transform.SetParent(transform, false);
            TextMeshPro tmp = obj.AddComponent<TextMeshPro>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 6f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.rectTransform.sizeDelta = new Vector2(6f, 2f);
            tmp.sortingOrder = 80;
            popup = new Popup { Text = tmp };
        }

        popup.Text.text = text;
        popup.Color = color;
        popup.Start = new Vector3(pos.x, pos.y + 0.4f, 0f);
        popup.Life = popup.MaxLife = 0.75f;
        popup.BaseScale = scale;
        popup.Text.transform.position = popup.Start;
        _popups.Add(popup);
    }

    // ---------- 효과음 ----------

    private void PlaySfx(SfxId id, float pitch, float volume)
    {
        int index = (int)id;
        if (_clips == null || index >= _clips.Length) return;

        AudioClip clip = _clips[index];
        if (clip == null) return;

        // 같은 소리가 한 프레임에 겹쳐 터지는 것을 막는다. (폭탄으로 여러 마리를 잡을 때 등)
        float gap = id == SfxId.Fire ? 0.02f : 0.04f;
        if (Time.unscaledTime - _lastPlay[index] < gap) return;
        _lastPlay[index] = Time.unscaledTime;

        AudioSource source = _sources[_nextSource];
        _nextSource = (_nextSource + 1) % _sources.Length;

        source.pitch = Mathf.Clamp(pitch * Random.Range(0.97f, 1.03f), 0.5f, 3f);
        source.volume = Mathf.Clamp01(SfxVolumes[index] * volume * MasterVolume);
        source.clip = clip;
        source.Play();
    }

    // 발사음 높이: R=0, G=4, B=7 반음의 평균. 색 조합마다 다른 음이 난다.
    private static float FirePitch(ColorType color)
    {
        float sum = 0f;
        int count = 0;
        if ((color & ColorType.Red) != 0) { sum += 0f; count++; }
        if ((color & ColorType.Green) != 0) { sum += 4f; count++; }
        if ((color & ColorType.Blue) != 0) { sum += 7f; count++; }
        return Mathf.Pow(2f, (count > 0 ? sum / count : 0f) / 12f);
    }

    private float ComboPitch()
    {
        int step = Mathf.Clamp(_combo - 1, 0, ComboSemitones.Length - 1);
        return Mathf.Pow(2f, ComboSemitones[step] / 12f);
    }

    // ---------- 이벤트별 연출 ----------

    private void DoFire(Vector2 pos, ColorType color)
    {
        Color c = color.ToColor();
        SpawnFlash(pos, 0.32f, 0.07f);
        SpawnBurst(pos, c, 3, 3f, 0.1f, 0.2f);
        PlaySfx(SfxId.Fire, FirePitch(color), 1f);
    }

    private void DoEnemyHit(Vector2 pos, ColorType newColor)
    {
        SpawnBurst(pos, newColor.ToColor(), 5, 3.5f, 0.13f, 0.3f);
        SpawnRing(pos, newColor.ToColor(), 0.4f, 1.1f, 0.22f);
        // 색이 적게 남을수록(처치에 가까울수록) 높은 음
        PlaySfx(SfxId.Hit, 1f + 0.12f * (3 - Mathf.Clamp(newColor.BitCount(), 1, 3)), 1f);
    }

    private void DoPenalty(Vector2 pos)
    {
        SpawnBurst(pos, new Color(0.25f, 0.25f, 0.25f), 6, 3f, 0.14f, 0.35f);
        SpawnRing(pos, new Color(0.9f, 0.2f, 0.2f), 0.5f, 1.3f, 0.25f);
        AddShake(0.12f);
        PlaySfx(SfxId.Penalty, 1f, 1f);
        _combo = 0;
    }

    private void DoDeflect(Vector2 pos)
    {
        SpawnBurst(pos, new Color(0.8f, 0.8f, 0.8f), 4, 3f, 0.09f, 0.2f);
        PlaySfx(SfxId.Deflect, 1f, 1f);
    }

    private void DoKilled(Vector2 pos, ColorType color, bool big, bool byItem)
    {
        Color c = color.ToColor();
        int bits = Mathf.Clamp(color.BitCount(), 1, 3);

        if (big)
        {
            SpawnBurst(pos, c, 48, 9f, 0.28f, 0.8f);
            SpawnRing(pos, Color.white, 1f, 8f, 0.55f);
            SpawnRing(pos, c, 0.5f, 5f, 0.45f);
            SpawnFlash(pos, 4f, 0.2f);
            AddShake(0.9f);
            HitStop(0.14f);
            Flash(new Color(1f, 1f, 1f, 0.6f), 0.4f);
            PlaySfx(SfxId.BossKill, 1f, 1f);
            return;
        }

        SpawnBurst(pos, c, 8 + bits * 4, 5f + bits, 0.18f, 0.45f);
        SpawnRing(pos, c, 0.4f, 1.6f + 0.3f * bits, 0.3f);
        SpawnFlash(pos, 1f + 0.2f * bits, 0.1f);

        if (byItem)
        {
            // 폭탄 연쇄: 콤보, 히트스톱 없이 연출만. 소리는 쓰로틀로 한 번만 난다.
            PlaySfx(SfxId.Kill, 1.2f, 0.8f);
            return;
        }

        _combo++;
        if (_combo > _maxCombo) _maxCombo = _combo;
        _comboTimer = ComboWindow;

        AddShake(0.12f + 0.05f * bits);
        HitStop(bits >= 3 ? 0.05f : 0.035f);
        PlaySfx(SfxId.Kill, ComboPitch(), 1f);

        if (_combo >= 2)
        {
            float t = Mathf.Clamp01((_combo - 2) / 8f);
            Color popupColor = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.1f), t);
            SpawnPopup(pos, "x" + _combo, popupColor, 0.8f + 0.5f * t);
        }
    }

    private void DoCrash(Vector2 pos, ColorType color)
    {
        SpawnBurst(pos, color.ToColor(), 10, 5f, 0.18f, 0.4f);
        SpawnFlash(pos, 1.2f, 0.1f);
    }

    private void DoShellBreak(Vector2 pos)
    {
        SpawnBurst(pos, Color.white, 28, 8f, 0.24f, 0.7f);
        SpawnRing(pos, Color.white, 1f, 6f, 0.45f);
        SpawnFlash(pos, 2.5f, 0.15f);
        AddShake(0.55f);
        HitStop(0.1f);
        PlaySfx(SfxId.ShellBreak, 1f, 1f);
    }

    private void DoBulletCancel(Vector2 pos, ColorType color)
    {
        SpawnBurst(pos, color.ToColor(), 6, 3.5f, 0.11f, 0.25f);
        SpawnRing(pos, color.ToColor(), 0.3f, 0.9f, 0.18f);
        PlaySfx(SfxId.Hit, 1.5f, 0.6f);
    }

    private void DoPlayerHit(Vector2 pos)
    {
        SpawnBurst(pos, new Color(1f, 0.3f, 0.3f), 14, 6f, 0.2f, 0.5f);
        SpawnRing(pos, new Color(1f, 0.3f, 0.3f), 0.6f, 2.5f, 0.3f);
        AddShake(0.6f);
        HitStop(0.07f);
        _hurtRemaining = HurtDuration;
        Flash(new Color(1f, 0f, 0f, 0.3f), 0.2f);
        PlaySfx(SfxId.PlayerHit, 1f, 1f);
        _combo = 0;
    }

    private void DoPlayerDeath(Vector2 pos)
    {
        SpawnBurst(pos, new Color(1f, 0.3f, 0.3f), 30, 8f, 0.25f, 0.8f);
        AddShake(0.8f);
        _hurtRemaining = HurtDuration * 2f;
        PlaySfx(SfxId.GameOver, 1f, 1f);
        _combo = 0;
    }

    private void DoShieldBreak(Vector2 pos)
    {
        Color c = ItemType.Shield.ToColor();
        SpawnBurst(pos, c, 18, 7f, 0.18f, 0.5f);
        SpawnRing(pos, c, 0.8f, 3.5f, 0.35f);
        AddShake(0.35f);
        PlaySfx(SfxId.ShieldBreak, 1f, 1f);
    }

    private void DoItemPickup(ItemType type, Vector2 pos)
    {
        Color c = type.ToColor();
        switch (type)
        {
            case ItemType.PrismBomb:
                SpawnRing(pos, c, 0.5f, 16f, 0.55f);
                SpawnRing(pos, Color.white, 0.3f, 12f, 0.4f);
                SpawnBurst(pos, c, 20, 8f, 0.22f, 0.6f);
                Flash(new Color(1f, 0.95f, 0.8f, 0.65f), 0.35f);
                AddShake(0.45f);
                PlaySfx(SfxId.ItemBomb, 1f, 1f);
                break;
            case ItemType.Heart:
                SpawnRing(pos, c, 0.5f, 2.6f, 0.4f);
                SpawnBurst(pos, c, 12, 3.5f, 0.18f, 0.7f);
                PlaySfx(SfxId.ItemHeal, 1f, 1f);
                break;
            default:
                SpawnRing(pos, c, 0.5f, 2.6f, 0.4f);
                SpawnBurst(pos, c, 12, 4f, 0.16f, 0.5f);
                PlaySfx(SfxId.ItemPickup, type == ItemType.SafeZone ? 1.2f : 1f, 1f);
                break;
        }
    }

    private void DoSplit(Vector2 pos, ColorType color)
    {
        Color c = color.ToColor();
        SpawnRing(pos, c, 0.5f, 2.2f, 0.3f);
        SpawnBurst(pos, c, 10, 5f, 0.16f, 0.4f);
        PlaySfx(SfxId.Split, 1f, 1f);
    }

    private void DoChameleon(Vector2 pos, ColorType color)
    {
        SpawnRing(pos, color.ToColor(), 0.4f, 1.3f, 0.22f);
        SpawnBurst(pos, color.ToColor(), 4, 2.5f, 0.1f, 0.25f);
    }

    private void DoMedicHeal(Vector2 from, Vector2 to)
    {
        Color green = new Color(0.4f, 1f, 0.5f);
        SpawnRing(from, green, 0.4f, 1.5f, 0.3f);
        SpawnRing(to, green, 0.4f, 1.6f, 0.3f);
        SpawnBurst(to, green, 6, 2.5f, 0.12f, 0.5f);
        PlaySfx(SfxId.MedicHeal, 1f, 1f);
    }

    private void DoLaserFire(float x)
    {
        AddShake(0.4f);
        Flash(new Color(1f, 0.3f, 0.3f, 0.18f), 0.15f);
        PlaySfx(SfxId.LaserFire, 1f, 1f);
    }

    private void DoRuleFlip(bool nowToggle)
    {
        Flash(nowToggle ? new Color(1f, 0.4f, 0.1f, 0.4f) : new Color(0.4f, 0.8f, 1f, 0.35f), 0.35f);
        AddShake(0.3f);
        PlaySfx(SfxId.RuleFlip, nowToggle ? 0.9f : 1.15f, 1f);
    }

    private void DoStageClear()
    {
        Flash(new Color(1f, 1f, 1f, 0.35f), 0.5f);
        PlaySfx(SfxId.StageClear, 1f, 1f);
    }
}
