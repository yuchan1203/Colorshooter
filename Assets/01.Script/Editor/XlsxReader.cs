using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Xml;

// .xlsx의 시트를 문자열 표로 읽는다. 값만 읽고 서식은 무시한다. Goals.xlsx 변환에 쓴다.
// .xlsx는 ZIP 안의 XML이라 외부 라이브러리 없이 읽는다. 엑셀이 파일을 연 채여도 읽을 수 있게 공유 모드로 연다.
public static class XlsxReader
{
    private const string MainNs = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private const string RelNs = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private const string PackageRelNs = "http://schemas.openxmlformats.org/package/2006/relationships";

    // 시트 이름 → 행 목록. 각 행은 A열부터의 칸 값이고, 빈 칸은 빈 문자열이다.
    public static Dictionary<string, List<string[]>> Read(string path)
    {
        using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Read(stream);
    }

    public static Dictionary<string, List<string[]>> Read(Stream stream)
    {
        using ZipArchive zip = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);

        List<string> shared = ReadSharedStrings(zip);
        Dictionary<string, string> relTargets = ReadWorkbookRels(zip);

        Dictionary<string, List<string[]>> sheets = new Dictionary<string, List<string[]>>();
        XmlDocument workbook = Load(zip, "xl/workbook.xml");
        XmlNamespaceManager ns = Ns(workbook);
        foreach (XmlElement sheet in workbook.SelectNodes("//m:sheets/m:sheet", ns))
        {
            string name = sheet.GetAttribute("name");
            string relId = sheet.GetAttribute("id", RelNs);
            if (!relTargets.TryGetValue(relId, out string target)) continue;
            sheets[name] = ReadSheet(zip, target, shared, name);
        }
        return sheets;
    }

    // 행·칸의 위치(r)는 없어도 된다(파일 형식상 선택). 없으면 바로 앞 행·칸의 다음 자리다.
    private static List<string[]> ReadSheet(ZipArchive zip, string entry, List<string> shared, string sheetName)
    {
        XmlDocument doc = Load(zip, entry);
        XmlNamespaceManager ns = Ns(doc);
        List<string[]> rows = new List<string[]>();

        foreach (XmlElement row in doc.SelectNodes("//m:sheetData/m:row", ns))
        {
            string rowRef = row.GetAttribute("r");
            int rowIndex = rowRef.Length > 0 && int.TryParse(rowRef, NumberStyles.Integer, CultureInfo.InvariantCulture, out int r) ? r - 1 : rows.Count;
            if (rowIndex < rows.Count) throw new InvalidDataException($"'{sheetName}' 시트의 행 번호({rowRef})가 앞 행보다 작습니다.");
            while (rows.Count < rowIndex) rows.Add(Array.Empty<string>());

            List<string> cells = new List<string>();
            foreach (XmlElement cell in row.SelectNodes("m:c", ns))
            {
                string cellRef = cell.GetAttribute("r");
                int column = cellRef.Length > 0 ? ColumnIndex(cellRef) : cells.Count;
                while (cells.Count < column) cells.Add(string.Empty);
                cells.Add(CellValue(cell, ns, shared, sheetName, cellRef.Length > 0 ? cellRef : $"{rows.Count + 1}행 {cells.Count + 1}열"));
            }
            rows.Add(cells.ToArray());
        }
        return rows;
    }

    private static string CellValue(XmlElement cell, XmlNamespaceManager ns, List<string> shared, string sheetName, string where)
    {
        string type = cell.GetAttribute("t");
        if (type == "inlineStr") return Text(cell.SelectSingleNode("m:is", ns), ns);

        XmlNode valueNode = cell.SelectSingleNode("m:v", ns);
        // 엑셀이 아닌 도구로 저장하면 수식만 있고 계산된 값이 없을 수 있다. 빈 칸으로 읽지 않고 알린다.
        if (valueNode == null && cell.SelectSingleNode("m:f", ns) != null)
            throw new InvalidDataException($"'{sheetName}' 시트 {where} 칸의 수식에 계산된 값이 없습니다. 엑셀에서 열어 다시 저장하세요.");
        string value = valueNode?.InnerText ?? string.Empty;
        switch (type)
        {
            case "s":
                return int.TryParse(value, out int index) && index < shared.Count ? shared[index] : string.Empty;
            case "b":
                return value == "1" ? "TRUE" : "FALSE";
            default:
                // 숫자는 엑셀이 1000을 "1000"으로, 소수는 "0.5"로 저장한다. 정수로 떨어지면 정수 모양으로 돌려준다.
                if (type != "str" && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out double number) &&
                    Math.Abs(number - Math.Round(number)) < 1e-9 && Math.Abs(number) < int.MaxValue)
                {
                    return ((long)Math.Round(number)).ToString(CultureInfo.InvariantCulture);
                }
                return value;
        }
    }

    private static List<string> ReadSharedStrings(ZipArchive zip)
    {
        List<string> strings = new List<string>();
        if (zip.GetEntry("xl/sharedStrings.xml") == null) return strings;

        XmlDocument doc = Load(zip, "xl/sharedStrings.xml");
        XmlNamespaceManager ns = Ns(doc);
        foreach (XmlNode item in doc.SelectNodes("//m:si", ns)) strings.Add(Text(item, ns));
        return strings;
    }

    // 서식이 섞인 글자는 <r><t>로 나뉘어 있으므로 모든 <t>를 잇는다. 읽는 법 표기(<rPh>)는 뺀다.
    private static string Text(XmlNode node, XmlNamespaceManager ns)
    {
        if (node == null) return string.Empty;
        System.Text.StringBuilder text = new System.Text.StringBuilder();
        foreach (XmlNode t in node.SelectNodes(".//m:t[not(ancestor::m:rPh)]", ns)) text.Append(t.InnerText);
        return text.ToString();
    }

    private static Dictionary<string, string> ReadWorkbookRels(ZipArchive zip)
    {
        XmlDocument doc = Load(zip, "xl/_rels/workbook.xml.rels");
        XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
        ns.AddNamespace("p", PackageRelNs);

        Dictionary<string, string> targets = new Dictionary<string, string>();
        foreach (XmlElement rel in doc.SelectNodes("//p:Relationship", ns))
        {
            string target = rel.GetAttribute("Target").Replace('\\', '/');
            target = target.StartsWith("/", StringComparison.Ordinal) ? target.Substring(1) : "xl/" + target;
            targets[rel.GetAttribute("Id")] = target;
        }
        return targets;
    }

    // "C12" → 2 (0부터)
    private static int ColumnIndex(string reference)
    {
        int column = 0;
        foreach (char c in reference)
        {
            if (c < 'A' || c > 'Z') break;
            column = column * 26 + (c - 'A' + 1);
        }
        return column - 1;
    }

    private static XmlDocument Load(ZipArchive zip, string entryName)
    {
        ZipArchiveEntry entry = zip.GetEntry(entryName) ?? throw new InvalidDataException($"{entryName}이(가) 없습니다.");
        XmlDocument doc = new XmlDocument();
        using Stream stream = entry.Open();
        doc.Load(stream);
        return doc;
    }

    private static XmlNamespaceManager Ns(XmlDocument doc)
    {
        XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
        ns.AddNamespace("m", MainNs);
        return ns;
    }
}
