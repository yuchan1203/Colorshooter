using UnityEngine;
using UnityEngine.Serialization;

// 진행 속도 보정 수치(GameDesign 5.5). 03.Data/StagePacingConfig.asset(GameAssets에서 참조)에서 플레이 테스트하며 조정한다. 에셋이 없으면 기본값을 쓴다.
[CreateAssetMenu(menuName = "ColorShooter/Stage Pacing Config", fileName = "StagePacingConfig")]
public class StagePacingConfig : ScriptableObject
{
    [Tooltip("끄면 진행 속도가 늘 1배다. 실력 지표는 계속 계산한다(개발자 표시용).")]
    [SerializeField, FormerlySerializedAs("Enabled")] private bool _enabled = true;

    [Header("속도 범위")]
    [SerializeField, FormerlySerializedAs("MinSpeed")] private float _minSpeed = 0.8f;
    [SerializeField, FormerlySerializedAs("MaxSpeed")] private float _maxSpeed = 1.2f;
    [Tooltip("1번부터 이 번호까지(튜토리얼)는 상한을 EasyMaxSpeed로 낮춘다.")]
    [SerializeField, FormerlySerializedAs("EasyStageCount")] private int _easyStageCount = 5;
    [SerializeField, FormerlySerializedAs("EasyMaxSpeed")] private float _easyMaxSpeed = 1.1f;

    [Header("속도 변화 (초당)")]
    [SerializeField, FormerlySerializedAs("RiseRate")] private float _riseRate = 0.01f;
    [SerializeField, FormerlySerializedAs("FallRate")] private float _fallRate = 0.03f;
    [Tooltip("플레이 시작 뒤 지표만 모으고 속도는 1배로 두는 시간(초)")]
    [SerializeField, FormerlySerializedAs("WarmupTime")] private float _warmupTime = 6f;
    [Tooltip("피격 뒤 속도를 올리지 않는 시간(초)")]
    [SerializeField, FormerlySerializedAs("HitHoldTime")] private float _hitHoldTime = 8f;

    [Header("실력 지표")]
    [Tooltip("지표가 신호를 따라가는 반응 시간(초)")]
    [SerializeField, FormerlySerializedAs("ResponseTime")] private float _responseTime = 8f;
    [Tooltip("적 하나를 처리할 때마다 최근 처리 평가가 그 신호 쪽으로 옮겨 가는 비율")]
    [Range(0f, 1f)] [SerializeField, FormerlySerializedAs("HandlingWeight")] private float _handlingWeight = 0.3f;

    [Header("처치 신호")]
    [Tooltip("처치 높이 비율(등장 높이 1, 플레이어 높이 0)이 이 값 이상이면 +1")]
    [SerializeField, FormerlySerializedAs("EarlyKillHeight")] private float _earlyKillHeight = 0.65f;
    [Tooltip("이 값 이하면 -1. 사이는 비례")]
    [SerializeField, FormerlySerializedAs("LateKillHeight")] private float _lateKillHeight = 0.35f;
    [Tooltip("자리 잡는 적(사격형·돌진형)을 자리 잡은 뒤 이 시간 안에 잡으면 +1")]
    [SerializeField, FormerlySerializedAs("FastHoverKill")] private float _fastHoverKill = 2f;
    [Tooltip("이 시간 이상 걸리면 -1. 사이는 비례")]
    [SerializeField, FormerlySerializedAs("SlowHoverKill")] private float _slowHoverKill = 6f;

    [Header("압박 신호")]
    [SerializeField, FormerlySerializedAs("PressureInterval")] private float _pressureInterval = 0.5f;
    [Tooltip("화면 안 적이 이 수 이하면 수로는 압박 없음")]
    [SerializeField, FormerlySerializedAs("CalmEnemyCount")] private int _calmEnemyCount = 4;
    [Tooltip("화면 안 적이 이 수 이상이면 최대 압박")]
    [SerializeField, FormerlySerializedAs("CrowdedEnemyCount")] private int _crowdedEnemyCount = 8;
    [Tooltip("가장 낮은 적이 화면 아래 이 비율 안으로 들어오면 깊을수록 압박")]
    [Range(0f, 1f)] [SerializeField, FormerlySerializedAs("DangerZone")] private float _dangerZone = 0.3f;

    [Header("사건 (지표에서 바로 뺀다)")]
    [Tooltip("피격(방어막으로 막은 것 포함)")]
    [SerializeField, FormerlySerializedAs("HitPenalty")] private float _hitPenalty = 0.5f;
    [Tooltip("적이 처치되지 않고 화면 아래로 빠짐")]
    [SerializeField, FormerlySerializedAs("EscapePenalty")] private float _escapePenalty = 0.2f;
    [Tooltip("틀린 색으로 쏴 색이 더해짐")]
    [SerializeField, FormerlySerializedAs("WrongColorPenalty")] private float _wrongColorPenalty = 0.05f;

    [Header("콤보")]
    [Tooltip("콤보 판정 시간(2초)을 스테이지 시간으로 잰다. 느려지면 실제 판정 시간도 길어진다.")]
    [SerializeField, FormerlySerializedAs("ScaleComboWindow")] private bool _scaleComboWindow = true;

    public bool Enabled => _enabled;
    public float MinSpeed => _minSpeed;
    public float MaxSpeed => _maxSpeed;
    public int EasyStageCount => _easyStageCount;
    public float EasyMaxSpeed => _easyMaxSpeed;
    public float RiseRate => _riseRate;
    public float FallRate => _fallRate;
    public float WarmupTime => _warmupTime;
    public float HitHoldTime => _hitHoldTime;
    public float ResponseTime => _responseTime;
    public float HandlingWeight => _handlingWeight;
    public float EarlyKillHeight => _earlyKillHeight;
    public float LateKillHeight => _lateKillHeight;
    public float FastHoverKill => _fastHoverKill;
    public float SlowHoverKill => _slowHoverKill;
    public float PressureInterval => _pressureInterval;
    public int CalmEnemyCount => _calmEnemyCount;
    public int CrowdedEnemyCount => _crowdedEnemyCount;
    public float DangerZone => _dangerZone;
    public float HitPenalty => _hitPenalty;
    public float EscapePenalty => _escapePenalty;
    public float WrongColorPenalty => _wrongColorPenalty;
    public bool ScaleComboWindow => _scaleComboWindow;

    private static StagePacingConfig _instance;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _instance = null;

    public static StagePacingConfig Instance
    {
        get
        {
            if (_instance == null) _instance = GameAssets.StagePacing;
            if (_instance == null) _instance = CreateInstance<StagePacingConfig>();
            return _instance;
        }
    }

    // 스테이지 번호(0부터)에 맞는 속도 상한
    public float SpeedCap(int stageIndex)
    {
        return stageIndex < EasyStageCount ? Mathf.Min(MaxSpeed, EasyMaxSpeed) : MaxSpeed;
    }
}
