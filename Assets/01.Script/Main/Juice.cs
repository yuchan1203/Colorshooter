using UnityEngine;

// 인게임 연출 총괄. 처음 호출될 때 자동 생성된다.
// 게임 사건(발사, 처치, 피격 등)마다 어떤 연출을 얼마나 낼지 정하고, 표현은 부품에 맡긴다:
// 파티클(JuiceParticles), 콤보 팝업(JuicePopups), 화면 번쩍임·비네트(JuiceOverlay), 화면 흔들림(CameraShake), 히트스톱(HitStop), 효과음(JuiceAudio).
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

    // 첫 발사 때 끊기지 않도록 씬 시작 때 미리 만든다.
    public static void Warmup() => _ = Instance;

    public static void Fire(Vector2 pos, ColorType color) => Instance?.DoFire(pos, color);
    public static void EnemyHit(Vector2 pos, ColorType newColor) => Instance?.DoEnemyHit(pos, newColor);
    public static void EnemyPenalty(Vector2 pos) => Instance?.DoPenalty(pos);
    public static void Deflect(Vector2 pos) => Instance?.DoDeflect(pos);
    public static void EnemyKilled(Vector2 pos, ColorType color, bool big, int combo) => Instance?.DoKilled(pos, color, big, combo);
    public static void EnemyCrash(Vector2 pos, ColorType color) => Instance?.DoCrash(pos, color);
    public static void ShellBreak(Vector2 pos) => Instance?.DoShellBreak(pos);
    public static void BulletCancel(Vector2 pos, ColorType color) => Instance?.DoBulletCancel(pos, color);
    public static void PlayerHit(Vector2 pos) => Instance?.DoPlayerHit(pos);
    public static void PlayerDeath(Vector2 pos) => Instance?.DoPlayerDeath(pos);
    public static void ShieldBreak(Vector2 pos) => Instance?.DoShieldBreak(pos);
    public static void ItemPickup(ItemType type, Vector2 pos) => Instance?.DoItemPickup(type, pos);
    public static void StageClear(bool campaign = false) => Instance?.DoStageClear(campaign);
    public static void StageFinish(Vector2 pos, bool hasPos, bool big) => Instance?.DoStageFinish(pos, hasPos, big);
    public static void BulletFizzle(Vector2 pos, ColorType color) => Instance?.DoBulletFizzle(pos, color);
    public static void Split(Vector2 pos, ColorType color) => Instance?.DoSplit(pos, color);
    public static void Chameleon(Vector2 pos, ColorType color) => Instance?.DoChameleon(pos, color);
    public static void MedicHeal(Vector2 from, Vector2 to) => Instance?.DoMedicHeal(from, to);
    public static void LaserFire(float x) => Instance?.DoLaserFire(x);

    public static void Sfx(SfxId id, float pitch = 1f, float volume = 1f) => Instance?.PlaySfx(id, pitch, volume);

    // 콤보 음계 (펜타토닉, 반음 단위)
    private static readonly int[] ComboSemitones = { 0, 2, 4, 7, 9, 12 };

    private JuiceParticles _particles;
    private JuicePopups _popups;
    private JuiceOverlay _overlay;
    private JuiceAudio _audio;
    private readonly CameraShake _shake = new CameraShake();
    private readonly HitStop _hitStop = new HitStop();

    private void Awake()
    {
        _particles = new JuiceParticles(transform);
        _popups = new JuicePopups(transform);
        _overlay = new JuiceOverlay(transform);
        _audio = new JuiceAudio(gameObject);
    }

    private void OnDisable()
    {
        _hitStop.Release();
        _shake.Clear();
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
        _hitStop.Release();
    }

    private void Update()
    {
        _particles.Tick(Time.deltaTime);
        _popups.Tick(Time.deltaTime);
        _overlay.Tick(Time.unscaledDeltaTime, AmbientVignette());
        _hitStop.Tick();
    }

    private void LateUpdate()
    {
        _shake.Apply(Time.unscaledDeltaTime);
    }

    // 피격 비네트가 없을 때 까는 상황 색: 안전 구역(청록). 아니면 없음.
    private static Color AmbientVignette()
    {
        if (PlayerEffects.SafeZoneActive)
        {
            return new Color(0.3f, 0.95f, 0.85f, 0.28f + 0.1f * Mathf.Sin(Time.unscaledTime * 4f));
        }
        return Color.clear;
    }

    private void PlaySfx(SfxId id, float pitch, float volume) => _audio?.Play(id, pitch, volume);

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

    private static float ComboPitch(int combo)
    {
        int step = Mathf.Clamp(combo - 1, 0, ComboSemitones.Length - 1);
        return Mathf.Pow(2f, ComboSemitones[step] / 12f);
    }

    private void DoFire(Vector2 pos, ColorType color)
    {
        Color c = color.ToColor();
        _particles.Flash(pos, 0.32f, 0.07f);
        _particles.Burst(pos, c, 3, 3f, 0.1f, 0.2f);
        PlaySfx(SfxId.Fire, FirePitch(color), 1f);
    }

    private void DoEnemyHit(Vector2 pos, ColorType newColor)
    {
        _particles.Burst(pos, newColor.ToColor(), 5, 3.5f, 0.13f, 0.3f);
        _particles.Ring(pos, newColor.ToColor(), 0.4f, 1.1f, 0.22f);
        // 색이 적게 남을수록(처치에 가까울수록) 높은 음
        PlaySfx(SfxId.Hit, 1f + 0.12f * (3 - Mathf.Clamp(newColor.BitCount(), 1, 3)), 1f);
    }

    private void DoPenalty(Vector2 pos)
    {
        _particles.Burst(pos, new Color(0.25f, 0.25f, 0.25f), 6, 3f, 0.14f, 0.35f);
        _particles.Ring(pos, new Color(0.9f, 0.2f, 0.2f), 0.5f, 1.3f, 0.25f);
        _shake.Add(0.12f);
        PlaySfx(SfxId.Penalty, 1f, 1f);
    }

    private void DoDeflect(Vector2 pos)
    {
        _particles.Burst(pos, new Color(0.8f, 0.8f, 0.8f), 4, 3f, 0.09f, 0.2f);
        PlaySfx(SfxId.Deflect, 1f, 1f);
    }

    // combo가 0이면 아이템(폭탄 연쇄) 처치: 콤보, 히트스톱 없이 연출만
    private void DoKilled(Vector2 pos, ColorType color, bool big, int combo)
    {
        Color c = color.ToColor();
        int bits = Mathf.Clamp(color.BitCount(), 1, 3);

        if (big)
        {
            _particles.Burst(pos, c, 48, 9f, 0.28f, 0.8f);
            _particles.Ring(pos, Color.white, 1f, 8f, 0.55f);
            _particles.Ring(pos, c, 0.5f, 5f, 0.45f);
            _particles.Flash(pos, 4f, 0.2f);
            _shake.Add(0.9f);
            _hitStop.Trigger(0.14f);
            _overlay.Flash(new Color(1f, 1f, 1f, 0.6f), 0.4f);
            PlaySfx(SfxId.BossKill, 1f, 1f);
            return;
        }

        _particles.Burst(pos, c, 8 + bits * 4, 5f + bits, 0.18f, 0.45f);
        _particles.Ring(pos, c, 0.4f, 1.6f + 0.3f * bits, 0.3f);
        _particles.Flash(pos, 1f + 0.2f * bits, 0.1f);

        if (combo <= 0)
        {
            PlaySfx(SfxId.Kill, 1.2f, 0.8f);
            return;
        }

        _shake.Add(0.12f + 0.05f * bits);
        _hitStop.Trigger(bits >= 3 ? 0.05f : 0.035f);
        PlaySfx(SfxId.Kill, ComboPitch(combo), 1f);

        if (combo >= 2)
        {
            float t = Mathf.Clamp01((combo - 2) / 8f);
            Color popupColor = Color.Lerp(Color.white, new Color(1f, 0.55f, 0.1f), t);
            _popups.Spawn(pos, "x" + combo, popupColor, 0.8f + 0.5f * t);
        }
    }

    private void DoCrash(Vector2 pos, ColorType color)
    {
        _particles.Burst(pos, color.ToColor(), 10, 5f, 0.18f, 0.4f);
        _particles.Flash(pos, 1.2f, 0.1f);
    }

    private void DoShellBreak(Vector2 pos)
    {
        _particles.Burst(pos, Color.white, 28, 8f, 0.24f, 0.7f);
        _particles.Ring(pos, Color.white, 1f, 6f, 0.45f);
        _particles.Flash(pos, 2.5f, 0.15f);
        _shake.Add(0.55f);
        _hitStop.Trigger(0.1f);
        PlaySfx(SfxId.ShellBreak, 1f, 1f);
    }

    private void DoBulletCancel(Vector2 pos, ColorType color)
    {
        _particles.Burst(pos, color.ToColor(), 6, 3.5f, 0.11f, 0.25f);
        _particles.Ring(pos, color.ToColor(), 0.3f, 0.9f, 0.18f);
        PlaySfx(SfxId.BulletCancel, 1f, 1f);
    }

    private void DoPlayerHit(Vector2 pos)
    {
        _particles.Burst(pos, new Color(1f, 0.3f, 0.3f), 14, 6f, 0.2f, 0.5f);
        _particles.Ring(pos, new Color(1f, 0.3f, 0.3f), 0.6f, 2.5f, 0.3f);
        _shake.Add(0.6f);
        _hitStop.Trigger(0.07f);
        _overlay.Hurt(0.5f);
        _overlay.Flash(new Color(1f, 0f, 0f, 0.3f), 0.2f);
        PlaySfx(SfxId.PlayerHit, 1f, 1f);
    }

    private void DoPlayerDeath(Vector2 pos)
    {
        _particles.Burst(pos, new Color(1f, 0.3f, 0.3f), 30, 8f, 0.25f, 0.8f);
        _shake.Add(0.8f);
        _overlay.Hurt(1f);
        PlaySfx(SfxId.GameOver, 1f, 1f);
    }

    private void DoShieldBreak(Vector2 pos)
    {
        Color c = ItemType.Shield.ToColor();
        _particles.Burst(pos, c, 18, 7f, 0.18f, 0.5f);
        _particles.Ring(pos, c, 0.8f, 3.5f, 0.35f);
        _shake.Add(0.35f);
        PlaySfx(SfxId.ShieldBreak, 1f, 1f);
    }

    private void DoItemPickup(ItemType type, Vector2 pos)
    {
        Color c = type.ToColor();
        switch (type)
        {
            case ItemType.PrismBomb:
                _particles.Ring(pos, c, 0.5f, 16f, 0.55f);
                _particles.Ring(pos, Color.white, 0.3f, 12f, 0.4f);
                _particles.Burst(pos, c, 20, 8f, 0.22f, 0.6f);
                _overlay.Flash(new Color(1f, 0.95f, 0.8f, 0.65f), 0.35f);
                _shake.Add(0.45f);
                PlaySfx(SfxId.ItemBomb, 1f, 1f);
                break;
            case ItemType.Heart:
                _particles.Ring(pos, c, 0.5f, 2.6f, 0.4f);
                _particles.Burst(pos, c, 12, 3.5f, 0.18f, 0.7f);
                PlaySfx(SfxId.ItemHeal, 1f, 1f);
                break;
            default:
                _particles.Ring(pos, c, 0.5f, 2.6f, 0.4f);
                _particles.Burst(pos, c, 12, 4f, 0.16f, 0.5f);
                PlaySfx(PickupSfx(type), 1f, 1f);
                break;
        }
    }

    // 획득음은 쓰임별로 나눈다: 공격(분광·필살탄), 보호(방어막·안전 구역), 감속.
    private static SfxId PickupSfx(ItemType type)
    {
        switch (type)
        {
            case ItemType.Spread:
            case ItemType.Wild: return SfxId.PickupAttack;
            case ItemType.Shield:
            case ItemType.SafeZone: return SfxId.PickupGuard;
            case ItemType.Slow: return SfxId.PickupSlow;
            default: return SfxId.ItemPickup;
        }
    }

    private void DoSplit(Vector2 pos, ColorType color)
    {
        Color c = color.ToColor();
        _particles.Ring(pos, c, 0.5f, 2.2f, 0.3f);
        _particles.Burst(pos, c, 10, 5f, 0.16f, 0.4f);
        PlaySfx(SfxId.Split, 1f, 1f);
    }

    private void DoChameleon(Vector2 pos, ColorType color)
    {
        _particles.Ring(pos, color.ToColor(), 0.4f, 1.3f, 0.22f);
        _particles.Burst(pos, color.ToColor(), 4, 2.5f, 0.1f, 0.25f);
        PlaySfx(SfxId.ChameleonShift, 1f, 1f);
    }

    private void DoMedicHeal(Vector2 from, Vector2 to)
    {
        Color green = new Color(0.4f, 1f, 0.5f);
        _particles.Ring(from, green, 0.4f, 1.5f, 0.3f);
        _particles.Ring(to, green, 0.4f, 1.6f, 0.3f);
        _particles.Burst(to, green, 6, 2.5f, 0.12f, 0.5f);
        PlaySfx(SfxId.MedicHeal, 1f, 1f);
    }

    private void DoLaserFire(float x)
    {
        _shake.Add(0.4f);
        _overlay.Flash(new Color(1f, 0.3f, 0.3f, 0.18f), 0.15f);
        PlaySfx(SfxId.LaserFire, 1f, 1f);
    }

    // 마지막 적 처치(피니시): 빛 고리 두 겹과 흰 섬광, 히트스톱으로 "끝"을 알린다.
    // 보스는 처치 연출이 이미 크므로 고리만 더한다. 처치 없이 빠져서 끝나면 위치가 없어 섬광만 낸다.
    private void DoStageFinish(Vector2 pos, bool hasPos, bool big)
    {
        if (hasPos)
        {
            _particles.Ring(pos, Color.white, 0.6f, 5.5f, 0.5f);
            _particles.Ring(pos, new Color(1f, 0.95f, 0.7f), 0.3f, 3.5f, 0.4f);
            if (!big)
            {
                _particles.Flash(pos, 3f, 0.16f);
                _shake.Add(0.45f);
            }
        }
        if (!big) _hitStop.Trigger(0.12f);
        _overlay.Flash(new Color(1f, 1f, 1f, 0.45f), 0.35f);
        PlaySfx(SfxId.Finish, 1f, big ? 0.6f : 1f);
    }

    private void DoBulletFizzle(Vector2 pos, ColorType color)
    {
        _particles.Burst(pos, Color.Lerp(color.ToColor(), Color.white, 0.5f), 4, 2.5f, 0.08f, 0.22f);
        _particles.Flash(pos, 0.5f, 0.08f);
    }

    private void DoStageClear(bool campaign)
    {
        _overlay.Flash(new Color(1f, 1f, 1f, 0.35f), 0.5f);
        PlaySfx(campaign ? SfxId.CampaignClear : SfxId.StageClear, 1f, 1f);
    }
}
