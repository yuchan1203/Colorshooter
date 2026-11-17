using System;
using UnityEngine;

// 편대의 한 칸. X는 편대 중심 기준 좌우 오프셋, Y는 위쪽으로 얼마나 뒤에서 내려오는지(월드 단위).
[Serializable]
public class FormationSlot
{
    public float X;
    public float Y;
    public ColorType Color = ColorType.Red;
}

// 편대(대형) 하나. 한 번 스폰할 때 모든 칸이 동시에 생성되어 같은 속도로 내려온다.
[Serializable]
public class FormationData
{
    public string Name;
    public FormationSlot[] Slots;
}

// 필터 게이트 배치 정보. 플레이어 탄이 통과하면 탄 색에 Color가 OR로 합쳐진다.
[Serializable]
public class GateData
{
    public ColorType Color = ColorType.Green;
    public float X = 0f;
    public float Y = -2f;
    public float Width = 1.6f;
    public float MoveRange = 0f;   // 0이면 고정형, 0보다 크면 좌우로 이 폭만큼 왕복
    public float MoveSpeed = 1f;   // 왕복 속도 (라디안/초)
}

// 세로 레이저 레인 배치 정보. 대기 → 예고 → 발사를 반복하며, 발사 중 빔 안에 있으면 플레이어가 피해를 입는다.
[Serializable]
public class LaserData
{
    public float X = 0f;
    public float SweepRange = 0f;   // 0보다 크면 좌우로 이 폭만큼 왕복
    public float SweepSpeed = 1f;   // 왕복 속도 (라디안/초)
    public float StartDelay = 4f;   // 스테이지 시작 후 첫 주기가 시작되기까지
    public float Interval = 5f;     // 발사가 끝난 뒤 다음 예고까지 대기
    public float WarnTime = 1.4f;   // 예고선 표시 시간
    public float ActiveTime = 0.6f; // 빔이 켜져 있는 시간
    public float Width = 0.9f;      // 빔 굵기
}

// 한 웨이브. 편대(Formations)가 있으면 편대를 Count번, 없으면 색 후보(Colors)에서 Count마리를 interval 간격으로 스폰한다.
[Serializable]
public class WaveData
{
    [TextArea] public string Hint;                 // 웨이브 시작 시 화면에 표시할 안내 문구 (비우면 유지)
    public EnemyKind Kind = EnemyKind.Normal;      // 이 웨이브에 등장하는 적 종류
    public ColorType[] Colors;                     // 편대가 없을 때 쓰는 색 후보
    public FormationData[] Formations;             // 있으면 매번 이 중 하나를 무작위로 스폰
    public bool MirrorRandomly = true;             // 편대를 좌우로 무작위 반전할지
    public int Count = 5;                          // 스폰 횟수 (편대일 때는 편대 수)
    public float Interval = 1.5f;
    public float SpeedMultiplier = 1f;
    public float DelayAfter = 2f;                  // 웨이브 종료 후 다음 웨이브까지 대기
    public GameObject PrefabOverride;              // 스폰 테이블 대신 쓸 프리팹 (흡수형, 보스)
    public ItemType[] SupplyItems;                 // 웨이브 시작 때 위에서 떨어뜨릴 보급 아이템 (튜토리얼/보급용)
}

// 스테이지 데이터. 타격 모드와 웨이브 목록을 정의한다.
[CreateAssetMenu(menuName = "ColorShooter/Stage Config", fileName = "StageConfig")]
public class StageConfig : ScriptableObject
{
    public string StageName = "Stage";
    public HitMode HitMode = HitMode.Safe;
    public WaveData[] Waves;

    public GameObject GatePrefab;                        // 필터 게이트 프리팹 (Gates를 쓰는 스테이지에서 지정)
    public GateData[] Gates;                             // 스테이지 시작 때 배치할 필터 게이트
    public bool BulletCancel;                            // 플레이어 탄으로 적 탄을 상쇄할 수 있는지 (15번~)

    public float RuleFlipPhase = 0f;                     // 0보다 크면 이 간격(초)마다 타격 모드가 안전 ↔ 토글로 반전된다
    public float RuleFlipWarn = 2f;                      // 반전 직전 경고 시간(초)
    public LaserData[] Lasers;                           // 스테이지 시작 때 배치할 레이저 레인
    public int ComboGoal = 6;                            // 별 3개 조건: 피격 0회 + 최대 콤보가 이 값 이상

    [Range(0f, 1f)] public float ItemDropChance = 0f;   // 적 처치 시 아이템 드롭 확률
    public ItemType[] ItemPool;                          // 드롭 후보 (같은 종류를 여러 번 넣어 가중치 조절)
}
