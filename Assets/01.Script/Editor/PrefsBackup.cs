#if UNITY_EDITOR_WIN
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using UnityEditor;
using UnityEngine;

// 에디터 저장(PlayerPrefs, 윈도 레지스트리)의 ColorShooter.* 값을 파일로 백업·복원·비교한다. 저장을 바꾸는 시험 전후에 쓴다.
//   PrefsBackup.Backup() → 시험 → PrefsBackup.Restore() (복원 뒤 비교 결과를 함께 돌려주고, 같으면 백업 파일을 지운다)
// 레지스트리는 유니티 안에서 읽는다. 데스크톱 앱이 띄운 reg.exe는 HKCU의 사본을 봐서 실제 저장을 읽지도 되돌리지도 못한다.
// 레지스트리 형식: 이름 끝에 유니티가 붙인 해시(_h숫자), 정수는 4바이트 DWORD(int), 실수는 8바이트 DWORD(double 비트라
// .NET이 long으로 돌려준다), 문자열은 끝에 0이 붙은 UTF-8 바이너리.
public static class PrefsBackup
{
    public const string DefaultPath = "Library/ColorShooter.PrefsBackup.tsv";
    private const string Prefix = "ColorShooter.";

    private static string RegistryPath => $@"Software\Unity\UnityEditor\{PlayerSettings.companyName}\{PlayerSettings.productName}";

    // 이미 백업 파일이 있으면 덮어쓰지 않는다(복원하지 않은 백업을 시험 값으로 덮지 않게). 새로 받으려면 overwrite.
    public static string Backup(string path = DefaultPath, bool overwrite = false)
    {
        if (File.Exists(path) && !overwrite)
            return $"실패: {path}가 이미 있습니다. 복원하지 않은 백업일 수 있습니다. 새로 받으려면 overwrite: true.";

        List<Entry> entries = ReadRegistry();
        File.WriteAllLines(path, entries.Select(e => e.ToLine()), new UTF8Encoding(false));
        return $"백업 {entries.Count}개 → {path}";
    }

    // 지금 있는 ColorShooter.* 키를 모두 지우고 백업 값을 넣은 뒤 비교 결과를 돌려준다. 플레이 모드가 아닐 때만 한다.
    public static string Restore(string path = DefaultPath)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return "실패: 플레이 모드를 끈 뒤 복원합니다.";
        if (!File.Exists(path)) return $"실패: {path}가 없습니다.";

        List<Entry> backup = ReadFile(path);
        foreach (Entry entry in ReadRegistry()) PlayerPrefs.DeleteKey(entry.Key);
        foreach (Entry entry in backup)
        {
            switch (entry.Kind)
            {
                case Kind.Int: PlayerPrefs.SetInt(entry.Key, int.Parse(entry.Value, CultureInfo.InvariantCulture)); break;
                case Kind.Float: PlayerPrefs.SetFloat(entry.Key, float.Parse(entry.Value, CultureInfo.InvariantCulture)); break;
                case Kind.String: PlayerPrefs.SetString(entry.Key, Encoding.UTF8.GetString(Convert.FromBase64String(entry.Value))); break;
            }
        }
        PlayerPrefs.Save();

        // 같게 되돌렸으면 백업 파일을 지운다. 파일이 남아 있다는 것은 아직 복원하지 않았거나 복원이 어긋났다는 뜻이다.
        string result = Compare(path);
        bool same = result.StartsWith("같음", StringComparison.Ordinal);
        if (same) File.Delete(path);
        return $"복원 {backup.Count}개, {result}" + (same ? ", 백업 파일 지움" : ", 백업 파일 남김");
    }

    // "같음 (n개)" 또는 "다름: ..."(백업에만 있는 줄은 -, 지금에만 있는 줄은 +).
    public static string Compare(string path = DefaultPath)
    {
        if (!File.Exists(path)) return $"실패: {path}가 없습니다.";

        HashSet<string> want = new HashSet<string>(ReadFile(path).Select(e => e.ToLine()));
        HashSet<string> have = new HashSet<string>(ReadRegistry().Select(e => e.ToLine()));
        List<string> diff = want.Except(have).Select(l => "- " + l)
            .Concat(have.Except(want).Select(l => "+ " + l)).OrderBy(l => l.Substring(2)).ToList();
        return diff.Count == 0
            ? $"같음 ({have.Count}개)"
            : $"다름 ({diff.Count}줄):\n" + string.Join("\n", diff.Take(20));
    }

    private enum Kind { Int, Float, String }

    private readonly struct Entry
    {
        public readonly string Key;
        public readonly Kind Kind;
        public readonly string Value;   // 정수·실수는 InvariantCulture 문자열, 문자열은 UTF-8의 Base64

        public Entry(string key, Kind kind, string value)
        {
            Key = key;
            Kind = kind;
            Value = value;
        }

        public string ToLine() => $"{Key}\t{Kind}\t{Value}";
    }

    private static List<Entry> ReadRegistry()
    {
        List<Entry> entries = new List<Entry>();
        using RegistryKey key = Registry.CurrentUser.OpenSubKey(RegistryPath);
        if (key == null) return entries;

        foreach (string name in key.GetValueNames())
        {
            if (!name.StartsWith(Prefix, StringComparison.Ordinal)) continue;

            string prefKey = Regex.Replace(name, @"_h\d+$", string.Empty);
            switch (key.GetValue(name))
            {
                case int i:
                    entries.Add(new Entry(prefKey, Kind.Int, i.ToString(CultureInfo.InvariantCulture)));
                    break;
                case long bits:
                    float f = (float)BitConverter.Int64BitsToDouble(bits);
                    entries.Add(new Entry(prefKey, Kind.Float, f.ToString("R", CultureInfo.InvariantCulture)));
                    break;
                case byte[] bytes:
                    int length = bytes.Length > 0 && bytes[bytes.Length - 1] == 0 ? bytes.Length - 1 : bytes.Length;
                    entries.Add(new Entry(prefKey, Kind.String, Convert.ToBase64String(bytes, 0, length)));
                    break;
                default:
                    Debug.LogWarning($"[PrefsBackup] 알 수 없는 형식이라 건너뜁니다: {name} ({key.GetValueKind(name)})");
                    break;
            }
        }
        entries.Sort((a, b) => string.CompareOrdinal(a.Key, b.Key));
        return entries;
    }

    private static List<Entry> ReadFile(string path)
    {
        List<Entry> entries = new List<Entry>();
        foreach (string line in File.ReadAllLines(path))
        {
            if (line.Length == 0) continue;
            string[] parts = line.Split('\t');
            entries.Add(new Entry(parts[0], (Kind)Enum.Parse(typeof(Kind), parts[1]), parts[2]));
        }
        return entries;
    }
}
#endif
