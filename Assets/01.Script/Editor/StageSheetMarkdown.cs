using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

// Docs/Stages.md: 스테이지 구성과 검증 결과를 표로, 표 파일에 쓸 수 있는 이름을 목록으로 남겨 조회한다. 직접 고치지 않는다.
public static class StageSheetMarkdown
{
    public static string Build(List<StageSheet.Stage> stages, Dictionary<int, StageSheetCheck.Estimate> estimates, Dictionary<int, StageDifficulty.Result> difficulty = null)
    {
        StringBuilder sb = new StringBuilder();
        sb.AppendLine("# 스테이지 목록");
        sb.AppendLine();
        sb.AppendLine($"> `{StageSheetImporter.SourcePath}`에서 `StageSheetImporter`가 자동으로 만든 파일이다. 직접 고치지 않는다. 규칙과 어림 방법은 GameDesign 5.4.");
        sb.AppendLine("> 적 수는 분열 조각과 보스 졸개를 뺀 수(편대를 무작위로 고르므로 범위), 길이는 마지막 스폰까지의 스테이지 시간(어림), 콤보는 어림 최대 콤보(나쁜 경우 / 보통)다.");
        if (stages.Count < CampaignProgress.TotalStages)
        {
            sb.AppendLine($"> 스테이지 {stages.Count + 1}~{CampaignProgress.TotalStages}번은 준비 중이다(막 단위로 채운다, GameDesign 5.4).");
        }
        sb.AppendLine();
        sb.AppendLine("| # | 이름 | 종류 | 모드 | 소개 요소 | 적 수 | 길이 | 콤보 목표 | 어림 콤보 | 여유 |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|");
        foreach (StageSheet.Stage s in stages)
        {
            estimates.TryGetValue(s.Number, out StageSheetCheck.Estimate e);
            string intro = s.Kind == StageKind.Boss && s.Boss != null ? s.Boss.Name : string.Join(", ", s.Intro);
            sb.AppendLine($"| {s.Number} | {s.Name} | {StageSheetNames.KindName(s.Kind)} | {Mode(s)} | {intro} | {Enemies(e)} | {Seconds(e?.Length ?? 0f)} | {s.ComboGoal} | " +
                          $"{(e != null ? $"{e.Worst} / {e.Typical}" : "-")} | {(e != null ? (e.Worst - s.ComboGoal).ToString(CultureInfo.InvariantCulture) : "-")} |");
        }

        if (difficulty != null) AppendDifficulty(sb, stages, difficulty);

        foreach (StageSheet.Stage s in stages)
        {
            estimates.TryGetValue(s.Number, out StageSheetCheck.Estimate e);
            sb.AppendLine();
            sb.AppendLine($"## {s.Number}. {s.Name}");
            sb.AppendLine();
            List<string> facts = new List<string> { $"{StageSheetNames.KindName(s.Kind)} 스테이지", $"{Mode(s)} 모드", $"콤보 목표 {s.ComboGoal}" };
            if (s.Intro.Count > 0) facts.Add("소개: " + string.Join(", ", s.Intro));
            if (s.Pool.Count > 0) facts.Add($"드롭 목록 ({Pool(s.Pool)})");
            if (s.Lasers.Count > 0) facts.Add($"레이저 {s.Lasers.Count}줄");
            sb.AppendLine("- " + string.Join(" · ", facts));
            if (s.Boss != null)
            {
                StageSheet.Boss b = s.Boss;
                sb.AppendLine($"- 보스 '{b.Name}'({b.TypeName}): 껍질 {b.Shells}겹({string.Join(" → ", b.ShellColors.Select(StageSheetNames.ColorName))}), 색 재생 {(b.Regen ? "있음" : "없음")}, 탄 {(b.FireInterval > 0f ? $"{b.ShotName} {b.FireInterval:0.##}초마다" : "없음")}, " +
                              $"졸개 {(b.SummonInterval > 0f ? $"{b.SummonInterval:0.##}초마다 2마리(최대 {b.MaxMinions}, {(b.Minions.Count > 0 ? string.Join("·", b.Minions) : "일반")})" : "없음")}, 크기 ×{b.Scale:0.##}");
            }
            if (e != null)
            {
                sb.AppendLine($"- 적 {Enemies(e)}마리, 길이 약 {Seconds(e.Length)}, 어림 최대 콤보 {e.Worst} / {e.Typical} (여유 {e.Worst - s.ComboGoal})");
                foreach (string w in e.Warnings) sb.AppendLine($"- ⚠ {w}");
            }
            sb.AppendLine();
            sb.AppendLine("| 순서 | 적 | 색 / 편대 | 수 | 간격 | 속도 | 뒤 대기 | 보급 | 동시 | 묶음 콤보 | 안내 |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
            List<List<StageSheet.Wave>> groups = StageSheetCheck.Groups(s);
            for (int g = 0; g < groups.Count; g++)
            {
                foreach (StageSheet.Wave w in groups[g])
                {
                    string what = w.Formations.Count > 0
                        ? string.Join(", ", w.Formations.Select(f => $"{f.Name}({string.Join("", f.Slots.Select(x => StageSheetNames.ColorName(x.Color).Substring(0, 1)))})"))
                        : string.Join(", ", w.Colors.Select(StageSheetNames.ColorName));
                    if (w.Inner.Count > 0) what += $" (속 {string.Join(", ", w.Inner.Select(StageSheetNames.ColorName))})";
                    string combo = e != null && g < e.GroupWorst.Count && w == groups[g][0] ? e.GroupWorst[g].ToString(CultureInfo.InvariantCulture) : "";
                    string hint = (w.Hint ?? string.Empty).Replace("\r", "").Replace("\n", " / ").Replace("|", "\\|");
                    sb.AppendLine($"| {w.Order} | {w.Enemy} | {what} | {w.Count} | {N(w.Interval)} | {N(w.Speed)} | {N(w.Delay)} | {string.Join(", ", w.Supply.Select(StageSheetNames.ItemName))} | {(w.Together ? "O" : "")} | {combo} | {hint} |");
                }
            }
        }
        AppendNames(sb);
        return sb.ToString();
    }

    // 난이도 어림(GameDesign 5.4.1). 막 안 가운데 값과 견줘 눈여겨볼 곳을 적는다. 반영을 막지 않는 보고다.
    private static void AppendDifficulty(StringBuilder sb, List<StageSheet.Stage> stages, Dictionary<int, StageDifficulty.Result> difficulty)
    {
        sb.AppendLine();
        sb.AppendLine("## 난이도 어림(초안)");
        sb.AppendLine();
        sb.AppendLine($"> 적마다 가중치(`{StageSheetImporter.SourcePath}/{StageDifficulty.SheetName}.tsv`, 일반 슬라임 = 1)를 매기고, 기준 플레이어가 1초에 {StageDifficulty.Capacity:0.#}만큼 처치한다고 보고 일감이 쌓이는 모양을 본 값이다(GameDesign 5.4.1). 정확한 점수가 아니라 막 안에서 튀는 스테이지를 찾는 용도이고, 보스·레이저·토글 모드는 반영하지 않는다.");
        sb.AppendLine($"> 총량은 가중치 합, 평균·최대·최소는 10초 구간에 나오는 일감의 초당 양(1 = 기준 플레이어가 쉬지 않고 처치하는 양)이다. 최장 공백은 기준 플레이어가 쉬는 가장 긴 시간, 최대 대기는 가장 오래 기다린 적의 대기(초), 밀림은 {StageDifficulty.WaitLimit:0}초 넘게 기다린 적 수다. 막 대비는 같은 막·같은 종류(보스 스테이지 제외) 평균의 가운데 값과의 차이다. 새 기믹은 일부러 가볍게 소개하므로 새 기믹끼리, 일반끼리 견준다.");
        sb.AppendLine($"> 눈여겨볼 곳: 막 대비 ±{StageDifficulty.RelativeLimit:P0} 넘으면 바쁨·한가함, 공백 {StageDifficulty.GapLimit:0}초 초과 긴 공백, 최대/평균 {StageDifficulty.SpikeLimit:0.#}배 초과 몰림, 밀린 적 {StageDifficulty.BackloggedLimit:0}마리 이상이면 밀림.");
        sb.AppendLine();
        sb.AppendLine("| # | 이름 | 총량 | 평균 | 최대 | 최소 | 최장 공백 | 최대 대기 | 밀림 | 막 대비 | 눈여겨볼 곳 |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|");
        foreach (StageSheet.Stage s in stages)
        {
            if (!difficulty.TryGetValue(s.Number, out StageDifficulty.Result d)) continue;
            string relative = d.HasBoss ? "-" : $"{d.ActRelative:+0%;-0%;0%}";
            sb.AppendLine($"| {s.Number} | {s.Name} | {d.Total:0.#} | {d.Average:0.00} | {d.Peak:0.00} | {d.Trough:0.00} | {d.LongestGap:0.#}초 | {d.MaxWait:0.#}초 | {d.Backlogged:0.#} | {relative} | {string.Join(", ", d.Notes)} |");
        }
    }

    // 표 파일에 쓸 수 있는 이름. 이름의 원본은 코드(GameNames, StageSheetNames)이고 작성 요령은 Docs/Data/README.md에 있다.
    private static void AppendNames(StringBuilder sb)
    {
        sb.AppendLine();
        sb.AppendLine("## 쓸 수 있는 이름");
        sb.AppendLine();
        sb.AppendLine("> 표 파일(`Docs/Data/Stages/`)에 쓰는 이름이다. 모르는 이름은 반영할 때 오류로 알린다. 작성 요령은 [Docs/Data/README.md](Data/README.md).");
        sb.AppendLine();
        sb.AppendLine("| 칸 | 이름 |");
        sb.AppendLine("|---|---|");
        sb.AppendLine($"| 적(웨이브 `적`, 보스 `졸개 종류`) | {string.Join(", ", GameNames.Enemies.Keys)} |");
        sb.AppendLine($"| 색 | {string.Join(", ", GameNames.Colors.Keys)} |");
        sb.AppendLine($"| 스테이지 `종류` | {string.Join(", ", StageSheetNames.Kinds.Keys)} |");
        sb.AppendLine($"| 스테이지 `모드` | {string.Join(", ", StageSheetNames.Modes.Keys)} |");
        sb.AppendLine($"| 아이템(`드롭 목록`, `보급`) | {string.Join(", ", GameNames.Items.Keys)} |");
        sb.AppendLine($"| `소개 요소` | {string.Join(", ", GameNames.Elements)} |");
        sb.AppendLine($"| 보스 `보스 종류` | {string.Join(", ", GameNames.Bosses.Keys)} |");
        sb.AppendLine($"| 보스 `탄 종류` | {string.Join(", ", StageSheetNames.BossShots.Keys)} |");
    }

    private static string Mode(StageSheet.Stage s) => s.Mode == HitMode.Safe ? "안전" : "토글";

    private static string Enemies(StageSheetCheck.Estimate e)
    {
        if (e == null) return "-";
        return e.MinEnemies == e.MaxEnemies ? e.MinEnemies.ToString(CultureInfo.InvariantCulture) : $"{e.MinEnemies}~{e.MaxEnemies}";
    }

    private static string Seconds(float s) => $"{s:0}초";

    private static string N(float v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    private static string Pool(List<ItemType> pool)
    {
        return string.Join(", ", pool.Distinct().Select(i =>
        {
            int n = pool.Count(p => p == i);
            return n > 1 ? $"{StageSheetNames.ItemName(i)}×{n}" : StageSheetNames.ItemName(i);
        }));
    }
}
