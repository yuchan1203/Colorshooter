using System;
using UnityEngine;

// 도감 한 페이지의 정의(GameDesign 8.11). 저장 상태는 CodexTracker가 Id로 따로 들고 있다.
[Serializable]
public class CodexPage
{
    [SerializeField] private string _id;
    [SerializeField] private EnemyKind _kind;
    [SerializeField] private string _name;
    [SerializeField] private ColorType _color;
    [SerializeField, TextArea] private string _description;
    [SerializeField] private string _bossName;
    [SerializeField] private int _rings;
    [SerializeField] private float _scale = 1f;
    [SerializeField] private BossType _bossType;

    // 저장 키. 정한 뒤 바꾸지 않는다.
    public string Id => _id;
    public EnemyKind Kind => _kind;
    public string Name => _name;
    public ColorType Color => _color;
    public string Description => _description;
    // 보스만: StageConfig.BossName과 같은 값. 나머지는 빈 문자열
    public string BossName => _bossName;
    // 보스만: 껍질 고리 수. 나머지는 0
    public int Rings => _rings;
    // 그림 크기 배율. 보스만 다르다
    public float Scale => _scale;
    // 보스만: 보스 종류(그림을 고른다). StageConfig.Boss.Type과 같은 값
    public BossType BossType => _bossType;

    public CodexPage(string id, EnemyKind kind, string name, ColorType color, string description, string bossName = "", int rings = 0, float scale = 1f, BossType bossType = BossType.BigSlime)
    {
        _id = id;
        _kind = kind;
        _name = name;
        _color = color;
        _description = description;
        _bossName = bossName;
        _rings = rings;
        _scale = scale;
        _bossType = bossType;
    }
}
