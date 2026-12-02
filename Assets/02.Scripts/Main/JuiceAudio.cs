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
    RuleFlip,
    DashWarn,
    MedicHeal,
    ShapePop,       // 메인 화면 배경 도형 터짐
    ShapeStreak     // 메인 화면 같은 색 3연속
}

// 효과음 재생. 클립은 Resources/Sfx/<파일명>.wav에서 불러오며, 없으면 건너뛴다.
public sealed class JuiceAudio
{
    private const float BaseVolume = 0.8f;
    private const int SourceCount = 12;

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
        (SfxId.RuleFlip, "sfx_rule_flip", 0.9f),
        (SfxId.DashWarn, "sfx_dash_warn", 0.7f),
        (SfxId.MedicHeal, "sfx_medic_heal", 0.7f),
        (SfxId.ShapePop, "sfx_shape_pop", 0.75f),
        (SfxId.ShapeStreak, "sfx_shape_streak", 0.8f)
    };

    private readonly AudioSource[] _sources = new AudioSource[SourceCount];
    private readonly AudioClip[] _clips;
    private readonly float[] _volumes;
    private readonly float[] _lastPlay;
    private int _nextSource;

    public JuiceAudio(GameObject host)
    {
        for (int i = 0; i < SourceCount; i++)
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

    public void Play(SfxId id, float pitch, float volume)
    {
        int index = (int)id;
        AudioClip clip = _clips[index];
        if (clip == null) return;

        // 같은 소리가 한 프레임에 겹치지 않게 한다. (폭탄 연쇄 등)
        float gap = id == SfxId.Fire ? 0.02f : 0.04f;
        if (Time.unscaledTime - _lastPlay[index] < gap) return;
        _lastPlay[index] = Time.unscaledTime;

        AudioSource source = _sources[_nextSource];
        _nextSource = (_nextSource + 1) % _sources.Length;

        source.pitch = Mathf.Clamp(pitch * Random.Range(0.97f, 1.03f), 0.5f, 3f);
        source.volume = Mathf.Clamp01(_volumes[index] * volume * BaseVolume * GameSettings.SfxVolume);
        source.clip = clip;
        source.Play();
    }
}
