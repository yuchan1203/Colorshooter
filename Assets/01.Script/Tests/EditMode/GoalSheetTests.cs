using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// 퀘스트·업적 목록(Docs/Goals.xlsx)의 검증과, 생성 파일(GoalTable.json)이 원본과 같은지 본다.
// 엑셀은 메모리에서만 고쳐 보고 파일은 건드리지 않는다.
public class GoalSheetTests
{
    private Dictionary<string, List<string[]>> _sheets;
    private GoalTableData _table;

    [OneTimeSetUp]
    public void ReadFiles()
    {
        _sheets = SheetTestData.Read(GoalSheetImporter.SourcePath);
        _table = JsonUtility.FromJson<GoalTableData>(File.ReadAllText(SheetFiles.FullPath(GoalSheetImporter.JsonPath)));
    }

    private List<string> ParseErrors(Dictionary<string, List<string[]>> sheets)
    {
        List<string> errors = new List<string>();
        GoalSheet.Parse(sheets, _table, errors);
        return errors;
    }

    private static void AssertHasError(List<string> errors, string phrase)
    {
        Assert.IsTrue(errors.Any(e => e.Contains(phrase)),
            $"'{phrase}'가 들어간 오류가 없습니다. 받은 오류:\n- " + string.Join("\n- ", errors));
    }

    [Test]
    public void 지금_목록은_오류가_없다()
    {
        List<string> errors = ParseErrors(_sheets);
        Assert.IsEmpty(errors, string.Join("\n", errors));
    }

    [Test]
    public void GoalTable_json은_엑셀을_다시_변환한_결과와_같다()
    {
        List<string> errors = new List<string>();
        GoalSheet.Result result = GoalSheet.Parse(_sheets, _table, errors);
        Assert.IsEmpty(errors, string.Join("\n", errors));

        GoalTableData rebuilt = new GoalTableData();
        rebuilt.Goals.AddRange(result.Goals.Select(g => g.Row));
        rebuilt.Retired.AddRange(result.Retired.Select(r => r.retired));
        GoalTableData saved = new GoalTableData { Goals = _table.Goals, Retired = _table.Retired };

        Assert.AreEqual(JsonUtility.ToJson(saved, true), JsonUtility.ToJson(rebuilt, true),
            "Goals.xlsx가 바뀌었는데 GoalTable.json에 반영되지 않았습니다. 메뉴 ColorShooter/Import Goals로 다시 변환하세요.");
    }

    [Test]
    public void GoalTable_json의_모든_목표를_게임이_읽을_수_있고_Id가_겹치지_않는다()
    {
        foreach (GoalRow row in _table.Goals)
        {
            Assert.IsTrue(GoalCatalog.TryCreate(row, out _, out string error), $"{row.Id}: {error}");
        }
        List<string> ids = _table.Goals.Select(g => g.Id).Concat(_table.Retired.Select(r => r.Id)).ToList();
        Assert.AreEqual(ids.Count, ids.Distinct().Count(), "Id가 겹칩니다: " + string.Join(", ", ids.GroupBy(i => i).Where(g => g.Count() > 1).Select(g => g.Key)));
    }

    [Test]
    public void 빈_Id는_다음_빈_번호와_함께_알린다()
    {
        Dictionary<string, List<string[]>> sheets = SheetTestData.Copy(_sheets);
        List<string[]> quests = sheets[GoalSheet.QuestSheet];
        SheetTestData.Set(quests, SheetTestData.FirstDataRow(quests), "Id", "");
        AssertHasError(ParseErrors(sheets), "Id가 비어 있습니다");
    }

    [Test]
    public void 같은_Id를_두_번_쓰면_막는다()
    {
        Dictionary<string, List<string[]>> sheets = SheetTestData.Copy(_sheets);
        List<string[]> quests = sheets[GoalSheet.QuestSheet];
        string[][] rows = quests.Skip(1).Where(r => r.Any(c => !string.IsNullOrWhiteSpace(c))).Take(2).ToArray();
        int id = SheetTestData.Column(quests, "Id");
        rows[1][id] = rows[0][id];
        AssertHasError(ParseErrors(sheets), "Id가 중복됩니다");
    }

    [Test]
    public void 말없이_지운_Id는_폐기_시트에_적으라고_알린다()
    {
        Dictionary<string, List<string[]>> sheets = SheetTestData.Copy(_sheets);
        List<string[]> quests = sheets[GoalSheet.QuestSheet];
        string[] removed = SheetTestData.FirstDataRow(quests);
        string removedId = removed[SheetTestData.Column(quests, "Id")];
        quests.Remove(removed);
        AssertHasError(ParseErrors(sheets), $"{removedId}가 목록에서 사라졌습니다");
    }

    [Test]
    public void 폐기한_Id는_다시_쓸_수_없다()
    {
        if (_table.Retired.Count == 0) Assert.Ignore("폐기한 Id가 아직 없습니다.");
        Dictionary<string, List<string[]>> sheets = SheetTestData.Copy(_sheets);
        List<string[]> quests = sheets[GoalSheet.QuestSheet];
        SheetTestData.Set(quests, SheetTestData.FirstDataRow(quests), "Id", _table.Retired[0].Id);
        AssertHasError(ParseErrors(sheets), "폐기한 Id입니다");
    }

    [TestCase("-5")]
    [TestCase("abc")]
    public void 보상은_0_이상의_정수여야_한다(string reward)
    {
        Dictionary<string, List<string[]>> sheets = SheetTestData.Copy(_sheets);
        List<string[]> quests = sheets[GoalSheet.QuestSheet];
        SheetTestData.Set(quests, SheetTestData.FirstDataRow(quests), "보상", reward);
        AssertHasError(ParseErrors(sheets), "0 이상의 정수");
    }

    // 통계 키는 한국어 이름이나 enum 이름만 받는다. 숫자는 Enum.TryParse가 받아 정의 안 된 값까지 통과했었다.
    [TestCase("3")]
    [TestCase("99")]
    [TestCase("TotalKills, GamesPlayed")]
    public void 통계_키에_숫자나_정의되지_않은_값을_쓰면_막는다(string stat)
    {
        Dictionary<string, List<string[]>> sheets = SheetTestData.Copy(_sheets);
        List<string[]> quests = sheets[GoalSheet.QuestSheet];
        SheetTestData.Set(quests, SheetTestData.FirstDataRow(quests), "통계 키", stat);
        AssertHasError(ParseErrors(sheets), "통계 키");
    }

    [Test]
    public void enum은_이름으로만_읽는다()
    {
        Assert.IsTrue(EnumNames.TryParse("TotalKills", out StatKey key));
        Assert.AreEqual(StatKey.TotalKills, key);
        Assert.IsFalse(EnumNames.TryParse("3", out StatKey _));
        Assert.IsFalse(EnumNames.TryParse("-1", out StatKey _));
        Assert.IsFalse(EnumNames.TryParse("totalkills", out StatKey _));
        Assert.IsFalse(EnumNames.TryParse("", out StatKey _));
    }

    [Test]
    public void 한_판_조건식이_틀리면_막는다()
    {
        Dictionary<string, List<string[]>> sheets = SheetTestData.Copy(_sheets);
        List<string[]> achievements = sheets[GoalSheet.AchievementSheet];
        int column = SheetTestData.Column(achievements, "한 판 조건");
        string[] row = achievements.Skip(1).FirstOrDefault(r => column < r.Length && !string.IsNullOrWhiteSpace(r[column]));
        if (row == null) Assert.Ignore("한 판 조건을 쓰는 업적이 아직 없습니다.");
        row[column] = "없는이름>=1";
        AssertHasError(ParseErrors(sheets), "한 판 조건");
    }
}
