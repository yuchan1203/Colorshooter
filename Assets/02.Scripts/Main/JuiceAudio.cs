using UnityEngine;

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
    DashWarn,
    MedicHeal,
    ShapePop,       // 메인 화면 배경 도형 터짐
    ShapeStreak,    // 메인 화면 같은 색 3연속

    // UI 소리. UiAudio로 재생한다.
    UiClick,
    UiPopupOpen,
    UiPopupClose,
    UiLocked,
    UiToastQuest,
    UiToastAchievement,
    UiClaim,
    UiClaimAll,
    UiCoinCount,
    UiStar,
    UiNewBest,
    UiWarn,
    UiReset,
    UiPause,
    UiResume,
    UiStageIntro,

    ItemLand,       // 아이템이 땅에 닿음
    NewElement,     // 안내 카드·첫 만남 표시
    Finish,         // 마지막 적 처치(피니시)
    Ready,          // 인트로 READY
    Go,             // 인트로 GO!
    ComboGoal,      // 별 3개 콤보 조건을 채움
    BulletCancel,   // 적 탄 상쇄
    RunOut,         // 클리어 뒤 달려 나가기
    PickupAttack,   // 분광·필살탄 획득
    PickupGuard,    // 방어막·안전 구역 획득
    PickupSlow,     // 감속 획득
    EffectTick,     // 효과가 곧 끝남
    EffectEnd,      // 효과 끝
    EnemyShot,      // 사격 적·보스 탄 발사
    BossAppear,     // 보스 등장
    BossRegen,      // 보스 껍질 색 재생
    ChameleonShift, // 카멜레온 색 바뀜
    DiveStart,      // 돌진 시작
    CampaignClear   // 캠페인 클리어
}

// 효과음 재생. 클립은 Resources/Sfx/<파일명>.wav에서 불러오며, 없으면 건너뛴다.
public sealed class JuiceAudio
{
    private const float BaseVolume = 0.8f;

    private static readonly (SfxId Id, string File, float Volume)[] Table =
    {
        (SfxId.Fire, "sfx_fire", 0.45f),
        (SfxId.Hit, "sfx_hit", 0.7f),
        (SfxId.Penalty, "sfx_penalty", 0.8f),
        (SfxId.Deflect, "sfx_deflect", 0.6f),
        (SfxId.Kill, "sfx_kill", 0.8f),
        (SfxId.ShellBreak, "sfx_boss_shell_break", 1f),
        (SfxId.BossKill, "sfx_boss_kill", 1f),
        (SfxId.PlayerHit, "sfx_player_hit", 1f),
        (SfxId.ShieldBreak, "sfx_shield_break", 0.9f),
        (SfxId.ItemPickup, "sfx_item_pickup", 0.8f),
        (SfxId.ItemHeal, "sfx_item_heal", 0.8f),
        (SfxId.ItemBomb, "sfx_item_bomb", 1f),
        (SfxId.GameOver, "sfx_game_over", 1f),
        (SfxId.StageClear, "sfx_stage_clear", 1f),
        (SfxId.Split, "sfx_split", 0.8f),
        (SfxId.LaserWarn, "sfx_laser_warn", 0.7f),
        (SfxId.LaserFire, "sfx_laser_fire", 1f),
        (SfxId.DashWarn, "sfx_dash_warn", 0.7f),
        (SfxId.MedicHeal, "sfx_medic_heal", 0.7f),
        (SfxId.ShapePop, "sfx_shape_pop", 0.75f),
        (SfxId.ShapeStreak, "sfx_shape_streak", 0.8f),

        // UI 소리 볼륨은 파일마다 음량(K-가중)을 재서 정했다. 자주 듣는 소리는 게임 효과음보다 작게, 축하 소리는 비슷하게 맞췄고
        // 목표 알림은 클리어 징글보다 작다. 짧은 클릭은 1이어도 가장 작게 들린다.
        (SfxId.UiClick, "sfx_ui_click", 1f),
        (SfxId.UiPopupOpen, "sfx_ui_popup_open", 0.65f),
        (SfxId.UiPopupClose, "sfx_ui_popup_close", 0.45f),
        (SfxId.UiLocked, "sfx_ui_locked", 0.75f),
        (SfxId.UiToastQuest, "sfx_ui_toast_quest", 0.65f),
        (SfxId.UiToastAchievement, "sfx_ui_toast_achievement", 0.6f),
        (SfxId.UiClaim, "sfx_ui_claim", 0.7f),
        (SfxId.UiClaimAll, "sfx_ui_claim_all", 1f),
        (SfxId.UiCoinCount, "sfx_ui_coin_count", 0.95f),
        (SfxId.UiStar, "sfx_ui_star", 0.55f),
        (SfxId.UiNewBest, "sfx_ui_new_best", 0.8f),
        (SfxId.UiWarn, "sfx_ui_warn", 0.7f),
        (SfxId.UiReset, "sfx_ui_reset", 0.65f),
        (SfxId.UiPause, "sfx_ui_pause", 0.55f),
        (SfxId.UiResume, "sfx_ui_resume", 0.5f),
        (SfxId.UiStageIntro, "sfx_ui_stage_intro", 0.9f),

        (SfxId.ItemLand, "sfx_item_land", 0.36f),
        (SfxId.NewElement, "sfx_new_element", 0.75f),
        (SfxId.Finish, "sfx_finish", 1f),
        (SfxId.Ready, "sfx_ready", 0.44f),
        (SfxId.Go, "sfx_go", 1f),
        (SfxId.ComboGoal, "sfx_combo_goal", 0.52f),
        (SfxId.BulletCancel, "sfx_cancel", 0.66f),
        (SfxId.RunOut, "sfx_run_out", 0.7f),
        (SfxId.PickupAttack, "sfx_pickup_attack", 0.93f),
        (SfxId.PickupGuard, "sfx_pickup_guard", 1f),
        (SfxId.PickupSlow, "sfx_pickup_slow", 0.68f),
        (SfxId.EffectTick, "sfx_effect_tick", 0.92f),
        (SfxId.EffectEnd, "sfx_effect_end", 0.55f),
        (SfxId.EnemyShot, "sfx_enemy_shot", 0.56f),
        (SfxId.BossAppear, "sfx_boss_appear", 1f),
        (SfxId.BossRegen, "sfx_boss_regen", 0.57f),
        (SfxId.ChameleonShift, "sfx_chameleon", 0.32f),
        (SfxId.DiveStart, "sfx_dive", 0.95f),
        (SfxId.CampaignClear, "sfx_campaign_clear", 1f)
    };

    private readonly AudioSource[] _sources;
    private readonly AudioClip[] _clips;
    private readonly float[] _volumes;
    private readonly float[] _lastPlay;
    private readonly float _pitchJitter;
    private int _nextSource;

    // pitchJitter: 같은 소리가 반복돼도 덜 단조롭게 음높이를 이만큼(비율) 흔든다. 음을 맞춰 올리는 소리를 쓰면 0으로 둔다.
    public JuiceAudio(GameObject host, int sourceCount = 12, float pitchJitter = 0.03f)
    {
        _pitchJitter = pitchJitter;
        _sources = new AudioSource[sourceCount];
        for (int i = 0; i < sourceCount; i++)
        {
            AudioSource source = host.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            _sources[i] = source;
        }

        int count = System.Enum.GetValues(typeof(SfxId)).Length;
        _clips = new AudioClip[count];
        _volumes = new float[count];
        _lastPlay = new float[count];
        for (int i = 0; i < count; i++) _lastPlay[i] = -10f;

        foreach (var entry in Table)
        {
            int index = (int)entry.Id;
            _clips[index] = Resources.Load<AudioClip>("Sfx/" + entry.File);
            _volumes[index] = entry.Volume;
        }
    }

    private static float MinGap(SfxId id)
    {
        switch (id)
        {
            case SfxId.Fire: return 0.02f;
            case SfxId.EnemyShot: return 0.1f;
            case SfxId.BulletCancel: return 0.06f;
            case SfxId.ChameleonShift: return 0.2f;
            default: return 0.04f;
        }
    }

    public void Play(SfxId id, float pitch, float volume)
    {
        int index = (int)id;
        AudioClip clip = _clips[index];
        if (clip == null) return;

        // 같은 소리가 한 프레임에 겹치지 않게 한다. (폭탄 연쇄 등) 자주 나는 적 소리는 간격을 더 둔다.
        float gap = MinGap(id);
        if (Time.unscaledTime - _lastPlay[index] < gap) return;
        _lastPlay[index] = Time.unscaledTime;

        AudioSource source = _sources[_nextSource];
        _nextSource = (_nextSource + 1) % _sources.Length;

        float jitter = _pitchJitter > 0f ? Random.Range(1f - _pitchJitter, 1f + _pitchJitter) : 1f;
        source.pitch = Mathf.Clamp(pitch * jitter, 0.5f, 3f);
        source.volume = Mathf.Clamp01(_volumes[index] * volume * BaseVolume * GameSettings.SfxVolume);
        source.clip = clip;
        source.Play();
    }
}
