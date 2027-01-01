using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

// 스테이지의 웨이브를 순서대로 스폰하고, 모두 스폰한 뒤 적이 전멸할 때까지 기다린다.
// 간격은 스테이지 시간(StageClock)으로 기다려 진행 속도 보정을 따른다.
// '동시 시작' 웨이브는 앞 웨이브와 함께 돌고, 다음 웨이브는 함께 시작한 웨이브가 모두 끝난 뒤 시작한다.
// 마지막 묶음의 웨이브는 마지막 스폰 뒤 간격·대기를 기다리지 않아 마지막 적이 사라지는 순간 클리어된다(GameDesign 5.1).
public sealed class WaveRunner
{
    private readonly StageConfig _stage;
    private readonly EnemySpawner _spawner;
    private readonly ItemDropper _itemDropper;
    private readonly Action<string> _showHint;
    private readonly MonoBehaviour _host;

    public WaveRunner(StageConfig stage, EnemySpawner spawner, ItemDropper itemDropper, Action<string> showHint, MonoBehaviour host)
    {
        _stage = stage;
        _spawner = spawner;
        _itemDropper = itemDropper;
        _showHint = showHint;
        _host = host;
    }

    public IEnumerator Run()
    {
        WaveData[] waves = _stage.Waves;
        int start = 0;
        while (start < waves.Length)
        {
            int end = start + 1;
            while (end < waves.Length && waves[end].StartWithPrevious) end++;
            bool lastGroup = end == waves.Length;

            int running = end - start;
            for (int w = start; w < end; w++)
            {
                _host.StartCoroutine(RunWave(waves[w], lastGroup, () => running--));
            }
            while (running > 0) yield return null;
            start = end;
        }

        yield return new WaitUntil(() => !EnemyRegistry.AnyInPlay());
    }

    private IEnumerator RunWave(WaveData wave, bool lastGroup, Action done)
    {
        if (!string.IsNullOrEmpty(wave.Hint)) _showHint?.Invoke(wave.Hint);
        SpawnSupplyItems(wave);

        for (int i = 0; i < wave.Count; i++)
        {
            if (wave.Formations != null && wave.Formations.Length > 0)
            {
                SpawnFormation(wave);
            }
            else
            {
                ColorType color = wave.Colors[Random.Range(0, wave.Colors.Length)];
                Enemy enemy = _spawner.Spawn(wave.Kind, color, _stage.HitMode, wave.SpeedMultiplier, wave.PrefabOverride);
                if (enemy is BossEnemy boss && _stage.HasBoss) boss.Configure(_stage.Boss);
                SetInner(enemy, wave);
            }
            if (lastGroup && i == wave.Count - 1) break;
            yield return StageClock.Wait(wave.Interval);
        }

        if (!lastGroup) yield return StageClock.Wait(wave.DelayAfter);
        done();
    }

    // 겹이 있는 적(양파)에 웨이브의 속 색을 넘긴다.
    private static void SetInner(Enemy enemy, WaveData wave)
    {
        if (enemy is IInnerColors layered && wave.InnerColors != null && wave.InnerColors.Length > 0) layered.SetInner(wave.InnerColors);
    }

    private void SpawnSupplyItems(WaveData wave)
    {
        if (_itemDropper == null || wave.SupplyItems == null) return;

        // 보급품은 게임 영역 위쪽 땅에 떨어져 길을 따라 내려온다. 여러 개면 좌우로 나눠 놓는다.
        float limit = _spawner.MaxPositionX * 0.8f;
        int count = wave.SupplyItems.Length;
        for (int i = 0; i < count; i++)
        {
            float x = count == 1 ? Random.Range(-limit, limit) : Mathf.Lerp(-limit, limit, (i + Random.Range(0.2f, 0.8f)) / count);
            _itemDropper.SpawnRolled(wave.SupplyItems[i], ItemDropper.SupplyGround(x), true);
        }
    }

    // 편대 전체가 화면 폭 안에 들어오는 범위에서 중심을 무작위로 고른다.
    private void SpawnFormation(WaveData wave)
    {
        FormationData formation = wave.Formations[Random.Range(0, wave.Formations.Length)];
        if (formation == null || formation.Slots == null || formation.Slots.Length == 0) return;

        float mirror = (wave.MirrorRandomly && Random.value < 0.5f) ? -1f : 1f;

        float minX = float.MaxValue;
        float maxX = float.MinValue;
        foreach (FormationSlot slot in formation.Slots)
        {
            float x = slot.X * mirror;
            minX = Mathf.Min(minX, x);
            maxX = Mathf.Max(maxX, x);
        }

        float limit = _spawner.MaxPositionX;
        float centerMin = -limit - minX;
        float centerMax = limit - maxX;
        float centerX = centerMin <= centerMax ? Random.Range(centerMin, centerMax) : 0f;

        foreach (FormationSlot slot in formation.Slots)
        {
            Enemy enemy = _spawner.SpawnAt(wave.Kind, slot.Color, _stage.HitMode, wave.SpeedMultiplier,
                centerX + slot.X * mirror, slot.Y, wave.PrefabOverride);
            SetInner(enemy, wave);
        }
    }
}
