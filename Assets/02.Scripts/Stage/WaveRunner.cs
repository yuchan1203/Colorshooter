using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

// 스테이지의 웨이브를 순서대로 스폰하고, 모두 스폰한 뒤 적이 전멸할 때까지 기다린다.
// 간격은 스테이지 시간(StageClock)으로 기다려 진행 속도 보정을 따른다.
// 마지막 스폰 뒤에는 간격·대기를 기다리지 않아 마지막 적이 사라지는 순간 클리어된다(GameDesign 5.1).
public sealed class WaveRunner
{
    private readonly StageConfig _stage;
    private readonly EnemySpawner _spawner;
    private readonly ItemDropper _itemDropper;
    private readonly Action<string> _showHint;

    public WaveRunner(StageConfig stage, EnemySpawner spawner, ItemDropper itemDropper, Action<string> showHint)
    {
        _stage = stage;
        _spawner = spawner;
        _itemDropper = itemDropper;
        _showHint = showHint;
    }

    public IEnumerator Run()
    {
        for (int w = 0; w < _stage.Waves.Length; w++)
        {
            WaveData wave = _stage.Waves[w];
            bool lastWave = w == _stage.Waves.Length - 1;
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
                    _spawner.Spawn(wave.Kind, color, _stage.HitMode, wave.SpeedMultiplier, wave.PrefabOverride);
                }
                if (lastWave && i == wave.Count - 1) break;
                yield return StageClock.Wait(wave.Interval);
            }

            if (!lastWave) yield return StageClock.Wait(wave.DelayAfter);
        }

        yield return new WaitUntil(() => !Enemy.AnyInPlay());
    }

    private void SpawnSupplyItems(WaveData wave)
    {
        if (_itemDropper == null || wave.SupplyItems == null) return;

        float limit = _spawner.MaxPositionX;
        float y = _spawner.transform.position.y;
        foreach (ItemType type in wave.SupplyItems)
        {
            _itemDropper.Spawn(type, new Vector2(Random.Range(-limit, limit), y));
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
            _spawner.SpawnAt(wave.Kind, slot.Color, _stage.HitMode, wave.SpeedMultiplier,
                centerX + slot.X * mirror, slot.Y, wave.PrefabOverride);
        }
    }
}
