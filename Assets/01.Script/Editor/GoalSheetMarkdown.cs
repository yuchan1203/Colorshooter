using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// Docs/Goals.md: 엑셀은 diff가 안 보이므로 퀘스트·업적 목록을 표로 남겨 리뷰한다. 직접 고치지 않는다.
public static class GoalSheetMarkdown
{
    public static string Build(GoalSheet.Result sheet)
    {
        StringBuilder md = new StringBuilder();
        md.Append("# 퀘스트·업적 목록\n\n");
        md.Append("> `Docs/Goals.xlsx`에서 자동으로 만든 문서다. 직접 고치지 말고 엑셀을 고친 뒤 유니티로 돌아오면 다시 만들어진다.\n");
        md.Append("> 목록 표시·알림·판정 규칙은 [GameDesign 8.3·8.4](Design/08-Meta.md)에 있다. 표의 순서가 목록 팝업의 순서다.\n\n");
        md.Append($"다음 빈 Id: 퀘스트 **{sheet.NextQuestId}**, 업적 **{sheet.NextAchievementId}**\n\n");

        List<GoalSheet.Goal> quests = sheet.Goals.Where(g => g.Row.Kind == nameof(GoalKind.Quest)).ToList();
        md.Append("## 퀘스트\n\n");
        md.Append("같은 통계 키의 퀘스트는 한 묶음이다. 목표가 작은 단계부터 이어지고, 목록에는 아직 받지 않은 가장 앞 단계만 보인다.\n\n");
        md.Append("| 묶음 | 목표 | ID | 이름 | 설명 | 보상 |\n|---|---|---|---|---|---|\n");
        foreach (GoalSheet.Goal q in quests)
        {
            md.Append($"| {Md(q.Row.Group)} | {q.Row.Target:N0} | {q.Row.Id} | {Md(q.Row.Title)} | {Md(q.Row.Description)} | {q.Row.Reward:N0} G |\n");
        }
        md.Append($"\n{quests.Count}개, 합계 {quests.Sum(q => q.Row.Reward):N0} G\n\n");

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
}
