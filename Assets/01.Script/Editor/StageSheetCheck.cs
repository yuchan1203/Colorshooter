using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// 스테이지 구성 규칙(GameDesign 5.4 규칙 1~8)을 검사하고, 최대 콤보를 어림한다.
// 1·5·6·7을 어기면 오류(반영하지 않음), 2~4는 경고다.
public static class StageSheetCheck
{
    // 콤보 어림(GameDesign 5.4): 적이 보이면 0.3초 뒤부터 쏠 수 있고, 처치 하나에 조준 0.3초 + 맞히는 횟수 × 0.15초가 들며,
    // 보인 순서대로 하나씩 잡는다고 본다. 편대·색 고르기가 무작위라 여러 번 돌려 하위 10%(나쁜 경우)와 가운데(보통)를 쓴다.
    private const float ReactTime = 0.3f;
    private const float AimTime = 0.3f;
    private const float HitTime = 0.15f;
    private const float ComboWindow = 2f;
    private const float MaxInterval = 1.8f;
    private const float SpawnY = 6f;          // GameScene 스포너 높이
    private const int Runs = 300;
    private const int MinEnemies = 10;
    private const int ComboMargin = 2;

    public class Estimate
    {
        public int MinEnemies;
        public int MaxEnemies;
        public float Length;
        public int Worst;
        public int Typical;
        public List<int> GroupWorst = new List<int>();
        public List<string> Warnings = new List<string>();
        public List<string> Errors = new List<string>();
    }

    private struct Target
    {
        public float Visible;
        public int Hits;
        public int Kills;       // 쌍둥이 같은 색 쌍은 한 번에 둘
        public int Group;
        public int SplitBits;   // 분열형: 처치되면 이만큼 조각이 나온다
    }

    private static Dictionary<string, float> _speeds;

    public static Dictionary<int, Estimate> Run(List<StageSheet.Stage> stages, List<string> errors, List<string> warnings)
    {
        // 적 프리팹 속도를 고쳤을 수 있으므로 검사할 때마다 다시 읽는다.
        _speeds = null;
        Dictionary<int, Estimate> result = new Dictionary<int, Estimate>();
        HashSet<string> introduced = new HashSet<string>();
        foreach (StageSheet.Stage stage in stages)
        {
            foreach (string element in stage.Intro) introduced.Add(element);

            Estimate estimate = EstimateStage(stage);
            CheckKind(stage, estimate);
            CheckIntroOrder(stage, introduced, estimate);
            CheckTwins(stage, estimate);
            CheckIntervals(stage, estimate);
            CheckOpposites(stage, estimate);
            if (estimate.MinEnemies < MinEnemies) estimate.Errors.Add($"처치할 적이 {estimate.MinEnemies}마리입니다(규칙 1: {MinEnemies}마리 이상).");
            CheckCombo(stage, estimate);

            foreach (string e in estimate.Errors) errors.Add($"스테이지 {stage.Number}: {e}");
            foreach (string w in estimate.Warnings) warnings.Add($"스테이지 {stage.Number}: {w}");
            result[stage.Number] = estimate;
        }
        return result;
    }

    // 규칙 7: 보스는 5의 배수 번호에만, 새 기믹은 소개 요소 1~2개, 일반·보스는 0개.
    private static void CheckKind(StageSheet.Stage stage, Estimate estimate)
    {
        if (stage.KindMissing)
        {
            estimate.Errors.Add("종류가 비었습니다(규칙 7).");
            return;
        }

        bool bossNumber = CampaignProgress.IsBossNumber(stage.Number);
        bool bossWave = stage.Waves.Any(w => StageSheetNames.Enemies.TryGetValue(w.Enemy, out var e) && e.Kind == EnemyKind.Boss);
        if (bossNumber != (stage.Kind == StageKind.Boss)) estimate.Errors.Add("보스 스테이지는 5의 배수 번호에만, 5의 배수 번호는 보스 스테이지로 둡니다(규칙 7).");
        if (stage.Kind == StageKind.Boss && (!bossWave || stage.Boss == null)) estimate.Errors.Add("보스 스테이지에는 보스 웨이브와 '보스' 칸이 있어야 합니다.");
        // 끝자리 5는 중간 보스, 0은 막 보스 종류여야 한다. 25스테이지 시트를 막 단위로 다시 쓰는 동안(7단계)은 경고로 두고, 끝나면 오류로 올린다.
        if (stage.Kind == StageKind.Boss && stage.Boss != null && stage.Boss.Type.IsMiddle() != CampaignProgress.IsMidBossNumber(stage.Number))
        {
            estimate.Warnings.Add($"{(CampaignProgress.IsMidBossNumber(stage.Number) ? "중간 보스(5·15·25·35·45번)" : "막 보스(10·20·30·40·50번)")} 번호에 {(stage.Boss.Type.IsMiddle() ? "중간" : "막")} 보스 '{stage.Boss.Name}'를 둡니다(규칙 7).");
        }
        if (stage.Kind != StageKind.Boss && (bossWave || stage.Boss != null)) estimate.Errors.Add("보스 스테이지가 아닌데 보스가 있습니다(규칙 7).");

        int intro = stage.Intro.Count;
        if (stage.Kind == StageKind.NewGimmick && (intro < 1 || intro > 2)) estimate.Errors.Add($"새 기믹 스테이지의 소개 요소는 1~2개입니다({intro}개, 규칙 7).");
        if (stage.Kind != StageKind.NewGimmick && intro > 0) estimate.Errors.Add($"{StageSheetNames.KindName(stage.Kind)} 스테이지는 소개 요소를 두지 않습니다(규칙 7).");
    }

    // 규칙 6: 적·색·모드·아이템·레이저·보스의 탄과 졸개는 소개한 스테이지부터 쓴다.
    private static void CheckIntroOrder(StageSheet.Stage stage, HashSet<string> introduced, Estimate estimate)
    {
        HashSet<string> missing = new HashSet<string>();
        void Need(string element, string what)
        {
            if (!introduced.Contains(element)) missing.Add($"{what}(소개 요소 '{element}')");
        }

        if (stage.Mode == HitMode.Toggle) Need(StageSheetNames.Toggle, "토글 모드");
        foreach (StageSheet.Wave wave in stage.Waves)
        {
            if (StageSheetNames.EnemyElement.TryGetValue(wave.Enemy, out string element)) Need(element, wave.Enemy);
            foreach (ColorType color in WaveColors(wave)) NeedColor(color, Need);
            foreach (ItemType item in wave.Supply) NeedItem(item, Need);
        }
        foreach (ItemType item in stage.Pool) NeedItem(item, Need);
        if (stage.Lasers.Count > 0) Need(StageSheetNames.Laser, "레이저");
        if (stage.Boss != null)
        {
            if (stage.Boss.FireInterval > 0f) Need(StageSheetNames.Shooter, "보스의 탄");
            foreach (string minion in stage.Boss.Minions)
            {
                if (StageSheetNames.EnemyElement.TryGetValue(minion, out string element)) Need(element, $"졸개 {minion}");
            }
            if (stage.Boss.SummonInterval > 0f) Need(StageSheetNames.Secondary, "졸개의 2차색");
            // 흰 껍질은 원색 세 발로 깨므로 2차색 껍질과 함께 2차색을 배운 뒤에 쓴다(갑옷을 기다리지 않는다).
            if (stage.Boss.ShellColors.Any(c => c != ColorType.White)) Need(StageSheetNames.Secondary, "보스의 2차색 껍질");
        }
        foreach (string m in missing) estimate.Errors.Add($"{m}를 소개 전에 씁니다(규칙 6).");
    }

    private static void NeedColor(ColorType color, Action<string, string> need)
    {
        int bits = color.BitCount();
        if (bits == 2) need(StageSheetNames.Secondary, StageSheetNames.ColorName(color));
        if (bits == 3) need("갑옷", "흰색");
    }

    private static void NeedItem(ItemType item, Action<string, string> need)
    {
        if (StageSheetNames.ItemElement.TryGetValue(item, out string element)) need(element, StageSheetNames.ItemName(item));
        else need("(없음)", item.ToString());
    }

    // 양파는 속 색도 맞혀야 한다(가장 많은 쪽으로 어림한다). 애벌레는 뒤 마디를 모두 맞힌다.
    private static int InnerBits(StageSheet.Wave wave)
    {
        if (wave.Inner.Count == 0) return 0;
        return IsCaterpillar(wave) ? wave.Inner.Sum(c => c.BitCount()) : wave.Inner.Max(c => c.BitCount());
    }

    private static bool IsCaterpillar(StageSheet.Wave wave) => wave.Enemy == "애벌레";

    // 애벌레는 마디마다 한 마리로 센다(규칙 1).
    private static int Segments(StageSheet.Wave wave) => IsCaterpillar(wave) ? 1 + wave.Inner.Count : 1;

    private static IEnumerable<ColorType> WaveColors(StageSheet.Wave wave)
    {
        if (wave.Enemy == StageSheetNames.Boss) return Enumerable.Empty<ColorType>();
        return wave.Colors.Concat(wave.Formations.SelectMany(f => f.Slots.Select(s => s.Color))).Concat(wave.Inner);
    }

    // 규칙 5: 쌍둥이는 2칸 편대로, 같은 색이거나 한쪽 색이 다른 쪽에 들어 있는 쌍만.
    private static void CheckTwins(StageSheet.Stage stage, Estimate estimate)
    {
        foreach (StageSheet.Wave wave in stage.Waves.Where(w => w.Enemy == "쌍둥이"))
        {
            if (wave.Formations.Count == 0) estimate.Errors.Add($"웨이브 {wave.Order}: 쌍둥이는 2칸 편대로만 스폰합니다.");
            foreach (StageSheet.Formation f in wave.Formations)
            {
                if (f.Slots.Count != 2)
                {
                    estimate.Errors.Add($"웨이브 {wave.Order}: 쌍둥이 편대 '{f.Name}'는 2칸이어야 합니다.");
                    continue;
                }
                ColorType a = f.Slots[0].Color, b = f.Slots[1].Color;
                if ((a & b) != a && (a & b) != b) estimate.Errors.Add($"웨이브 {wave.Order}: 쌍둥이 편대 '{f.Name}'({StageSheetNames.ColorName(a)}+{StageSheetNames.ColorName(b)})는 페널티 없이 잡을 수 없습니다(규칙 5).");
            }
        }
    }

    // 규칙 2·3: 웨이브 안 간격 1.8초 이하. 느린 적은 같은 때 일반 적 흐름이 함께 나오면 된다.
    private static void CheckIntervals(StageSheet.Stage stage, Estimate estimate)
    {
        List<List<StageSheet.Wave>> groups = Groups(stage);
        foreach (List<StageSheet.Wave> group in groups)
        {
            bool flow = group.Any(w => !IsSlow(w) && FlowOk(w, stage.ComboGoal));
            foreach (StageSheet.Wave wave in group)
            {
                if (IsBoss(wave) || FlowOk(wave, stage.ComboGoal)) continue;
                if (IsSlow(wave) && flow) continue;
                estimate.Warnings.Add($"웨이브 {wave.Order}({wave.Enemy}): 간격 {wave.Interval}초가 {MaxInterval}초보다 깁니다" +
                                      (IsSlow(wave) ? ". 느린 적이면 같은 때 일반 적 흐름을 함께 내보냅니다(동시 시작, 규칙 3)." : "(규칙 2)."));
            }
        }
    }

    private static bool FlowOk(StageSheet.Wave wave, int comboGoal)
    {
        if (wave.Count <= 1 || wave.Interval <= MaxInterval + 1e-4f) return true;
        return wave.Formations.Count > 0 && wave.Formations.Min(f => f.Slots.Count) >= comboGoal;
    }

    // 느린 적(규칙 3): 엘리트 전부와 따로 표시한 종류(돌진 등)
    private static bool IsSlow(StageSheet.Wave wave) =>
        StageSheetNames.Enemies.TryGetValue(wave.Enemy, out var e) && (e.Slow || e.Kind.Grade() == EnemyGrade.Elite);

    private static bool IsBoss(StageSheet.Wave wave) => StageSheetNames.Enemies.TryGetValue(wave.Enemy, out var e) && e.Kind == EnemyKind.Boss;

    // 규칙 4: 콤보 목표 ≤ 어림 최대 콤보(나쁜 경우) − 2, 이를 채우는 웨이브 묶음이 2개 이상.
    // 규칙 8: 힐러와 물들이기는 같은 웨이브 묶음(동시 시작)에 내지 않는다.
    private static void CheckOpposites(StageSheet.Stage stage, Estimate estimate)
    {
        foreach (List<StageSheet.Wave> group in Groups(stage))
        {
            StageSheet.Wave medic = group.FirstOrDefault(w => w.Enemy == "힐러");
            StageSheet.Wave dye = group.FirstOrDefault(w => w.Enemy == "물들이기");
            if (medic != null && dye != null)
                estimate.Warnings.Add($"웨이브 {medic.Order}·{dye.Order}: 힐러와 물들이기를 같은 때 냅니다(규칙 8).");
        }
    }

    private static void CheckCombo(StageSheet.Stage stage, Estimate estimate)
    {
        if (stage.ComboGoal > estimate.Worst - ComboMargin)
        {
            estimate.Warnings.Add($"콤보 목표 {stage.ComboGoal}이 어림 최대 콤보(나쁜 경우 {estimate.Worst})에 비해 여유가 {ComboMargin} 미만입니다(규칙 4).");
        }
        int good = estimate.GroupWorst.Count(c => c - ComboMargin >= stage.ComboGoal);
        if (good < 2) estimate.Warnings.Add($"콤보 목표 {stage.ComboGoal}을 여유 있게 채울 수 있는 웨이브가 {good}개입니다(규칙 4: 2개 이상).");
    }

    public static List<List<StageSheet.Wave>> Groups(StageSheet.Stage stage)
    {
        List<List<StageSheet.Wave>> groups = new List<List<StageSheet.Wave>>();
        foreach (StageSheet.Wave wave in stage.Waves)
        {
            if (!wave.Together || groups.Count == 0) groups.Add(new List<StageSheet.Wave>());
            groups[groups.Count - 1].Add(wave);
        }
        return groups;
    }

    private static float SpeedOf(string enemyName)
    {
        if (_speeds == null)
        {
            _speeds = new Dictionary<string, float>();
            foreach (var pair in StageSheetNames.Enemies)
            {
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StageSheetImporter.PrefabPath(pair.Value.Prefab));
                Enemy enemy = prefab != null ? prefab.GetComponent<Enemy>() : null;
                float speed = 1f;
                if (enemy != null)
                {
                    SerializedObject so = new SerializedObject(enemy);
                    SerializedProperty enter = so.FindProperty("_enterSpeed");
                    SerializedProperty move = so.FindProperty("_moveSpeed");
                    speed = enter != null ? enter.floatValue : move != null ? move.floatValue : 1f;
                }
                _speeds[pair.Key] = Mathf.Max(0.1f, speed);
            }
        }
        return _speeds.TryGetValue(enemyName, out float s) ? s : 1f;
    }

    private static Estimate EstimateStage(StageSheet.Stage stage)
    {
        Estimate estimate = new Estimate();
        List<List<StageSheet.Wave>> groups = Groups(stage);
        List<int> worst = new List<int>();
        List<List<int>> groupCombos = groups.Select(_ => new List<int>()).ToList();
        int minEnemies = int.MaxValue, maxEnemies = 0;
        float length = 0f;

        for (int run = 0; run < Runs; run++)
        {
            System.Random rng = new System.Random(stage.Number * 7919 + run);
            List<Target> targets = new List<Target>();
            int enemies = 0;
            float t0 = 0f, lastSpawn = 0f;
            for (int g = 0; g < groups.Count; g++)
            {
                float groupEnd = t0;
                foreach (StageSheet.Wave wave in groups[g])
                {
                    float speed = SpeedOf(wave.Enemy) * wave.Speed;
                    bool boss = IsBoss(wave);
                    bool twin = wave.Enemy == "쌍둥이";
                    bool split = wave.Enemy == "분열";
                    for (int i = 0; i < wave.Count; i++)
                    {
                        float t = t0 + i * wave.Interval;
                        lastSpawn = Mathf.Max(lastSpawn, t);
                        if (boss)
                        {
                            enemies++;
                            continue;
                        }
                        if (wave.Formations.Count > 0)
                        {
                            StageSheet.Formation f = wave.Formations[rng.Next(wave.Formations.Count)];
                            enemies += f.Slots.Count;
                            if (twin && f.Slots.Count == 2)
                            {
                                float y = Mathf.Max(f.Slots[0].Y, f.Slots[1].Y);
                                int hits = Mathf.Max(f.Slots[0].Color.BitCount(), f.Slots[1].Color.BitCount());
                                targets.Add(new Target { Visible = t + Mathf.Max(0f, SpawnY + y - PlayfieldCamera.FieldTop) / speed, Hits = hits, Kills = 2, Group = g });
                                continue;
                            }
                            foreach (FormationSlot slot in f.Slots)
                            {
                                targets.Add(new Target
                                {
                                    Visible = t + Mathf.Max(0f, SpawnY + slot.Y - PlayfieldCamera.FieldTop) / speed,
                                    Hits = slot.Color.BitCount() + InnerBits(wave), Kills = 1, Group = g,
                                    SplitBits = split ? slot.Color.BitCount() : 0
                                });
                            }
                        }
                        else
                        {
                            ColorType color = wave.Colors[rng.Next(wave.Colors.Count)];
                            enemies += Segments(wave);
                            targets.Add(new Target
                            {
                                Visible = t + Mathf.Max(0f, SpawnY - PlayfieldCamera.FieldTop) / speed,
                                Hits = color.BitCount() + InnerBits(wave), Kills = Segments(wave), Group = g,
                                SplitBits = split ? color.BitCount() : 0
                            });
                        }
                    }
                    groupEnd = Mathf.Max(groupEnd, t0 + wave.Count * wave.Interval + wave.Delay);
                }
                t0 = groupEnd;
            }

            minEnemies = Mathf.Min(minEnemies, enemies);
            maxEnemies = Mathf.Max(maxEnemies, enemies);
            length += lastSpawn / Runs;

            // 보인 순서대로 하나씩 처치한다. 분열 조각은 처치한 자리에서 바로 보인다.
            List<(float time, int group, int kills)> kills = new List<(float, int, int)>();
            float now = 0f;
            while (targets.Count > 0)
            {
                int next = 0;
                for (int i = 1; i < targets.Count; i++) if (targets[i].Visible < targets[next].Visible) next = i;
                Target target = targets[next];
                targets.RemoveAt(next);
                now = Mathf.Max(now, target.Visible + ReactTime) + AimTime + target.Hits * HitTime;
                kills.Add((now, target.Group, target.Kills));
                if (target.SplitBits >= 2)
                {
                    for (int k = 0; k < target.SplitBits; k++) targets.Add(new Target { Visible = now - ReactTime, Hits = 1, Kills = 1, Group = target.Group });
                }
            }

            worst.Add(MaxCombo(kills.Select(k => (k.time, k.kills))));
            for (int g = 0; g < groups.Count; g++)
            {
                groupCombos[g].Add(MaxCombo(kills.Where(k => k.group == g).Select(k => (k.time, k.kills))));
            }
        }

        estimate.MinEnemies = minEnemies == int.MaxValue ? 0 : minEnemies;
        estimate.MaxEnemies = maxEnemies;
        estimate.Length = length;
        estimate.Worst = Percentile(worst, 0.1f);
        estimate.Typical = Percentile(worst, 0.5f);
        estimate.GroupWorst = groupCombos.Select(c => Percentile(c, 0.1f)).ToList();
        return estimate;
    }

    private static int MaxCombo(IEnumerable<(float time, int kills)> kills)
    {
        int best = 0, run = 0;
        float last = float.NegativeInfinity;
        foreach (var k in kills.OrderBy(k => k.time))
        {
            run = k.time - last <= ComboWindow ? run + k.kills : k.kills;
            last = k.time;
            best = Mathf.Max(best, run);
        }
        return best;
    }

    private static int Percentile(List<int> values, float p)
    {
        if (values.Count == 0) return 0;
        List<int> sorted = values.OrderBy(v => v).ToList();
        return sorted[Mathf.Clamp(Mathf.FloorToInt(p * (sorted.Count - 1)), 0, sorted.Count - 1)];
    }
}
