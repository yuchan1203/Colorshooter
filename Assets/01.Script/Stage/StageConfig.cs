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
    public ColorType[] InnerColors;                // 시트의 "속 색": 양파의 속 색(무작위로 하나), 애벌레의 머리 뒤 마디 색(차례대로)
    public bool StartWithPrevious;                 // 앞 웨이브와 같이 시작한다(동시 시작). 다음 웨이브는 함께 시작한 웨이브가 모두 끝난 뒤 시작
}

// 보스 스테이지마다 다른 보스(GameDesign 6.1). 보스 프리팹은 하나이고, 나올 때 이 값으로 덮어쓴다.
[Serializable]
public class BossSettings
{
    public int Shells = 3;
    public bool Regen = true;             // 한동안 맞지 않으면 벗긴 색이 되살아난다
    public float FireInterval = 2.2f;     // 0이면 쏘지 않는다
    public float SummonInterval = 7f;     // 0이면 부르지 않는다
    public int MaxMinions = 8;
    public GameObject[] Minions;          // 졸개 프리팹(무작위로 고른다). 비면 일반 적
    public float Scale = 1f;              // 프리팹 크기에 곱한다
    public BossType Type;                 // 보스 10종 중 무엇인지(그림·고유 패턴, GameDesign 6.1.1)
    public ColorType[] ShellColors;       // 껍질마다의 색(겉 → 속). 비면 흰색
    public BossShot Shot;                 // 탄 모양(부채꼴·조준탄)
}

// 스테이지 데이터. Docs/Data/Stages의 표 파일에서 StageSheetImporter가 만든다. 에셋을 손으로 고치지 않는다.
[CreateAssetMenu(menuName = "ColorShooter/Stage Config", fileName = "StageConfig")]
public class StageConfig : ScriptableObject
{
    public string StageName = "Stage";
    public StageKind Kind = StageKind.Normal;
    public HitMode HitMode = HitMode.Safe;
    public string[] IntroElements;                       // 새 기믹 스테이지가 소개하는 요소(시트의 '소개 요소' 이름)
    public WaveData[] Waves;

    public LaserData[] Lasers;
    public int ComboGoal = 6;                            // 별 3개 조건: 피격 0회 + 최대 콤보가 이 값 이상

    public ItemType[] ItemPool;                          // 같은 종류를 여러 번 넣어 가중치 조절. 드롭 확률은 모든 스테이지 공통(업그레이드, GameDesign 6.2)

    public bool HasBoss;                                 // 켜져 있으면 나오는 보스에 Boss 값을 덮어쓴다
    public string BossName;
    public BossSettings Boss;
}
