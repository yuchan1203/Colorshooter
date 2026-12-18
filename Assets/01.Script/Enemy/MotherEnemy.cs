using System.Collections.Generic;
using UnityEngine;

// 어미 슬라임(GameDesign 6.1, 엘리트): 화면 위쪽(y=3)에 멈춰 10초 머문 뒤 다시 내려간다. 머무는 동안 4초마다
// 자기 색에 든 원색 하나를 가진 작은 새끼(일반 적, 크기 0.75배)를 낳는다. 새끼는 동시에 4마리까지.
// 새끼는 웨이브 시트에 없으므로 구성 규칙 1(최소 적 수)에 들지 않는다.
public class MotherEnemy : NormalEnemy
{
    [SerializeField] private float _stopY = 3f;
    [SerializeField] private float _stayTime = 10f;
    [SerializeField] private float _birthInterval = 4f;
    [SerializeField] private int _maxChildren = 4;
    [SerializeField] private float _childScale = 0.75f;
    [SerializeField] private float _firstBirth = 1.2f;

    private readonly List<Enemy> _children = new List<Enemy>();
    private float _stay = -1f;      // 머문 시간. 음수면 아직 멈추지 않았다
    private float _birthTimer;

    protected override void Move()
    {
        bool staying = _stay >= 0f && _stay < _stayTime;
        if (_stay < 0f && transform.position.y <= _stopY)
        {
            _stay = 0f;
            _birthTimer = _firstBirth;
            staying = true;
        }
        if (!staying)
        {
            base.Move();
            return;
        }

        _stay += Dt;
        _birthTimer -= Dt;
        if (_birthTimer > 0f) return;
        _birthTimer = _birthInterval;
        GiveBirth();
    }

    private void GiveBirth()
    {
        _children.RemoveAll(c => c == null || !c.IsInPlay);
        if (_children.Count >= _maxChildren || Spawner == null) return;

        var primaries = new List<ColorType>();
        foreach (ColorType primary in ColorTypeExtensions.Primaries)
            if (CurrentColor.Has(primary)) primaries.Add(primary);
        if (primaries.Count == 0) return;

        Vector2 at = (Vector2)transform.position + new Vector2(Random.Range(-0.35f, 0.35f), -0.45f * transform.lossyScale.y);
        Enemy child = Spawner.SpawnWorld(EnemyKind.Normal, primaries[Random.Range(0, primaries.Count)], HitMode, SpeedMultiplier, at);
        if (child == null) return;
        child.ScaleBase(_childScale);
        _children.Add(child);
        Pulse(0.12f, 0.35f);
        Juice.Split(at, child.CurrentColor, false);
        Juice.Sfx(SfxId.MotherBirth);
    }

}
