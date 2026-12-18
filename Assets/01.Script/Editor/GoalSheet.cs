using System;
using System.Collections.Generic;
using System.Linq;

// Docs/Data/Goals의 퀘스트·업적·폐기 시트(표 파일)를 읽어 목표 목록으로 바꾸고 검증한다. 오류는 시트·행 번호와 함께 errors에 모은다.
// 문서는 GoalSheetMarkdown이, 원본 읽기·파일 쓰기와 반영 시점은 GoalSheetImporter가 맡는다.
public static class GoalSheet
{
    public const string QuestSheet = "퀘스트";
    public const string AchievementSheet = "업적";
    public const string RetiredSheet = "폐기";

    public class Goal
    {
        public GoalRow Row;
        public string Where;
    }

    // 읽은 결과. 오류가 있어도 읽은 만큼 들어 있다.
    public class Result
    {
        public List<Goal> Goals;    // 퀘스트 다음에 업적. 각각 시트의 줄 순서이고, 이 순서가 목록 팝업의 순서다.
        public List<(GoalRetired retired, string note)> Retired;
        public int QuestCount;
        public int AchievementCount;
        public string NextQuestId;
        public string NextAchievementId;
    }

    // previous는 지난번에 만든 JSON이다. 쓴 적 있는 Id와 말없이 사라진 Id를 가리는 데 쓴다(없으면 null).
    public static Result Parse(Dictionary<string, List<string[]>> sheets, GoalTableData previous, List<string> errors)
    {
        List<string> usedIds = IdCells(sheets).ToList();
        if (previous != null) usedIds.AddRange(previous.Goals.Select(g => g.Id).Concat(previous.Retired.Select(r => r.Id)));
        string Next(string prefix) => NextId(prefix, usedIds);

        List<Goal> quests = new List<Goal>();
        List<Goal> achievements = new List<Goal>();
        ReadGoals(sheets, QuestSheet, GoalKind.Quest, Next, quests, errors);
        ReadGoals(sheets, AchievementSheet, GoalKind.Achievement, Next, achievements, errors);
        ValidateRepeatStats(quests, errors);
        List<Goal> goals = quests.Concat(achievements).ToList();
        List<(GoalRetired retired, string note)> retired = ReadRetired(sheets, errors);
        ValidateIds(goals, retired, previous, errors);

        return new Result
        {
            Goals = goals,
            Retired = retired,
            QuestCount = quests.Count,
            AchievementCount = achievements.Count,
            NextQuestId = Next("Q"),
            NextAchievementId = Next("A"),
        };
    }

    private static void ReadGoals(Dictionary<string, List<string[]>> sheets, string sheetName, GoalKind kind,
        Func<string, string> nextId, List<Goal> goals, List<string> errors)
    {
        if (!sheets.TryGetValue(sheetName, out List<string[]> rows) || rows.Count == 0)
        {
            errors.Add($"'{sheetName}' 시트가 없습니다.");
            return;
        }

        bool isQuest = kind == GoalKind.Quest;
        string[] required = isQuest
            ? new[] { "Id", "제목", "설명", "보상", "통계 키", "배수" }
            : new[] { "Id", "제목", "설명", "보상", "숨김", "통계 키", "목표", "한 판 조건" };
        Dictionary<string, int> columns = Columns(rows[0]);
        foreach (string name in required)
        {
            if (!columns.ContainsKey(name)) errors.Add($"{sheetName} 시트에 '{name}' 열이 없습니다.");
        }
        if (required.Any(name => !columns.ContainsKey(name))) return;

        string prefix = isQuest ? "Q" : "A";
        for (int i = 1; i < rows.Count; i++)
        {
            string[] cells = rows[i];
            if (cells.All(string.IsNullOrWhiteSpace)) continue;

            string where = $"{sheetName} {i + 1}행";
            string Get(string column) => Cell(cells, columns, column);
            int errorCount = errors.Count;
            void Fail(string message) => errors.Add($"{where}: {message}");

            GoalRow row = new GoalRow
            {
                Id = Get("Id"), Kind = kind.ToString(),
                Title = Get("제목"), Description = Get("설명"), Detail = string.Empty, Stat = string.Empty
            };
            if (row.Id.Length > 0) where += $" ({row.Id})";

            if (row.Id.Length == 0) Fail($"Id가 비어 있습니다. 다음 빈 번호는 {nextId(prefix)}입니다.");
            else if (!row.Id.StartsWith(prefix, StringComparison.Ordinal)) Fail($"{sheetName} Id는 {prefix}로 시작해야 합니다.");
            if (row.Title.Length == 0) Fail("제목이 비어 있습니다.");
            if (!int.TryParse(Get("보상"), out row.Reward) || row.Reward < 0) Fail($"보상 '{Get("보상")}'는 0 이상의 정수여야 합니다.");

            if (!isQuest)
            {
                string hidden = Get("숨김");
                if (hidden is "예" or "O" or "o" or "TRUE" or "1" or "Y") row.Hidden = true;
                else if (hidden is "" or "아니오" or "FALSE" or "0" or "N") row.Hidden = false;
                else Fail($"숨김 '{hidden}'는 '예' 또는 빈칸이어야 합니다.");
            }

            string statText = Get("통계 키");
            string targetText = Get(isQuest ? "배수" : "목표");
            string run = isQuest ? string.Empty : Get("한 판 조건");

            if (isQuest)
            {
                // 반복 퀘스트: 통계 키의 누적 값이 배수만큼 늘 때마다 한 단계. 설명은 목표 자리를 {0}으로 비운 틀이다.
                row.Condition = nameof(GoalConditionType.Repeat);
                if (!int.TryParse(targetText, out row.Target) || row.Target < 1) Fail($"배수 '{targetText}'는 1 이상의 정수여야 합니다.");

                if (statText.Length == 0) Fail($"통계 키가 비어 있습니다. ({string.Join(", ", GoalSheetLabels.RepeatStats.Select(GoalSheetLabels.Label))})");
                else if (!GoalSheetLabels.TryStat(statText, out StatKey repeatStat)) Fail($"통계 키 '{statText}'를 알 수 없습니다. ({string.Join(", ", GoalSheetLabels.RepeatStats.Select(GoalSheetLabels.Label))})");
                else if (!GoalSheetLabels.RepeatStats.Contains(repeatStat))
                {
                    Fail($"통계 키 '{statText}'는 퀘스트에 쓸 수 없습니다. 최고 기록이거나 끝이 있거나 줄어드는 값은 끝없이 이어지지 않습니다. ({string.Join(", ", GoalSheetLabels.RepeatStats.Select(GoalSheetLabels.Label))})");
                }
                else row.Stat = repeatStat.ToString();

                if (run.Length > 0 || statText == GoalSheetLabels.AllKinds) Fail("퀘스트에는 한 판 조건이나 모든 적 종류 처치를 쓸 수 없습니다.");
                if (!DescriptionHasSlot(row.Description)) Fail("설명에는 목표 자리 '{0}'이 한 번 들어가야 합니다. 예: 적 처치 {0}마리");
            }
            else if (run.Length > 0)
            {
                // 한 판 업적: 통계 키·목표 대신 조건식으로 판정한다.
                row.Condition = nameof(GoalConditionType.Run);
                row.Detail = run;
                if (statText.Length > 0 || targetText.Length > 0) Fail("한 판 조건이 있으면 통계 키와 목표는 비워 둡니다.");
                if (!RunCondition.TryParse(run, out _, out string error)) Fail($"한 판 조건: {error}");
                if (row.Description.Length == 0) Fail("한 판 업적은 설명을 직접 적어야 합니다.");
            }
            else
            {
                bool targetOk = int.TryParse(targetText, out row.Target) && row.Target > 0;
                if (!targetOk) Fail($"목표 '{targetText}'는 1 이상의 정수여야 합니다.");

                if (statText == GoalSheetLabels.AllKinds)
                {
                    row.Condition = nameof(GoalConditionType.KillsByKind);
                    if (row.Description.Length == 0 && targetOk) row.Description = GoalSheetLabels.AllKindsDescription(row.Target);
                }
                else if (GoalSheetLabels.TryStat(statText, out StatKey stat))
                {
                    row.Condition = nameof(GoalConditionType.Stat);
                    row.Stat = stat.ToString();
                    if (stat == StatKey.ClearedStages && row.Target > CampaignProgress.TotalStages)
                    {
                        Fail($"클리어 스테이지 목표는 {CampaignProgress.TotalStages} 이하여야 합니다.");
                    }
                    if (row.Description.Length == 0 && targetOk) row.Description = GoalSheetLabels.AutoDescription(stat, row.Target);
                }
                else
                {
                    string hint = statText.Length == 0 ? "통계 키가 비어 있습니다." : $"통계 키 '{statText}'를 알 수 없습니다.";
                    Fail($"{hint} ({string.Join(", ", GoalSheetLabels.Stats.Keys)}, {GoalSheetLabels.AllKinds})");
                }
            }

            // 마지막으로 게임이 읽는 방식 그대로 만들어 본다.
            if (errors.Count == errorCount && !GoalCatalog.TryCreate(row, out _, out string createError)) Fail(createError);

            goals.Add(new Goal { Row = row, Where = where });
        }
    }

    // 같은 통계 키를 두 번 쓰면 한 값이 두 줄로 보상을 받게 되므로 막는다.
    private static void ValidateRepeatStats(List<Goal> quests, List<string> errors)
    {
        HashSet<string> seen = new HashSet<string>();
        foreach (Goal quest in quests)
        {
            if (quest.Row.Stat.Length > 0 && !seen.Add(quest.Row.Stat))
            {
                errors.Add($"{quest.Where}: 통계 키 '{GoalSheetLabels.Label(Enum.Parse<StatKey>(quest.Row.Stat))}'가 이미 다른 퀘스트에 쓰였습니다.");
            }
        }
    }

    // string.Format에 목표 하나를 넣을 수 있는 틀인지(자리 {0}이 있고 깨진 중괄호가 없는지)
    private static bool DescriptionHasSlot(string description)
    {
        if (!description.Contains("{0}")) return false;
        try
        {
            return string.Format(description, "1") != description;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    // 퀘스트·업적·폐기 시트와 이전 JSON에서 쓴 적 있는 번호 중 가장 큰 것 + 1
    private static string NextId(string prefix, IEnumerable<string> usedIds)
    {
        int max = 0;
        foreach (string id in usedIds)
        {
            if (id != null && id.StartsWith(prefix, StringComparison.Ordinal) && int.TryParse(id.Substring(prefix.Length), out int number))
            {
                max = Math.Max(max, number);
            }
        }
        return prefix + (max + 1).ToString("00");
    }

    private static IEnumerable<string> IdCells(Dictionary<string, List<string[]>> sheets)
    {
        foreach (string sheetName in new[] { QuestSheet, AchievementSheet, RetiredSheet })
        {
            if (!sheets.TryGetValue(sheetName, out List<string[]> rows) || rows.Count == 0) continue;
            Dictionary<string, int> columns = Columns(rows[0]);
            for (int i = 1; i < rows.Count; i++) yield return Cell(rows[i], columns, "Id");
        }
    }

    private static List<(GoalRetired, string)> ReadRetired(Dictionary<string, List<string[]>> sheets, List<string> errors)
    {
        List<(GoalRetired, string)> list = new List<(GoalRetired, string)>();
        if (!sheets.TryGetValue(RetiredSheet, out List<string[]> rows) || rows.Count == 0)
        {
            errors.Add($"'{RetiredSheet}' 시트가 없습니다.");
            return list;
        }

        Dictionary<string, int> columns = Columns(rows[0]);
        if (!columns.ContainsKey("Id") || !columns.ContainsKey("옮긴 Id"))
        {
            errors.Add($"{RetiredSheet} 시트에 'Id'·'옮긴 Id' 열이 있어야 합니다.");
            return list;
        }

        for (int i = 1; i < rows.Count; i++)
        {
            string[] cells = rows[i];
            if (cells.All(string.IsNullOrWhiteSpace)) continue;

            string id = Cell(cells, columns, "Id");
            if (id.Length == 0)
            {
                errors.Add($"{RetiredSheet} {i + 1}행: Id가 비어 있습니다.");
                continue;
            }
            list.Add((new GoalRetired { Id = id, To = Cell(cells, columns, "옮긴 Id") }, Cell(cells, columns, "메모")));
        }
        return list;
    }

    // Id는 저장 키다. 중복, 폐기한 Id 재사용, 말없이 사라진 Id를 막는다.
    private static void ValidateIds(List<Goal> goals, List<(GoalRetired retired, string note)> retired,
        GoalTableData previous, List<string> errors)
    {
        HashSet<string> ids = new HashSet<string>();
        foreach (Goal goal in goals)
        {
            if (goal.Row.Id.Length > 0 && !ids.Add(goal.Row.Id)) errors.Add($"{goal.Where}: Id가 중복됩니다.");
        }

        HashSet<string> retiredIds = new HashSet<string>();
        foreach ((GoalRetired r, _) in retired)
        {
            if (!retiredIds.Add(r.Id)) errors.Add($"{RetiredSheet} 시트: {r.Id}가 중복됩니다.");
            if (ids.Contains(r.Id)) errors.Add($"{r.Id}는 폐기한 Id입니다. 다시 쓰지 말고 새 Id를 정하세요.");
            if (!string.IsNullOrEmpty(r.To) && !ids.Contains(r.To)) errors.Add($"{RetiredSheet} 시트: {r.Id}의 옮긴 Id {r.To}가 목록에 없습니다.");
        }

        if (previous == null) return;
        IEnumerable<string> known = previous.Goals.Select(g => g.Id).Concat(previous.Retired?.Select(r => r.Id) ?? Enumerable.Empty<string>());
        foreach (string id in known.Distinct())
        {
            if (!ids.Contains(id) && !retiredIds.Contains(id))
            {
                errors.Add($"{id}가 목록에서 사라졌습니다. Id를 바꿨거나 지웠다면 {RetiredSheet} 시트에 적으세요.");
            }
        }
    }

    private static Dictionary<string, int> Columns(string[] header)
    {
        Dictionary<string, int> columns = new Dictionary<string, int>();
        for (int i = 0; i < header.Length; i++)
        {
            string name = header[i].Trim();
            if (name.Length > 0 && !columns.ContainsKey(name)) columns.Add(name, i);
        }
        return columns;
    }

    private static string Cell(string[] cells, Dictionary<string, int> columns, string column)
    {
        return columns.TryGetValue(column, out int index) && index < cells.Length ? cells[index].Trim() : string.Empty;
    }
}
