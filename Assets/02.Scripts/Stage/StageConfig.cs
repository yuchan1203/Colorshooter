using System;
using UnityEngine;

// 한 웨이브: 정해진 색 후보에서 count마리를 interval 간격으로 스폰한다.
[Serializable]
public class WaveData
{
    [TextArea] public string Hint;                 // 웨이브 시작 시 화면에 표시할 안내 문구 (비우면 유지)
    public ColorType[] Colors;                     // 이 웨이브에서 등장할 색 후보
    public int Count = 5;
    public float Interval = 1.5f;
    public float SpeedMultiplier = 1f;
    public float DelayAfter = 2f;                  // 웨이브 종료 후 다음 웨이브까지 대기
}

// 스테이지 데이터. 타격 모드와 웨이브 목록을 정의한다.
[CreateAssetMenu(menuName = "ColorShooter/Stage Config", fileName = "StageConfig")]
public class StageConfig : ScriptableObject
{
    public string StageName = "Stage";
    public HitMode HitMode = HitMode.Safe;
    public WaveData[] Waves;
}
