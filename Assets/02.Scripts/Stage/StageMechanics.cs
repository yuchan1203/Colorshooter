using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

// 웨이브 밖의 스테이지 장치: 필터 게이트, 레이저 레인, 룰 반전, 적 탄 상쇄.
// StageManager가 플레이를 시작할 때 Begin, 판이 끝나면 Stop, 씬을 떠날 때 Dispose를 부른다.
// 장치를 새로 더할 때는 이 클래스의 Begin·Stop·Clear·Dispose만 고친다.
public sealed class StageMechanics : IDisposable
{
    private readonly StageConfig _stage;
    private readonly Transform _player;
    private readonly Action<string> _showHint;
    private readonly List<GameObject> _objects = new List<GameObject>();
    private bool _running;

    public StageMechanics(StageConfig stage, Transform player, Action<string> showHint)
    {
        _stage = stage;
        _player = player;
        _showHint = showHint;
    }

    // 룰 반전은 스테이지 시간으로 도는 코루틴이라 StageManager에서 돌린다.
    public void Begin(MonoBehaviour host)
    {
        _running = true;
        EnemyBullet.CancelEnabled = _stage.BulletCancel;
        SpawnGates();
        SpawnLasers();
        if (_stage.RuleFlipPhase > 0f) host.StartCoroutine(RunRuleFlip());
    }

    // 판이 끝나면(클리어·게임오버) 룰 반전을 멈추고 레이저를 끈다. 게이트는 결과 화면 뒤에 그대로 남는다.
    public void Stop()
    {
        _running = false;
        for (int i = _objects.Count - 1; i >= 0; i--)
        {
            GameObject obj = _objects[i];
            if (obj == null || obj.GetComponent<LaserLane>() == null) continue;
            Object.Destroy(obj);
            _objects.RemoveAt(i);
        }
    }

    // 개발용 즉시 클리어: 게이트까지 지운다.
    public void Clear()
    {
        Stop();
        foreach (GameObject obj in _objects)
        {
            if (obj != null) Object.Destroy(obj);
        }
        _objects.Clear();
    }

    // 씬을 떠날 때 다음 판에 남지 않게 전역 설정을 되돌린다.
    public void Dispose()
    {
        Stop();
        EnemyBullet.CancelEnabled = false;
    }

    private void SpawnGates()
    {
        if (_stage.GatePrefab == null || _stage.Gates == null) return;

        foreach (GateData data in _stage.Gates)
        {
            GameObject obj = Object.Instantiate(_stage.GatePrefab, new Vector2(data.X, data.Y), Quaternion.identity);
            if (obj.TryGetComponent<ColorGate>(out var gate))
            {
                gate.Init(data.Color, data.Width, data.MoveRange, data.MoveSpeed);
            }
            _objects.Add(obj);
        }
    }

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

    // 룰 반전: RuleFlipPhase초마다 타격 모드가 바뀌며, 직전에 경고를 띄운다.
    // 웨이브와 박자가 어긋나지 않도록 스테이지 시간으로 잰다.
    private IEnumerator RunRuleFlip()
    {
        float phase = _stage.RuleFlipPhase;
        float warn = Mathf.Clamp(_stage.RuleFlipWarn, 0.5f, phase * 0.5f);

        while (_running)
        {
            yield return StageClock.Wait(phase - warn);
            if (!_running) yield break;

            bool toToggle = GameRules.Resolve(_stage.HitMode) == HitMode.Safe;
            _showHint(toToggle ? "곧 규칙이 반전돼요! 틀린 색에 페널티가 붙어요" : "곧 안전 규칙으로 돌아가요");
            yield return StageClock.Wait(warn);
            if (!_running) yield break;

            GameRules.Flipped = !GameRules.Flipped;
            bool nowToggle = GameRules.Resolve(_stage.HitMode) == HitMode.Toggle;
            Juice.RuleFlip(nowToggle);
            _showHint(nowToggle ? "위험 구간! 틀린 색을 쏘면 색이 더해져요" : "안전 구간! 틀린 색을 쏴도 괜찮아요");
        }
    }
}
