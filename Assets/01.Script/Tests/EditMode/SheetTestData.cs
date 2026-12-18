using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 시트 시험용 도구. 실제 표 파일 폴더를 한 번 읽고, 시험마다 고쳐 쓸 사본을 만든다. 원본 파일은 건드리지 않는다.
public static class SheetTestData
{
    public static Dictionary<string, List<string[]>> Read(string projectPath) =>
        TextSheets.Read(SheetFiles.FullPath(projectPath));

    public static Dictionary<string, List<string[]>> Copy(Dictionary<string, List<string[]>> sheets) =>
        sheets.ToDictionary(pair => pair.Key, pair => pair.Value.Select(row => (string[])row.Clone()).ToList());

    // 머리글 이름으로 열 번호를 찾는다.
    public static int Column(List<string[]> rows, string header)
    {
        int index = Array.IndexOf(rows[0], header);
        Assert.GreaterOrEqual(index, 0, $"'{header}' 열이 없습니다.");
        return index;
    }

    // 빈 줄이 아닌 첫 데이터 줄.
    public static string[] FirstDataRow(List<string[]> rows) =>
        rows.Skip(1).First(row => row.Any(cell => !string.IsNullOrWhiteSpace(cell)));

    public static void Set(List<string[]> rows, string[] row, string header, string value)
    {
        int column = Column(rows, header);
        Assert.Less(column, row.Length, $"'{header}' 칸이 줄에 없습니다.");
        row[column] = value;
    }
}
