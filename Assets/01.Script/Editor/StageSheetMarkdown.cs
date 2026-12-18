using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

// Docs/Stages.md: 스테이지 구성과 검증 결과를 표로, 표 파일에 쓸 수 있는 이름을 목록으로 남겨 조회한다. 직접 고치지 않는다.
public static class StageSheetMarkdown
{
    public static string Build(List<StageSheet.Stage> stages, Dictionary<int, StageSheetCheck.Estimate> estimates)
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
