using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

// 표 파일(.tsv) 읽기·쓰기(TextSheets). 줄 번호가 행 번호로 이어져야 오류 메시지가 파일의 줄을 가리킨다.
public class TextSheetsTests
{
    [Test]
    public void 줄은_행이_되고_빈_줄도_행으로_센다()
    {
        List<string[]> rows = TextSheets.ParseRows("번호\t이름\n\n1\t첫 물감\n");
        Assert.AreEqual(3, rows.Count, "끝의 줄바꿈 뒤 빈 조각은 행이 아니다");
        CollectionAssert.AreEqual(new[] { "번호", "이름" }, rows[0]);
        Assert.IsEmpty(rows[1], "빈 줄은 빈 행(행 번호는 이어진다)");
        CollectionAssert.AreEqual(new[] { "1", "첫 물감" }, rows[2]);
    }

    [Test]
    public void CRLF와_LF를_같게_읽고_빈_칸은_빈_문자열이다()
    {
        List<string[]> crlf = TextSheets.ParseRows("a\t\tc\r\nd\te\tf\r\n");
        List<string[]> lf = TextSheets.ParseRows("a\t\tc\nd\te\tf\n");
        Assert.AreEqual(lf.Count, crlf.Count);
        CollectionAssert.AreEqual(new[] { "a", "", "c" }, crlf[0]);
        CollectionAssert.AreEqual(lf[1], crlf[1]);
    }

    [Test]
    public void 쓰면_줄_끝의_빈_칸을_떼고_다시_읽으면_같은_값이다()
    {
        List<string[]> rows = new List<string[]>
        {
            new[] { "Id", "제목", "메모" },
            new[] { "Q1", "스테이지 플레이", "" },
            System.Array.Empty<string>(),
            new[] { "Q2", "", "중간 빈 칸" },
        };
        string text = TextSheets.Write(rows);
        Assert.AreEqual("Id\t제목\t메모\nQ1\t스테이지 플레이\n\nQ2\t\t중간 빈 칸\n", text);

        List<string[]> back = TextSheets.ParseRows(text);
        Assert.AreEqual(rows.Count, back.Count);
        CollectionAssert.AreEqual(new[] { "Q2", "", "중간 빈 칸" }, back[3]);
    }

    [Test]
    public void 칸에_탭이나_줄바꿈이_있으면_쓰지_않는다()
    {
        Assert.Throws<InvalidDataException>(() => TextSheets.Write(new[] { new[] { "a\tb" } }));
        Assert.Throws<InvalidDataException>(() => TextSheets.Write(new[] { new[] { "a\nb" } }));
    }

    [Test]
    public void 파일_이름이_시트_이름이_된다()
    {
        Dictionary<string, List<string[]>> sheets = TextSheets.Parse(new Dictionary<string, string> { { "웨이브", "스테이지\t순서\n1\t1\n" } });
        Assert.IsTrue(sheets.ContainsKey("웨이브"));
        Assert.AreEqual(2, sheets["웨이브"].Count);
    }

    [Test]
    public void 원본_폴더의_파일은_LF이고_BOM이_없다()
    {
        foreach (string folder in new[] { StageSheetImporter.SourcePath, GoalSheetImporter.SourcePath })
        {
            foreach (string path in Directory.GetFiles(SheetFiles.FullPath(folder), "*" + TextSheets.Extension))
            {
                byte[] bytes = File.ReadAllBytes(path);
                Assert.IsFalse(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF, $"{path}: BOM이 있습니다.");
                Assert.IsFalse(System.Array.IndexOf(bytes, (byte)'\r') >= 0, $"{path}: CRLF가 있습니다(LF만 씁니다).");
            }
        }
    }
}
