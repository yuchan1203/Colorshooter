using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// 웨이브 밖의 스테이지 장치: 레이저 레인.
// StageManager가 플레이를 시작할 때 Begin, 판이 끝나면 Stop, 씬을 떠날 때 Dispose를 부른다.
// 장치를 새로 더할 때는 이 클래스의 Begin·Stop·Clear·Dispose만 고친다.
public sealed class StageMechanics : IDisposable
{
    private readonly StageConfig _stage;
    private readonly Transform _player;
    private readonly List<GameObject> _objects = new List<GameObject>();

    public StageMechanics(StageConfig stage, Transform player)
    {
        _stage = stage;
        _player = player;
    }

    public void Begin()
    {
        SpawnLasers();
    }

    // 판이 끝나면(클리어·게임오버) 레이저를 끈다.
    public void Stop()
    {
        foreach (GameObject obj in _objects)
        {
            if (obj != null) Object.Destroy(obj);
        }
        _objects.Clear();
    }

    // 개발용 즉시 클리어.
    public void Clear() => Stop();

    // 씬을 떠날 때.
    public void Dispose() => Stop();

    private void SpawnLasers()
    {
        if (_stage.Lasers == null) return;

        foreach (LaserData data in _stage.Lasers)
        {
            GameObject obj = new GameObject("LaserLane");
            obj.AddComponent<LaserLane>().Init(data, _player);
            _objects.Add(obj);
        }
    }
}
