using UnityEngine;

// 게임 전역 에셋의 루트. Resources에는 이 에셋(Resources/GameAssets)과 막별 배경만 두고, 나머지 전역 에셋은 여기서 직접 참조한다.
// 직접 참조는 GUID로 연결되므로 폴더를 옮기거나 이름을 바꿔도 끊기지 않는다. 연결이 빠지면 인스펙터에 None으로 보인다.
[CreateAssetMenu(menuName = "ColorShooter/Game Assets", fileName = "GameAssets")]
public class GameAssets : ScriptableObject
{
    public const string ResourceName = "GameAssets";

    [SerializeField] private UIPalette _uiPalette;
    [SerializeField] private EnemyArtSet _enemyArt;
    [SerializeField] private ItemArtSet _itemArt;
    [SerializeField] private StageMapArtSet _stageMapArt;
    [SerializeField] private ItemConfig _items;
    [SerializeField] private IntroCards _introCards;
    [SerializeField] private GoldRewardConfig _goldReward;
    [SerializeField] private StagePacingConfig _stagePacing;
    [SerializeField] private SoundSet _sounds;
    [SerializeField] private UpgradeConfig _upgrades;
    [SerializeField] private CodexConfig _codex;
    [Tooltip("스테이지 목록. 메인 화면의 개발용 막 공개 연출 다시 보기가 쓴다")]
    [SerializeField] private CampaignConfig _campaign;
    [Tooltip("Docs/Data/Goals에서 만든 퀘스트·업적 표")]
    [SerializeField] private TextAsset _goalTable;

    private static GameAssets _instance;
    private static UIPalette _defaultPalette;

    // 도메인 리로드가 꺼져 있어 플레이를 다시 시작할 때 캐시를 지운다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _instance = null;

    private static GameAssets Instance
    {
        get
        {
            if (_instance == null) _instance = Resources.Load<GameAssets>(ResourceName);
            return _instance;
        }
    }

    // 연결이 빠져도 UI가 7.3 기본색으로 그려지도록, 없으면 초깃값 팔레트를 한 번 만들어 쓴다.
    public static UIPalette UIPalette
    {
        get
        {
            if (Instance != null && Instance._uiPalette != null) return Instance._uiPalette;
            if (_defaultPalette == null)
            {
                _defaultPalette = CreateInstance<UIPalette>();
                _defaultPalette.hideFlags = HideFlags.HideAndDontSave;
            }
            return _defaultPalette;
        }
    }

    public static EnemyArtSet EnemyArt => Instance != null ? Instance._enemyArt : null;
    public static ItemArtSet ItemArt => Instance != null ? Instance._itemArt : null;
    public static StageMapArtSet StageMapArt => Instance != null ? Instance._stageMapArt : null;
    public static ItemConfig Items => Instance != null ? Instance._items : null;
    public static IntroCards IntroCards => Instance != null ? Instance._introCards : null;
    public static GoldRewardConfig GoldReward => Instance != null ? Instance._goldReward : null;
    public static StagePacingConfig StagePacing => Instance != null ? Instance._stagePacing : null;
    public static CampaignConfig Campaign => Instance != null ? Instance._campaign : null;
    public static SoundSet Sounds => Instance != null ? Instance._sounds : null;
    public static UpgradeConfig Upgrades => Instance != null ? Instance._upgrades : null;
    public static CodexConfig Codex => Instance != null ? Instance._codex : null;
    public static TextAsset GoalTable => Instance != null ? Instance._goalTable : null;
}
