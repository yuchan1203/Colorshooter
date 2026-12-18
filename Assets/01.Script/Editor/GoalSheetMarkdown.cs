using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// Docs/Goals.md: 퀘스트·업적 목록을 표로, 표 파일에 쓸 수 있는 이름을 목록으로 남겨 조회한다. 직접 고치지 않는다.
public static class GoalSheetMarkdown
{
    public static string Build(GoalSheet.Result sheet)
    {
        StringBuilder md = new StringBuilder();
        md.Append("# 퀘스트·업적 목록\n\n");
        md.Append("> `Docs/Data/Goals/`의 표 파일에서 자동으로 만든 문서다. 직접 고치지 말고 표 파일을 고친 뒤 유니티로 돌아오면 다시 만들어진다.\n");
        md.Append("> 목록 표시·알림·판정 규칙은 [GameDesign 8.3·8.4](Design/08-Meta.md)에 있다. 표의 순서가 목록 팝업의 순서다.\n\n");
        md.Append($"다음 빈 Id: 퀘스트 **{sheet.NextQuestId}**, 업적 **{sheet.NextAchievementId}**\n\n");

        List<GoalSheet.Goal> quests = sheet.Goals.Where(g => g.Row.Kind == nameof(GoalKind.Quest)).ToList();
        md.Append("## 퀘스트\n\n");
        md.Append("단계가 끝없이 이어지는 반복 퀘스트다. N단계 목표 = 배수 × N, 보상은 단계와 상관없이 같다. 값은 누적이라 단계를 받아도 0으로 돌아가지 않는다.\n\n");
        md.Append("| 순서 | ID | 제목 | 세는 값 | 배수 | 1~3단계 목표 | 설명(1단계) | 보상 |\n|---|---|---|---|---|---|---|---|\n");
        for (int i = 0; i < quests.Count; i++)
        {
            GoalRow row = quests[i].Row;
            Enum.TryParse(row.Stat, out StatKey stat);
            string steps = string.Join(" → ", Enumerable.Range(1, 3).Select(n => (row.Target * n).ToString("N0")));
            string description = SafeFormat(row.Description, row.Target);
            md.Append($"| {i + 1} | {row.Id} | {Md(row.Title)} | {GoalSheetLabels.Label(stat)} | {row.Target:N0} | {steps} | {Md(description)} | {row.Reward:N0} G/단계 |\n");
        }
        md.Append($"\n{quests.Count}개\n\n");

        List<GoalSheet.Goal> achievements = sheet.Goals.Where(g => g.Row.Kind == nameof(GoalKind.Achievement)).ToList();
        md.Append("## 업적\n\n");
        md.Append("| ID | 이름 | 설명 | 판정 | 보상 |\n|---|---|---|---|---|\n");
        foreach (GoalSheet.Goal a in achievements)
        {
            string title = Md(a.Row.Title) + (a.Row.Hidden ? " (숨김)" : string.Empty);
            md.Append($"| {a.Row.Id} | {title} | {Md(a.Row.Description)} | {Judge(a.Row)} | {a.Row.Reward:N0} G |\n");
        }
        md.Append($"\n{achievements.Count}개, 합계 {achievements.Sum(a => a.Row.Reward):N0} G\n");

        if (sheet.Retired.Count > 0)
        {
            md.Append("\n## 폐기한 Id\n\n다시 쓰지 않는다. 옮긴 Id가 있으면 저장된 상태가 그 Id로 넘어간다.\n\n");
            md.Append("| Id | 옮긴 Id | 메모 |\n|---|---|---|\n");
            foreach ((GoalRetired r, string note) in sheet.Retired) md.Append($"| {r.Id} | {r.To} | {Md(note)} |\n");
        }
        AppendNames(md);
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
                return $"{GoalSheetLabels.AllKinds} ≥ {row.Target:N0} (엘리트 {GoalCatalog.EliteTarget(row.Target):N0}, 보스 {GoalCatalog.BossTarget(row.Target):N0})";
            case GoalConditionType.Repeat:
                Enum.TryParse(row.Stat, out StatKey repeatStat);
                return $"{GoalSheetLabels.Label(repeatStat)} {row.Target:N0}마다 한 단계";
            default:
                return string.Empty;
        }
    }

    // 표 파일에 쓸 수 있는 이름. 이름의 원본은 코드(GoalSheetLabels, RunCondition)이고 뜻과 작성 요령은 Docs/Data/README.md에 있다.
    private static void AppendNames(StringBuilder md)
    {
        md.Append("\n## 쓸 수 있는 이름\n\n");
        md.Append("> 뜻과 작성 요령은 [Docs/Data/README.md](Data/README.md)에 있다. 모르는 이름은 반영할 때 오류로 알린다.\n\n");
        md.Append("| 통계 키 | 설명을 비웠을 때(N = 목표) |\n|---|---|\n");
        foreach (KeyValuePair<string, StatKey> pair in GoalSheetLabels.Stats)
            md.Append($"| {pair.Key} | {GoalSheetLabels.Template(pair.Value)} |\n");
        md.Append($"| {GoalSheetLabels.AllKinds} | 모든 적 종류 처치 (일반 각 N마리, 엘리트 각 N×2/5마리, 보스 N/5번) |\n");
        md.Append($"\n한 판 조건 이름: {string.Join(", ", RunCondition.FieldNames)}\n");
    }

    private static string SafeFormat(string format, int target)
    {
        try { return string.Format(format, target.ToString("N0")); }
        catch (FormatException) { return format; }
    }

    private static string Md(string text) => string.IsNullOrEmpty(text) ? string.Empty : text.Replace("|", "\\|").Replace("\n", " ");
}
