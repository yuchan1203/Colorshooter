using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

// 스테이지 난이도 어림(GameDesign 5.4.1). 적마다 가중치(일반 슬라임 한 마리 = 1)를 매기고, 기준 플레이어가 1초에 가중치 1만큼 처치한다고 보고
// 적이 보이는 시각(StageSheetCheck의 어림과 같은 계산)에 맞춰 일감이 쌓이는 모양을 본다. 가중치 표는 Docs/Data/Stages/난이도.tsv.
// 절대 점수가 아니라 같은 막 안에서 지나치게 한가하거나 바쁜 스테이지를 찾는 보고다. 반영을 막지 않는다.
public static class StageDifficulty
{
    public const string SheetName = "난이도";

    // 어림 모델(GameDesign 5.4.1). 가중치는 표 파일에서, 아래 보정과 창 길이는 코드에서 정한다.
    // 기존 콤보 어림(StageSheetCheck)에서 조준 0.3초 + 맞히는 횟수 × 0.15초가 든다. 가중치 1(원색 한 마리)에 약 0.45초이니 1초에 2 안팎이다.
    public const float Capacity = 2f;           // 기준 플레이어가 1초에 처치하는 가중치
    private const float HitStep = 0.3f;          // 맞혀야 하는 횟수가 하나 늘 때마다 늘어나는 비율
    private const float ColorStep = 0.08f;       // 한 웨이브에서 색 종류가 하나 늘 때마다 늘어나는 비율(색을 바꿔 쏴야 한다)
    private const float WindowLength = 10f;
    private const float WindowStep = 0.5f;
    private const int Runs = 100;

    // 표시용 기준(막 안의 가운데 값 대비)
    public const float RelativeLimit = 0.3f;
    public const float GapLimit = 5f;
    public const float SpikeLimit = 1.8f;
    public const float BackloggedLimit = 10f; // 밀린 적이 이만큼 이상이면 눈여겨본다
    public const float WaitLimit = 5f;       // 이만큼 기다린 적은 밀린 것으로 센다(일반 적이 화면을 내려오는 시간의 절반)

    public class Result
    {
        public bool HasBoss;            // 보스 웨이브는 세지 않는다
        public float Total;             // 가중치 합
        public float Length;            // 첫 적이 보인 뒤 마지막 적이 보일 때까지(초)
        public float Average;           // 평균 부담(1 = 기준 플레이어가 쉬지 않고 처치하는 양)
        public float Peak;              // 10초 창 중 가장 바쁜 곳
        public float Trough;            // 10초 창 중 가장 한가한 곳
        public float LongestGap;        // 기준 플레이어가 일이 없어 쉬는 가장 긴 시간(초)
        public float MaxWait;           // 가장 오래 기다린 적의 대기(초)
        public float Backlogged;        // 기다린 시간이 WaitLimit을 넘은 적 수(평균)
        public float ActRelative;       // 같은 막·같은 종류의 가운데 값 대비 평균 부담의 차이(비율)
        public List<string> Notes = new List<string>();
    }

    // 표 파일에서 적 이름 → 가중치. 모든 적(보스 제외)에 값이 있어야 한다.
    public static Dictionary<string, float> ReadWeights(Dictionary<string, List<string[]>> sheets, List<string> errors)
    {
        Dictionary<string, float> weights = new Dictionary<string, float>();
        if (!sheets.TryGetValue(SheetName, out List<string[]> rows) || rows.Count == 0)
        {
            errors.Add($"시트 '{SheetName}'가 없습니다.");
            return weights;
        }

        int nameColumn = Array.IndexOf(rows[0], "적");
        int weightColumn = Array.IndexOf(rows[0], "가중치");
        if (nameColumn < 0 || weightColumn < 0)
        {
            errors.Add($"시트 '{SheetName}'에 '적', '가중치' 열이 있어야 합니다.");
            return weights;
        }

        for (int r = 1; r < rows.Count; r++)
        {
            string[] row = rows[r];
            if (row.All(string.IsNullOrWhiteSpace)) continue;
            string where = $"시트 '{SheetName}' {r + 1}행";
            string name = nameColumn < row.Length ? row[nameColumn].Trim() : string.Empty;
            string text = weightColumn < row.Length ? row[weightColumn].Trim() : string.Empty;
            if (!GameNames.Enemies.ContainsKey(name) || name == StageSheetNames.Boss) { errors.Add($"{where}: 모르는 적 이름입니다({name})."); continue; }
            if (weights.ContainsKey(name)) { errors.Add($"{where}: 적 '{name}'이 두 번 나옵니다."); continue; }
            if (!float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out float value) || value <= 0f)
            {
                errors.Add($"{where}: 가중치가 0보다 큰 숫자여야 합니다({text}).");
                continue;
            }
            weights[name] = value;
        }

        foreach (string name in GameNames.Enemies.Keys)
        {
            if (name != StageSheetNames.Boss && !weights.ContainsKey(name)) errors.Add($"시트 '{SheetName}'에 적 '{name}'의 가중치가 없습니다.");
        }
        return weights;
    }

    public static Dictionary<int, Result> Run(List<StageSheet.Stage> stages, Dictionary<string, float> weights)
    {
        Dictionary<int, Result> results = new Dictionary<int, Result>();
        foreach (StageSheet.Stage stage in stages) results[stage.Number] = Evaluate(stage, weights);
        AddActRelative(stages, results);
        return results;
    }

    private struct Arrival
    {
        public float Visible;
        public float Weight;
    }

    private static Result Evaluate(StageSheet.Stage stage, Dictionary<string, float> weights)
    {
        Result result = new Result { HasBoss = stage.Boss != null };
        List<List<StageSheet.Wave>> groups = StageSheetCheck.Groups(stage);

        double total = 0, length = 0, average = 0, peak = 0, trough = 0, gap = 0, maxWait = 0, backlogged = 0;
        for (int run = 0; run < Runs; run++)
        {
            System.Random rng = new System.Random(stage.Number * 104729 + run);
            List<Arrival> arrivals = Arrivals(groups, weights, rng);
            if (arrivals.Count == 0) continue;
            arrivals.Sort((a, b) => a.Visible.CompareTo(b.Visible));

            float first = arrivals[0].Visible, last = arrivals[arrivals.Count - 1].Visible;
            float sum = arrivals.Sum(a => a.Weight);
            total += sum;
            length += last - first;
            average += sum / Mathf.Max(last - first, WindowLength) / Capacity;

            float windowPeak = 0f, windowTrough = float.MaxValue;
            float lastStart = Mathf.Max(first, last - WindowLength);
            for (float start = first; start <= lastStart + 1e-4f; start += WindowStep)
            {
                float load = 0f;
                foreach (Arrival a in arrivals) if (a.Visible >= start && a.Visible < start + WindowLength) load += a.Weight;
                load /= WindowLength * Capacity;
                windowPeak = Mathf.Max(windowPeak, load);
                windowTrough = Mathf.Min(windowTrough, load);
            }
            peak += windowPeak;
            trough += windowTrough;

            // 보인 순서대로 하나씩 처치하는 한 줄 대기열
            float finish = 0f, longestGap = 0f, longestWait = 0f;
            int missed = 0;
            for (int i = 0; i < arrivals.Count; i++)
            {
                Arrival a = arrivals[i];
                float start = Mathf.Max(finish, a.Visible);
                if (i > 0) longestGap = Mathf.Max(longestGap, a.Visible - finish);
                float wait = start - a.Visible;
                longestWait = Mathf.Max(longestWait, wait);
                finish = start + a.Weight / Capacity;
                if (wait > WaitLimit) missed++;
            }
            gap += longestGap;
            maxWait += longestWait;
            backlogged += missed;
        }

        result.Total = (float)(total / Runs);
        result.Length = (float)(length / Runs);
        result.Average = (float)(average / Runs);
        result.Peak = (float)(peak / Runs);
        result.Trough = (float)(trough / Runs);
        result.LongestGap = (float)(gap / Runs);
        result.MaxWait = (float)(maxWait / Runs);
        result.Backlogged = (float)(backlogged / Runs);
        return result;
    }

    // 스테이지의 모든 적이 화면에 보이는 시각과 가중치(보스 웨이브는 뺀다).
    private static List<Arrival> Arrivals(List<List<StageSheet.Wave>> groups, Dictionary<string, float> weights, System.Random rng)
    {
        List<Arrival> arrivals = new List<Arrival>();
        float t0 = 0f;
        foreach (List<StageSheet.Wave> group in groups)
        {
            float groupEnd = t0;
            foreach (StageSheet.Wave wave in group)
            {
                groupEnd = Mathf.Max(groupEnd, t0 + wave.Count * wave.Interval + wave.Delay);
                if (StageSheetCheck.IsBoss(wave)) continue;

                float speed = StageSheetCheck.SpeedOf(wave.Enemy) * wave.Speed;
                float diversity = 1f + ColorStep * (WaveColors(wave).Distinct().Count() - 1);
                float baseWeight = weights[wave.Enemy];
                int inner = StageSheetCheck.InnerBits(wave);
                for (int i = 0; i < wave.Count; i++)
                {
                    float t = t0 + i * wave.Interval;
                    if (wave.Formations.Count > 0)
                    {
                        StageSheet.Formation f = wave.Formations[rng.Next(wave.Formations.Count)];
                        foreach (FormationSlot slot in f.Slots)
                        {
                            arrivals.Add(Make(t, slot.Y, speed, baseWeight, slot.Color.BitCount() + inner, diversity));
                        }
                    }
                    else
                    {
                        ColorType color = wave.Colors[rng.Next(wave.Colors.Count)];
                        arrivals.Add(Make(t, 0f, speed, baseWeight, color.BitCount() + inner, diversity));
                    }
                }
            }
            t0 = groupEnd;
        }
        return arrivals;
    }

    private static Arrival Make(float spawnTime, float slotY, float speed, float baseWeight, int hits, float diversity)
    {
        return new Arrival
        {
            Visible = spawnTime + Mathf.Max(0f, StageSheetCheck.SpawnY + slotY - PlayfieldCamera.FieldTop) / speed,
            Weight = Weight(baseWeight, hits, diversity)
        };
    }

    // 가중치 = 종류 값 × (1 + 0.3 × (맞혀야 하는 횟수 − 1)) × 색 다양성 보정(GameDesign 5.4.1)
    public static float Weight(float baseWeight, int hits, float diversity) => baseWeight * (1f + HitStep * Mathf.Max(0, hits - 1)) * diversity;

    private static IEnumerable<ColorType> WaveColors(StageSheet.Wave wave) =>
        wave.Colors.Concat(wave.Formations.SelectMany(f => f.Slots.Select(s => s.Color)));

    // 같은 막·같은 종류(보스 스테이지 제외)의 가운데 평균 부담과 견줘 눈여겨볼 곳을 적는다.
    private static void AddActRelative(List<StageSheet.Stage> stages, Dictionary<int, Result> results)
    {
        // 새 기믹 스테이지는 일부러 가볍게 소개하므로 같은 막의 같은 종류끼리 견준다.
        foreach (IGrouping<(int act, StageKind kind), StageSheet.Stage> peers in stages.GroupBy(s => ((s.Number - 1) / CampaignProgress.StagesPerAct, s.Kind)))
        {
            List<float> averages = peers.Where(s => !results[s.Number].HasBoss).Select(s => results[s.Number].Average).OrderBy(v => v).ToList();
            float median = averages.Count == 0 ? 0f : averages.Count % 2 == 1 ? averages[averages.Count / 2] : (averages[averages.Count / 2 - 1] + averages[averages.Count / 2]) / 2f;

            foreach (StageSheet.Stage stage in peers)
            {
                Result r = results[stage.Number];
                if (r.HasBoss) { r.Notes.Add("보스 제외"); continue; }
                r.ActRelative = median > 0f ? r.Average / median - 1f : 0f;
                if (r.ActRelative > RelativeLimit) r.Notes.Add("바쁨");
                if (r.ActRelative < -RelativeLimit) r.Notes.Add("한가함");
                if (r.LongestGap > GapLimit) r.Notes.Add("긴 공백");
                if (r.Average > 0f && r.Peak / r.Average > SpikeLimit) r.Notes.Add("몰림");
                if (r.Backlogged >= BackloggedLimit) r.Notes.Add("밀림");
            }
        }
    }
}
