using System;
using UnityEngine;

// 편대의 한 칸. X는 편대 중심 기준 오프셋, Y는 위쪽으로 얼마나 뒤에서 내려오는지(월드 단위).
[Serializable]
public class FormationSlot
{
    public float X;
    public float Y;
    public ColorType Color = ColorType.Red;
}

// 편대: 모든 칸이 함께 스폰되어 같은 속도로 내려온다.
[Serializable]
public class FormationData
{
    public string Name;
    public FormationSlot[] Slots;
}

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

[Serializable]
public class LaserData
{
    public float X = 0f;
    public float SweepRange = 0f;   // 0보다 크면 좌우로 이 폭만큼 왕복
    public float SweepSpeed = 1f;   // 왕복 속도 (라디안/초)
    public float StartDelay = 4f;   // 스테이지 시작 후 첫 주기가 시작되기까지
    public float Interval = 5f;     // 발사가 끝난 뒤 다음 예고까지 대기
    public float WarnTime = 1.4f;
    public float ActiveTime = 0.6f;
    public float Width = 0.9f;
}

// 편대가 있으면 편대를 Count번, 없으면 Colors에서 고른 색으로 Count마리를 스폰한다.
[Serializable]
public class WaveData
{
    [TextArea] public string Hint;                 // 비우면 이전 문구 유지
    public EnemyKind Kind = EnemyKind.Normal;
    public ColorType[] Colors;
    public FormationData[] Formations;             // 매번 이 중 하나를 무작위로 스폰
    public bool MirrorRandomly = true;
    public int Count = 5;                          // 편대일 때는 편대 수
    public float Interval = 1.5f;
    public float SpeedMultiplier = 1f;
    public float DelayAfter = 2f;
    public GameObject PrefabOverride;              // 스폰 테이블 대신 쓸 프리팹
    public ItemType[] SupplyItems;                 // 웨이브 시작 때 떨어뜨릴 보급 아이템
}

[CreateAssetMenu(menuName = "ColorShooter/Stage Config", fileName = "StageConfig")]
public class StageConfig : ScriptableObject
{
    public string StageName = "Stage";
    public HitMode HitMode = HitMode.Safe;
    public WaveData[] Waves;

    public GameObject GatePrefab;
    public GateData[] Gates;
    public bool BulletCancel;

    public float RuleFlipPhase = 0f;                     // 0보다 크면 이 간격(초)마다 타격 모드가 안전 ↔ 토글로 반전
    public float RuleFlipWarn = 2f;
    public LaserData[] Lasers;
    public int ComboGoal = 6;                            // 별 3개 조건: 피격 0회 + 최대 콤보가 이 값 이상

    [Range(0f, 1f)] public float ItemDropChance = 0f;
    public ItemType[] ItemPool;                          // 같은 종류를 여러 번 넣어 가중치 조절
}
