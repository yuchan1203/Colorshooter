using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

// 탭으로 나눈 표 파일(.tsv)을 시트로 읽고 쓴다. 파일 하나가 시트 하나이고 파일 이름이 시트 이름이다(GameDesign 5.4 「표 파일 형식」).
// 줄 하나가 행 하나이고 첫 줄은 머리글이다. 빈 줄도 행으로 세어(빈 행) 오류 메시지의 행 번호가 파일의 줄 번호와 같게 한다.
// 칸 안에는 탭·줄바꿈을 쓰지 않으므로 따옴표 규칙이 없다. 스테이지·목표 시트 변환이 같은 모양(시트 이름 → 행 목록)으로 받는다.
public static class TextSheets
{
    public const string Extension = ".tsv";

    // 폴더 안의 모든 표 파일을 읽는다(파일 이름 순). 시트 이름 → 행 목록.
    public static Dictionary<string, List<string[]>> Read(string folder)
    {
        Dictionary<string, string> files = new Dictionary<string, string>();
        foreach (string path in Directory.GetFiles(folder, "*" + Extension).OrderBy(p => p, StringComparer.Ordinal))
            files[Path.GetFileNameWithoutExtension(path)] = ReadText(path);
        return Parse(files);
    }

    // 파일 하나의 글. 줄 끝은 LF로 맞춘다(Git이 CRLF로 바꿔도 같은 내용으로 본다). 다른 프로그램이 열고 있어도 읽는다.
    public static string ReadText(string path)
    {
        using FileStream stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using StreamReader reader = new StreamReader(stream, new UTF8Encoding(false), true);
        return reader.ReadToEnd().Replace("\r\n", "\n");
    }

    public static Dictionary<string, List<string[]>> Parse(IReadOnlyDictionary<string, string> files)
    {
        Dictionary<string, List<string[]>> sheets = new Dictionary<string, List<string[]>>();
        foreach (KeyValuePair<string, string> file in files) sheets[file.Key] = ParseRows(file.Value);
        return sheets;
    }

    public static List<string[]> ParseRows(string text)
    {
        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        int count = lines.Length;
        if (count > 0 && lines[count - 1].Length == 0) count--;   // 파일 끝 줄바꿈 뒤의 빈 조각
        List<string[]> rows = new List<string[]>(count);
        for (int i = 0; i < count; i++) rows.Add(lines[i].Length == 0 ? Array.Empty<string>() : lines[i].Split('\t'));
        return rows;
    }

    // 행 목록을 파일 글로 만든다. 줄 끝의 빈 칸은 떼고, 마지막에 줄바꿈 하나를 둔다. 칸 안의 탭·줄바꿈은 허용하지 않는다.
    public static string Write(IEnumerable<string[]> rows)
    {
        StringBuilder sb = new StringBuilder();
        foreach (string[] row in rows)
        {
            int last = row.Length - 1;
            while (last >= 0 && string.IsNullOrEmpty(row[last])) last--;
            for (int i = 0; i <= last; i++)
            {
                string cell = row[i] ?? string.Empty;
                if (cell.IndexOfAny(new[] { '\t', '\n', '\r' }) >= 0) throw new InvalidDataException($"칸에 탭이나 줄바꿈이 있습니다: {cell}");
                if (i > 0) sb.Append('\t');
                sb.Append(cell);
            }
            sb.Append('\n');
        }
        return sb.ToString();
    }
}
