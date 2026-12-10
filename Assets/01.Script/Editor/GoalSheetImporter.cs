using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

// Docs/Goals.xlsx(퀘스트·업적 목록의 원본)를 검증해 03.Data/GoalTable.json과 Docs/Goals.md를 만든다.
// GoalTable.json은 GameAssets에서 참조하므로 같은 경로에 덮어써 GUID를 유지한다.
// 엑셀에서 저장한 뒤 에디터로 돌아올 때, 플레이를 시작할 때, 스크립트를 다시 불러올 때 해시를 비교해 바뀌었으면 변환한다.
// 오류가 있으면 아무것도 쓰지 않고 시트·행 번호와 함께 콘솔에 알린다(이전 목록이 그대로 남는다).
[InitializeOnLoad]
public static class GoalSheetImporter
{
    public const string SourcePath = "Docs/Goals.xlsx";
    public const string JsonPath = "Assets/03.Data/GoalTable.json";
    public const string MarkdownPath = "Docs/Goals.md";

    private const string QuestSheet = "퀘스트";
    private const string AchievementSheet = "업적";
    private const string RetiredSheet = "폐기";

    // 같은 오류를 에디터에 돌아올 때마다 다시 띄우지 않도록, 마지막으로 실패한 파일 해시를 기억한다.
    private static string _failedHash;

    private class SheetGoal
    {
        public GoalRow Row;
        public string Where;
    }

    static GoalSheetImporter()
    {
        EditorApplication.focusChanged += focused =>
        {
            if (focused && !EditorApplication.isPlaying) ImportIfChanged();
        };
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) ImportIfChanged();
        };
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) ImportIfChanged();
        };
    }

    [MenuItem("ColorShooter/Import Goals (Goals.xlsx)")]
    private static void ImportMenu()
    {
        if (Import(force: true)) EditorUtility.DisplayDialog("Goals.xlsx", "퀘스트·업적 목록을 반영했습니다.", "확인");
        else EditorUtility.DisplayDialog("Goals.xlsx", "오류가 있어 반영하지 않았습니다. 콘솔을 확인하세요.", "확인");
    }

    public static bool ImportIfChanged() => Import(force: false);

    // 반영했거나 이미 최신이면 true.
    public static bool Import(bool force)
    {
        string sourceFull = FullPath(SourcePath);
        if (!File.Exists(sourceFull))
        {
            if (force) Debug.LogError($"[Goals] {SourcePath}이 없습니다.");
            return false;
        }

        byte[] bytes;
        try
        {
            using FileStream stream = new FileStream(sourceFull, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using MemoryStream copy = new MemoryStream();
            stream.CopyTo(copy);
            bytes = copy.ToArray();
        }
        catch (IOException e)
        {
            // 엑셀이 저장하는 도중일 수 있다. 다음에 에디터로 돌아올 때 다시 시도한다.
            Debug.LogWarning($"[Goals] {SourcePath}을 읽지 못했습니다: {e.Message}");
            return false;
        }

        string hash = Hash(bytes);
        GoalTableData previous = ReadPrevious();
        if (!force && previous != null && previous.SourceHash == hash) return true;
        if (!force && hash == _failedHash) return false;

        List<string> errors = new List<string>();
        Dictionary<string, List<string[]>> sheets;
        try
        {
            using MemoryStream stream = new MemoryStream(bytes);
            sheets = XlsxReader.Read(stream);
        }
        catch (Exception e)
        {
            _failedHash = hash;
            Debug.LogError($"[Goals] {SourcePath}을 열지 못했습니다: {e.Message}");
            return false;
        }

        List<string> usedIds = IdCells(sheets).ToList();
        if (previous != null) usedIds.AddRange(previous.Goals.Select(g => g.Id).Concat(previous.Retired.Select(r => r.Id)));
        string Next(string prefix) => NextId(prefix, usedIds);

        List<SheetGoal> quests = new List<SheetGoal>();
        List<SheetGoal> achievements = new List<SheetGoal>();
        ReadGoals(sheets, QuestSheet, GoalKind.Quest, Next, quests, errors);
        ReadGoals(sheets, AchievementSheet, GoalKind.Achievement, Next, achievements, errors);
        List<SheetGoal> goals = OrderQuests(quests, errors).Concat(achievements).ToList();
        List<(GoalRetired retired, string note)> retired = ReadRetired(sheets, errors);
        ValidateIds(goals, retired, previous, errors);

        if (errors.Count > 0)
        {
            _failedHash = hash;
            Debug.LogError($"[Goals] {SourcePath}에 오류가 {errors.Count}개 있어 반영하지 않았습니다.\n- " + string.Join("\n- ", errors));
            return false;
        }

        _failedHash = null;
        GoalTableData table = new GoalTableData { SourceHash = hash };
        table.Goals.AddRange(goals.Select(g => g.Row));
        table.Retired.AddRange(retired.Select(r => r.retired));

        WriteText(JsonPath, JsonUtility.ToJson(table, true));
        AssetDatabase.ImportAsset(JsonPath);
        WriteText(MarkdownPath, BuildMarkdown(goals, retired, Next("Q"), Next("A")));
        GoalCatalog.Reload();

        Debug.Log($"[Goals] {SourcePath} 반영: 퀘스트 {quests.Count}개, 업적 {achievements.Count}개");
        return true;
    }

    private static void ReadGoals(Dictionary<string, List<string[]>> sheets, string sheetName, GoalKind kind,
        Func<string, string> nextId, List<SheetGoal> goals, List<string> errors)
    {
        if (!sheets.TryGetValue(sheetName, out List<string[]> rows) || rows.Count == 0)
        {
            errors.Add($"'{sheetName}' 시트가 없습니다.");
            return;
        }

        bool isQuest = kind == GoalKind.Quest;
        string[] required = isQuest
            ? new[] { "Id", "제목", "설명", "보상", "통계 키", "목표" }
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
                Id = Get("Id"), Kind = kind.ToString(), Group = string.Empty,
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
            string targetText = Get("목표");
            string run = isQuest ? string.Empty : Get("한 판 조건");

            if (run.Length > 0)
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
                else if (GoalSheetLabels.Stats.TryGetValue(statText, out StatKey stat) || Enum.TryParse(statText, out stat))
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

                // 같은 통계 키의 퀘스트는 한 묶음이다.
                if (isQuest) row.Group = statText == GoalSheetLabels.AllKinds ? statText : GoalSheetLabels.Stats.ContainsKey(statText) ? statText
                    : Enum.TryParse(statText, out StatKey key) ? GoalSheetLabels.Label(key) : statText;
            }

            // 마지막으로 게임이 읽는 방식 그대로 만들어 본다.
            if (errors.Count == errorCount && !GoalCatalog.TryCreate(row, out _, out string createError)) Fail(createError);

            goals.Add(new SheetGoal { Row = row, Where = where });
        }
    }

    // 묶음은 처음 나온 줄의 자리에 두고, 묶음 안 단계는 목표가 작은 순서로 늘어놓는다.
    private static List<SheetGoal> OrderQuests(List<SheetGoal> quests, List<string> errors)
    {
        List<SheetGoal> ordered = new List<SheetGoal>();
        foreach (IGrouping<string, SheetGoal> group in quests.GroupBy(q => q.Row.Group))
        {
            List<SheetGoal> steps = group.OrderBy(q => q.Row.Target).ToList();
            for (int i = 1; i < steps.Count; i++)
            {
                if (steps[i].Row.Target == steps[i - 1].Row.Target)
                {
                    errors.Add($"{steps[i].Where}: 같은 통계 키 '{group.Key}'에 목표 {steps[i].Row.Target}인 퀘스트가 이미 있습니다({steps[i - 1].Row.Id}).");
                }
            }
            ordered.AddRange(steps);
        }
        return ordered;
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
    private static void ValidateIds(List<SheetGoal> goals, List<(GoalRetired retired, string note)> retired,
        GoalTableData previous, List<string> errors)
    {
        HashSet<string> ids = new HashSet<string>();
        foreach (SheetGoal goal in goals)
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

    private static string BuildMarkdown(List<SheetGoal> goals, List<(GoalRetired retired, string note)> retired,
        string nextQuest, string nextAchievement)
    {
        StringBuilder md = new StringBuilder();
        md.Append("# 퀘스트·업적 목록\n\n");
        md.Append("> `Docs/Goals.xlsx`에서 자동으로 만든 문서다. 직접 고치지 말고 엑셀을 고친 뒤 유니티로 돌아오면 다시 만들어진다.\n");
        md.Append("> 목록 표시·알림·판정 규칙은 [GameDesign 8.3·8.4](GameDesign.md)에 있다. 표의 순서가 목록 팝업의 순서다.\n\n");
        md.Append($"다음 빈 Id: 퀘스트 **{nextQuest}**, 업적 **{nextAchievement}**\n\n");

        List<SheetGoal> quests = goals.Where(g => g.Row.Kind == nameof(GoalKind.Quest)).ToList();
        md.Append("## 퀘스트\n\n");
        md.Append("같은 통계 키의 퀘스트는 한 묶음이다. 목표가 작은 단계부터 이어지고, 목록에는 아직 받지 않은 가장 앞 단계만 보인다.\n\n");
        md.Append("| 묶음 | 목표 | ID | 이름 | 설명 | 보상 |\n|---|---|---|---|---|---|\n");
        foreach (SheetGoal q in quests)
        {
            md.Append($"| {Md(q.Row.Group)} | {q.Row.Target:N0} | {q.Row.Id} | {Md(q.Row.Title)} | {Md(q.Row.Description)} | {q.Row.Reward:N0} G |\n");
        }
        md.Append($"\n{quests.Count}개, 합계 {quests.Sum(q => q.Row.Reward):N0} G\n\n");

        List<SheetGoal> achievements = goals.Where(g => g.Row.Kind == nameof(GoalKind.Achievement)).ToList();
        md.Append("## 업적\n\n");
        md.Append("| ID | 이름 | 설명 | 판정 | 보상 |\n|---|---|---|---|---|\n");
        foreach (SheetGoal a in achievements)
        {
            string title = Md(a.Row.Title) + (a.Row.Hidden ? " (숨김)" : string.Empty);
            md.Append($"| {a.Row.Id} | {title} | {Md(a.Row.Description)} | {Judge(a.Row)} | {a.Row.Reward:N0} G |\n");
        }
        md.Append($"\n{achievements.Count}개, 합계 {achievements.Sum(a => a.Row.Reward):N0} G\n");

        if (retired.Count > 0)
        {
            md.Append("\n## 폐기한 Id\n\n다시 쓰지 않는다. 옮긴 Id가 있으면 저장된 상태가 그 Id로 넘어간다.\n\n");
            md.Append("| Id | 옮긴 Id | 메모 |\n|---|---|---|\n");
            foreach ((GoalRetired r, string note) in retired) md.Append($"| {r.Id} | {r.To} | {Md(note)} |\n");
        }
        return md.ToString();
    }

    private static string Judge(GoalRow row)
    {
        Enum.TryParse(row.Condition, out GoalConditionType condition);
        switch (condition)
        {
            case GoalConditionType.Stat:
                Enum.TryParse(row.Stat, out StatKey stat);
                return $"{GoalSheetLabels.Label(stat)} ≥ {row.Target:N0}";
            case GoalConditionType.Run:
                return $"한 판: `{row.Detail}`";
            case GoalConditionType.KillsByKind:
                return $"{GoalSheetLabels.AllKinds} ≥ {row.Target:N0} (보스 {Math.Max(1, row.Target / 10):N0})";
            default:
                return string.Empty;
        }
    }

    private static string Md(string text) => string.IsNullOrEmpty(text) ? string.Empty : text.Replace("|", "\\|").Replace("\n", " ");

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

    private static GoalTableData ReadPrevious()
    {
        string path = FullPath(JsonPath);
        if (!File.Exists(path)) return null;
        try
        {
            return JsonUtility.FromJson<GoalTableData>(File.ReadAllText(path));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }

    private static void WriteText(string projectPath, string text)
    {
        string path = FullPath(projectPath);
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, text.Replace("\r\n", "\n"), new UTF8Encoding(false));
    }

    private static string Hash(byte[] bytes)
    {
        using SHA1 sha = SHA1.Create();
        return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant();
    }

    private static string FullPath(string projectPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", projectPath));
}
