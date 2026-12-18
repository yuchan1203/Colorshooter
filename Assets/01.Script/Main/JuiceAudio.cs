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
    PickupAttack,   // 프리즘·지우개·수정 테이프 획득
    PickupGuard,    // 냄비 뚜껑·스펀지·대왕 스펀지 획득
    PickupSlow,     // 감속 획득
    EffectTick,     // 효과가 곧 끝남
    EffectEnd,      // 효과 끝
    EnemyShot,      // 사격 적·보스 탄 발사
    BossAppear,     // 보스 등장
    BossRegen,      // 보스 껍질 색 재생
    ChameleonShift, // 카멜레온 색 바뀜
    DiveStart,      // 돌진 시작
    CampaignClear,  // 캠페인 클리어
    Swallow,        // 먹보·흡수형이 색을 삼킴
    BalloonInflate, // 풍선이 색을 삼키며 부풂
    Firework,       // 폭죽 터짐
    Teleport,       // 순간이동(보스 포함)
    Fog,            // 안개가 흐려짐
    OnionPeel,      // 양파 겉껍질이 벗겨짐
    MotherBirth,    // 어미가 새끼를 낳음
    Dye,            // 물들이기가 색을 옮김
    CaterpillarDrop,// 대왕 애벌레의 마디가 떨어짐
    ShellRoll,      // 해변 보스가 소라 속에서 구르기 시작
    Honey,          // 꿀방울 방패가 터짐
    SeedPlant,      // 씨앗 심기
    HeroAttack,     // 영웅 공격 아이템 획득(프리즘·수정 테이프)
    HeroGuard,      // 영웅 보호 아이템 획득(대왕 스펀지)
    HeroSlow,       // 영웅 감속 아이템 획득(회중시계)
    HeroHeal,       // 영웅 회복 아이템 획득(구급상자)
    HeroBomb,       // 영웅 폭탄 아이템 획득(물 양동이)
    UiCoinSpawn,    // 골드 연출: 코인이 받기 버튼에서 생김
    UiCoinArrive,   // 골드 연출: 코인이 골드 칩에 도착
    UiCoinDepart,   // 골드 연출: 코인이 골드 칩에서 출발
    UiUpgrade       // 업그레이드 구매
}

// 효과음 재생. 클립은 SoundSet 에셋(GameAssets에서 참조)에 연결돼 있고, 없으면 건너뛴다. 볼륨은 아래 표에 둔다.
public sealed class JuiceAudio
{
    private const float BaseVolume = 0.8f;

    private static readonly (SfxId Id, float Volume)[] Table =
    {
        (SfxId.Fire, 0.45f),
        (SfxId.Hit, 0.7f),
        (SfxId.Penalty, 0.8f),
        (SfxId.Deflect, 0.6f),
        (SfxId.Kill, 0.8f),
        (SfxId.ShellBreak, 1f),
        (SfxId.BossKill, 1f),
        (SfxId.PlayerHit, 1f),
        (SfxId.ShieldBreak, 0.9f),
        (SfxId.ItemPickup, 0.8f),
        (SfxId.ItemHeal, 0.8f),
        (SfxId.ItemBomb, 1f),
        (SfxId.GameOver, 1f),
        (SfxId.StageClear, 1f),
        (SfxId.Split, 0.8f),
        (SfxId.LaserWarn, 0.7f),
        (SfxId.LaserFire, 1f),
        (SfxId.DashWarn, 0.7f),
        (SfxId.MedicHeal, 0.7f),
        (SfxId.ShapePop, 0.75f),
        (SfxId.ShapeStreak, 0.8f),

        // UI 소리 볼륨은 파일마다 음량(K-가중)을 재서 정했다. 자주 듣는 소리는 게임 효과음보다 작게, 축하 소리는 비슷하게 맞췄고
        // 목표 알림은 클리어 징글보다 작다. 짧은 클릭은 1이어도 가장 작게 들린다.
        (SfxId.UiClick, 1f),
        (SfxId.UiPopupOpen, 0.65f),
        (SfxId.UiPopupClose, 0.45f),
        (SfxId.UiLocked, 0.75f),
        (SfxId.UiToastQuest, 0.65f),
        (SfxId.UiToastAchievement, 0.6f),
        (SfxId.UiClaim, 0.7f),
        (SfxId.UiClaimAll, 1f),
        (SfxId.UiCoinCount, 0.95f),
        (SfxId.UiStar, 0.55f),
        (SfxId.UiNewBest, 0.8f),
        (SfxId.UiWarn, 0.7f),
        (SfxId.UiReset, 0.65f),
        (SfxId.UiPause, 0.55f),
        (SfxId.UiResume, 0.5f),
        (SfxId.UiStageIntro, 0.9f),

        (SfxId.ItemLand, 0.36f),
        (SfxId.NewElement, 0.75f),
        (SfxId.Finish, 1f),
        (SfxId.Ready, 0.44f),
        (SfxId.Go, 1f),
        (SfxId.ComboGoal, 0.52f),
        (SfxId.BulletCancel, 0.66f),
        (SfxId.RunOut, 0.7f),
        (SfxId.PickupAttack, 0.93f),
        (SfxId.PickupGuard, 1f),
        (SfxId.PickupSlow, 0.68f),
        (SfxId.EffectTick, 0.92f),
        (SfxId.EffectEnd, 0.55f),
        (SfxId.EnemyShot, 0.56f),
        (SfxId.BossAppear, 1f),
        (SfxId.BossRegen, 0.57f),
        (SfxId.ChameleonShift, 0.32f),
        (SfxId.DiveStart, 0.95f),
        (SfxId.CampaignClear, 1f),

        // 적 개편 소리: 기존 적 사건 소리의 음량(K-가중 실효 -16~-20)에 맞춰 파일마다 재서 정했다.
        // 짧은 "탁" 소리(폭죽·애벌레 마디·씨앗)는 파일에 부드러운 압축을 걸어 음량을 올렸다.
        (SfxId.Swallow, 0.64f),
        (SfxId.BalloonInflate, 0.39f),
        (SfxId.Firework, 1f),
        (SfxId.Teleport, 0.39f),
        (SfxId.Fog, 0.56f),
        (SfxId.OnionPeel, 0.64f),
        (SfxId.MotherBirth, 0.7f),
        (SfxId.Dye, 0.94f),
        (SfxId.CaterpillarDrop, 1f),
        (SfxId.ShellRoll, 0.92f),
        (SfxId.Honey, 0.68f),
        (SfxId.SeedPlant, 0.84f),

        // 영웅 아이템 획득음: 짝인 일반 소리보다 조금 크고 화려하게 들리도록 실효 음량을 -10.5 부근에 맞췄다.
        (SfxId.HeroAttack, 0.85f),
        (SfxId.HeroGuard, 1f),
        (SfxId.HeroSlow, 0.85f),
        (SfxId.HeroHeal, 0.88f),
        (SfxId.HeroBomb, 0.95f),

        // 골드 연출 코인 소리는 한 번에 여러 개가 이어져서 작게(실효 -17.5~-19.5), 구매 소리는 받기·모두 받기보다 조금 크게 맞췄다.
        (SfxId.UiCoinSpawn, 0.66f),
        (SfxId.UiCoinArrive, 0.44f),
        (SfxId.UiCoinDepart, 0.67f),
        (SfxId.UiUpgrade, 0.8f)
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

        SoundSet sounds = GameAssets.Sounds;
        foreach (var entry in Table)
        {
            int index = (int)entry.Id;
            _clips[index] = sounds != null ? sounds.Sfx(entry.Id) : null;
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
            case SfxId.UiCoinSpawn:
            case SfxId.UiCoinArrive:
            case SfxId.UiCoinDepart: return 0.02f; // 코인이 0.035초 간격으로 이어진다
            default: return 0.04f;
        }
    }

    public void Play(SfxId id, float pitch, float volume)
    {
        int index = (int)id;
        AudioClip clip = _clips[index];
        if (clip == null) return;

        // 같은 소리가 한 프레임에 겹치지 않게 한다. (물풍선 연쇄 등) 자주 나는 적 소리는 간격을 더 둔다.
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
