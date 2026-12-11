using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using NUnit.Framework;

// 엑셀 읽기(XlsxReader)가 엑셀이 아닌 도구로 저장한 파일 모양도 알아보게 읽는지 본다. 파일은 메모리에서 만든다.
public class XlsxReaderTests
{
    private const string Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PackageRel = "http://schemas.openxmlformats.org/package/2006/relationships";

    // 시트 하나("시험")짜리 xlsx. sheetData 안의 XML을 받는다.
    private static MemoryStream Book(string sheetData)
    {
        MemoryStream stream = new MemoryStream();
        using (ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            Write(zip, "xl/workbook.xml",
                $"<workbook xmlns=\"{Main}\" xmlns:r=\"{Rel}\"><sheets><sheet name=\"시험\" sheetId=\"1\" r:id=\"rId1\"/></sheets></workbook>");
            Write(zip, "xl/_rels/workbook.xml.rels",
                $"<Relationships xmlns=\"{PackageRel}\"><Relationship Id=\"rId1\" Type=\"{Rel}/worksheet\" Target=\"worksheets/sheet1.xml\"/></Relationships>");
            Write(zip, "xl/worksheets/sheet1.xml", $"<worksheet xmlns=\"{Main}\"><sheetData>{sheetData}</sheetData></worksheet>");
        }
        stream.Position = 0;
        return stream;
    }

    private static void Write(ZipArchive zip, string name, string xml)
    {
        using StreamWriter writer = new StreamWriter(zip.CreateEntry(name).Open(), new UTF8Encoding(false));
        writer.Write(xml);
    }

    [Test]
    public void 위치가_있는_행과_칸은_그_자리에_읽는다()
    {
        List<string[]> rows = XlsxReader.Read(Book(
            "<row r=\"1\"><c r=\"A1\" t=\"inlineStr\"><is><t>머리</t></is></c></row>" +
            "<row r=\"3\"><c r=\"B3\"><v>5</v></c></row>"))["시험"];

        Assert.AreEqual(3, rows.Count);
        Assert.AreEqual("머리", rows[0][0]);
        Assert.IsEmpty(rows[1]);
        Assert.AreEqual(new[] { "", "5" }, rows[2]);
    }

    [Test]
    public void 위치가_없는_행과_칸은_차례대로_읽는다()
    {
        List<string[]> rows = XlsxReader.Read(Book(
            "<row><c><v>1</v></c><c><v>2.5</v></c></row>" +
            "<row><c t=\"inlineStr\"><is><t>가</t></is></c></row>"))["시험"];

        Assert.AreEqual(2, rows.Count);
        Assert.AreEqual(new[] { "1", "2.5" }, rows[0]);
        Assert.AreEqual(new[] { "가" }, rows[1]);
    }

    [Test]
    public void 계산된_값이_있는_수식은_값을_읽는다()
    {
        List<string[]> rows = XlsxReader.Read(Book("<row r=\"1\"><c r=\"A1\"><f>1+1</f><v>2</v></c></row>"))["시험"];
        Assert.AreEqual("2", rows[0][0]);
    }

    [Test]
    public void 계산된_값이_없는_수식은_칸_위치와_함께_알린다()
    {
        InvalidDataException e = Assert.Throws<InvalidDataException>(() =>
            XlsxReader.Read(Book("<row r=\"1\"><c r=\"C1\"><f>A1+B1</f></c></row>")));
        StringAssert.Contains("'시험' 시트 C1", e.Message);
    }
}
