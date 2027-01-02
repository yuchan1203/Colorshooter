using UnityEngine;

public static class CampaignProgress
{
    public const int TotalStages = 50;
    public const int StagesPerAct = 10;      // 막 하나의 스테이지 수(GameDesign 5.4). 막의 마지막 스테이지가 막 보스다
    public const int BossInterval = 5;       // 5의 배수 번호가 보스 스테이지다. 끝자리 5는 중간 보스, 0은 막 보스
    public const string MainSceneName = "MainScene";
    public const string StageSelectSceneName = "StageSelectScene";
    public const string GameSceneName = "GameScene";
    public const string PrologueSceneName = "PrologueScene";
    public const string EndingSceneName = "EndingScene";

    private const string ClearedKey = "ColorShooter.ClearedStages";
    private const string DevUnlockKey = "ColorShooter.DevUnlockAll";
    private const string BestScoreKeyFormat = "ColorShooter.BestScore.{0}";
    private const string StarsKeyFormat = "ColorShooter.Stars.{0}";
    private const string SaveVersionKey = "ColorShooter.SaveVersion";
    private const string PrologueSeenKey = "ColorShooter.PrologueSeen";
    private const string EndingSeenKey = "ColorShooter.EndingSeen";
    private const string ActRevealSeenKey = "ColorShooter.ActRevealSeen";

    // 저장 버전. 스테이지 번호 체계가 바뀌면 올리고, 낮은 버전의 저장은 한 번 초기화한다.
    // 1 → 2: 스테이지 10개 → 20개로 재구성(전부 초기화)
    // 2 → 3: 스테이지 20개 → 25개로 재구성(캠페인 진행만 초기화)
    // 3 → 4: 스테이지 25개 → 50개로 재구성(캠페인 진행만 초기화. 골드·통계·퀘스트·업적·도감은 남는다)
    private const int CurrentSaveVersion = 4;

    // 스테이지 번호(1부터)가 보스 스테이지인가. 중간 보스는 5·15·25·35·45번, 막 보스는 10·20·30·40·50번이다.
    public static bool IsBossNumber(int stageNumber) => stageNumber > 0 && stageNumber % BossInterval == 0;

    public static bool IsActBossNumber(int stageNumber) => stageNumber > 0 && stageNumber % StagesPerAct == 0;

    public static bool IsMidBossNumber(int stageNumber) => IsBossNumber(stageNumber) && !IsActBossNumber(stageNumber);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void MigrateSave()
    {
        int version = SaveStore.GetInt(SaveVersionKey, 1);
        if (version >= CurrentSaveVersion) return;

        if (version < 2) ResetAll();
        else ResetCampaign();
        SaveStore.SetInt(SaveVersionKey, CurrentSaveVersion);
        SaveStore.Save();
    }

    // ── 막 공개(GameDesign 5.2) ──
    // 막 보스(10·20·30·40번)를 깨야 다음 막이 공개된다. 공개되지 않은 막은 지도에서 구름이 가린다.
    // 계산은 저장소를 건드리지 않는 순수 함수(ActsRevealedBy·ActToRevealOnClear)에 두고 시험한다.
    public const int TotalActs = TotalStages / StagesPerAct;

    // 클리어 수 cleared일 때 공개된 막의 수(1막은 늘 공개).
    public static int ActsRevealedBy(int cleared) => Mathf.Clamp(cleared / StagesPerAct + 1, 1, TotalActs);

    // stageIndex(0부터)를 깨기 전 클리어 수가 clearedBefore일 때, 이번 클리어로 새로 공개되는 막의 번호(0부터)를 돌려준다. 없으면 -1.
    // 처음 깬 판에서만 나오고(다시 깬 판은 -1), 한꺼번에 여러 막이 열려도 가장 뒤 막 하나를 돌려준다(개발자 해금으로 건너뛴 경우).
    public static int ActToRevealOnClear(int stageIndex, int clearedBefore)
    {
        int clearedAfter = stageIndex + 1;
        if (clearedAfter <= clearedBefore) return -1;

        int before = ActsRevealedBy(clearedBefore);
        int after = ActsRevealedBy(clearedAfter);
        return after > before ? after - 1 : -1;
    }

    // 막의 첫 스테이지 번호(0부터)
    public static int FirstStageOfAct(int act) => act * StagesPerAct;

    public static int ActOfStage(int stageIndex) => Mathf.Clamp(stageIndex / StagesPerAct, 0, TotalActs - 1);

    // 지금 공개된 막의 수. 개발자 전체 해금이 켜져 있으면 모두 공개한다.
    public static int RevealedActs => DevUnlockAll ? TotalActs : ActsRevealedBy(ClearedCount);

    public static bool IsActRevealed(int act) => act >= 0 && act < RevealedActs;

    public static bool IsStageRevealed(int stageIndex) => IsActRevealed(ActOfStage(stageIndex));

    // 공개 연출을 끝까지 본(또는 건너뛴) 막의 수. 1막은 늘 본 것이다. 연출을 못 본 공개는 RevealedActs와의 차이다.
    public static int SeenActs => Mathf.Clamp(SaveStore.GetInt(ActRevealSeenKey, 1), 1, TotalActs);

    // 연출을 끝냈을 때(건너뛰기 포함) 부른다. 줄어들지 않는다. 지금 저장한다.
    public static void MarkActsSeen(int acts)
    {
        acts = Mathf.Clamp(acts, 1, TotalActs);
        if (acts <= SeenActs) return;

        SaveStore.SetInt(ActRevealSeenKey, acts);
        SaveStore.Save();
    }

    // 공개됐지만 연출을 못 본 막을 연출 없이 본 것으로 친다(지도에 들어올 때). 개발자 해금은 공개 상태가 아니라 해당 없다.
    public static void SettleUnseenActs() => MarkActsSeen(ActsRevealedBy(ClearedCount));

    // 0부터 시작, 씬 간 전달용
    public static int SelectedStageIndex { get; set; }

    // 프롤로그(GameDesign 8.9)를 끝까지 보거나 건너뛰었다. 진행 초기화 때 함께 지워 다시 보게 한다.
    public static bool PrologueSeen
    {
        get => SaveStore.GetInt(PrologueSeenKey, 0) == 1;
        set => SaveStore.SetInt(PrologueSeenKey, value ? 1 : 0);
    }

    // 엔딩(GameDesign 8.13)을 끝까지 보거나 건너뛰었다. 진행 초기화 때 함께 지운다.
    public static bool EndingSeen
    {
        get => SaveStore.GetInt(EndingSeenKey, 0) == 1;
        set => SaveStore.SetInt(EndingSeenKey, value ? 1 : 0);
    }

    public static int ClearedCount => SaveStore.GetInt(ClearedKey, 0);

    // 개발용 우회: 모든 스테이지 입장 허용. 개발자 모드가 켜져 있을 때만 쓸 수 있고 효과가 있다.
    public static bool IsDevUnlockAvailable => GameSettings.DevMode;

    public static bool DevUnlockAll
    {
        get => IsDevUnlockAvailable && SaveStore.GetInt(DevUnlockKey, 0) == 1;
        set
        {
            if (!IsDevUnlockAvailable) return;
            SaveStore.SetInt(DevUnlockKey, value ? 1 : 0);
            SaveStore.Save();
        }
    }

    // N번은 N-1번을 클리어하면 열린다.
    public static bool IsUnlocked(int stageIndex) => DevUnlockAll || stageIndex <= ClearedCount;

    public static bool IsCleared(int stageIndex) => stageIndex < ClearedCount;

    // 클리어 표시·최고 점수·별은 판 정산(StageSettlement)이 골드·통계와 함께 마지막에 한 번 저장한다.
    public static void MarkCleared(int stageIndex)
    {
        if (stageIndex + 1 > ClearedCount) SaveStore.SetInt(ClearedKey, Mathf.Min(stageIndex + 1, TotalStages));
    }

    public static int GetBestScore(int stageIndex)
    {
        return SaveStore.GetInt(string.Format(BestScoreKeyFormat, stageIndex), 0);
    }

    public static bool SubmitScore(int stageIndex, int score)
    {
        if (score <= GetBestScore(stageIndex)) return false;

        SaveStore.SetInt(string.Format(BestScoreKeyFormat, stageIndex), score);
        return true;
    }

    public static int GetStars(int stageIndex)
    {
        return SaveStore.GetInt(string.Format(StarsKeyFormat, stageIndex), 0);
    }

    public static void SubmitStars(int stageIndex, int stars)
    {
        if (stars <= GetStars(stageIndex)) return;

        SaveStore.SetInt(string.Format(StarsKeyFormat, stageIndex), stars);
    }

    // 진행 초기화는 골드·통계·퀘스트·업적까지 함께 지운다. 사용자 설정(GameSettings)은 남긴다.
    public static void ResetAll()
    {
        ResetCampaign();
        MetaProfile.ResetAll();
    }

    // 스테이지 진행(클리어 수, 최고 점수, 별)과 프롤로그·엔딩 본 표시를 지운다.
    public static void ResetCampaign()
    {
        SaveStore.DeleteKey(ClearedKey);
        SaveStore.DeleteKey(PrologueSeenKey);
        SaveStore.DeleteKey(EndingSeenKey);
        SaveStore.DeleteKey(ActRevealSeenKey);
        for (int i = 0; i < TotalStages; i++)
        {
            SaveStore.DeleteKey(string.Format(BestScoreKeyFormat, i));
            SaveStore.DeleteKey(string.Format(StarsKeyFormat, i));
        }
        SaveStore.Save();
        SelectedStageIndex = 0;
    }
}
