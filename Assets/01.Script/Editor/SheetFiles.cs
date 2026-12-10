using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

// 엑셀 시트 변환(StageSheetImporter, GoalSheetImporter)이 함께 쓰는 파일 도구: 원본 읽기, 해시, 만든 파일 쓰기.
public static class SheetFiles
{
    // 프로젝트 기준 경로(Docs/…, Assets/…)를 전체 경로로 바꾼다.
    public static string FullPath(string projectPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", projectPath));

    // 원본 엑셀을 통째로 읽는다. 엑셀이 파일을 연 채여도 읽을 수 있게 공유 모드로 연다. tag는 로그 머리말이다.
    public static bool ReadSource(string projectPath, string tag, bool force, out byte[] bytes)
    {
        bytes = null;
        string full = FullPath(projectPath);
        if (!File.Exists(full))
        {
            if (force) Debug.LogError($"[{tag}] {projectPath}이 없습니다.");
            return false;
        }
        try
        {
            using FileStream stream = new FileStream(full, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using MemoryStream copy = new MemoryStream();
            stream.CopyTo(copy);
            bytes = copy.ToArray();
            return true;
        }
        catch (IOException e)
        {
            // 엑셀이 저장하는 도중일 수 있다. 다음에 에디터로 돌아올 때 다시 시도한다.
            Debug.LogWarning($"[{tag}] {projectPath}을 읽지 못했습니다: {e.Message}");
            return false;
        }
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
