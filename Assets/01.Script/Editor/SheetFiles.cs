using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

// 표 파일 변환(StageSheetImporter, GoalSheetImporter)이 함께 쓰는 파일 도구: 원본 폴더 읽기, 해시, 만든 파일 쓰기.
public static class SheetFiles
{
    // 프로젝트 기준 경로(Docs/…, Assets/…)를 전체 경로로 바꾼다.
    public static string FullPath(string projectPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", projectPath));

    // 원본 폴더의 표 파일(.tsv)을 모두 읽는다(파일 이름 → 글, 이름 순). 다른 프로그램이 열고 있어도 읽는다. tag는 로그 머리말이다.
    public static bool ReadFolder(string projectPath, string tag, bool force, out Dictionary<string, string> files)
    {
        files = null;
        string full = FullPath(projectPath);
        if (!Directory.Exists(full))
        {
            if (force) Debug.LogError($"[{tag}] {projectPath} 폴더가 없습니다.");
            return false;
        }
        try
        {
            files = new Dictionary<string, string>();
            foreach (string path in Directory.GetFiles(full, "*" + TextSheets.Extension).OrderBy(p => p, System.StringComparer.Ordinal))
                files[Path.GetFileNameWithoutExtension(path)] = TextSheets.ReadText(path);
            return true;
        }
        catch (IOException e)
        {
            // 저장하는 도중일 수 있다. 다음에 에디터로 돌아올 때 다시 시도한다.
            Debug.LogWarning($"[{tag}] {projectPath}을 읽지 못했습니다: {e.Message}");
            return false;
        }
    }

    // 폴더 전체의 해시: 파일 이름과 글(줄 끝은 LF로 맞춘 뒤)을 이름 순으로 이어 해시한다.
    public static string Hash(IReadOnlyDictionary<string, string> files)
    {
        StringBuilder sb = new StringBuilder();
        foreach (KeyValuePair<string, string> file in files.OrderBy(f => f.Key, System.StringComparer.Ordinal))
            sb.Append(file.Key).Append('\n').Append(file.Value).Append('\0');
        return Hash(Encoding.UTF8.GetBytes(sb.ToString()));
    }

    // 원본이 바뀌었는지 볼 때 쓴다. 만든 파일(에셋·JSON)에 넣어 두고 다음 반영 때 비교한다.
    public static string Hash(byte[] bytes)
    {
        using SHA256 sha = SHA256.Create();
        return string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
    }

    // 줄바꿈을 LF로 맞춰 BOM 없는 UTF-8로 쓴다. 줄바꿈만 다르고 내용이 같으면 쓰지 않아 Git에 변경으로 잡히지 않게 한다.
    public static void WriteText(string projectPath, string text)
    {
        string full = FullPath(projectPath);
        string normalized = text.Replace("\r\n", "\n");
        if (File.Exists(full) && File.ReadAllText(full, Encoding.UTF8).Replace("\r\n", "\n") == normalized) return;
        Directory.CreateDirectory(Path.GetDirectoryName(full));
        File.WriteAllText(full, normalized, new UTF8Encoding(false));
    }
}
