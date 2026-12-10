using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Docs/Goals.xlsx(퀘스트·업적 목록의 원본)를 검증해 03.Data/GoalTable.json과 Docs/Goals.md를 만든다.
// 시트 읽기·검증은 GoalSheet, 문서는 GoalSheetMarkdown이 맡고, 여기서는 반영 시점과 파일 쓰기를 맡는다.
// GoalTable.json은 GameAssets에서 참조하므로 같은 경로에 덮어써 GUID를 유지한다.
// 엑셀에서 저장한 뒤 에디터로 돌아올 때, 플레이를 시작할 때, 스크립트를 다시 불러올 때 해시를 비교해 바뀌었으면 변환한다.
// 오류가 있으면 아무것도 쓰지 않고 시트·행 번호와 함께 콘솔에 알린다(이전 목록이 그대로 남는다).
[InitializeOnLoad]
public static class GoalSheetImporter
{
    public const string SourcePath = "Docs/Goals.xlsx";
    public const string JsonPath = "Assets/03.Data/GoalTable.json";
    public const string MarkdownPath = "Docs/Goals.md";
    private const string LogTag = "Goals";

    // 같은 오류를 에디터에 돌아올 때마다 다시 띄우지 않도록, 마지막으로 실패한 파일 해시를 기억한다.
    private static string _failedHash;

    static GoalSheetImporter()
    {
        EditorApplication.focusChanged += focused =>
        {
            if (focused && !EditorApplication.isPlaying) ImportIfChanged();
        };
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) ImportIfChanged();
        };
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) ImportIfChanged();
        };
    }

    [MenuItem("ColorShooter/Import Goals (Goals.xlsx)")]
    private static void ImportMenu()
    {
        if (Import(force: true)) EditorUtility.DisplayDialog("Goals.xlsx", "퀘스트·업적 목록을 반영했습니다.", "확인");
        else EditorUtility.DisplayDialog("Goals.xlsx", "오류가 있어 반영하지 않았습니다. 콘솔을 확인하세요.", "확인");
    }

    public static bool ImportIfChanged() => Import(force: false);

    // 반영했거나 이미 최신이면 true.
    public static bool Import(bool force)
    {
        if (!SheetFiles.ReadSource(SourcePath, LogTag, force, out byte[] bytes)) return false;

        string hash = SheetFiles.Hash(bytes);
        GoalTableData previous = ReadPrevious();
        if (!force && previous != null && previous.SourceHash == hash) return true;
        if (!force && hash == _failedHash) return false;

        Dictionary<string, List<string[]>> sheets;
        try
        {
            using MemoryStream stream = new MemoryStream(bytes);
            sheets = XlsxReader.Read(stream);
        }
        catch (Exception e)
        {
            _failedHash = hash;
            Debug.LogError($"[{LogTag}] {SourcePath}을 열지 못했습니다: {e.Message}");
            return false;
        }

        List<string> errors = new List<string>();
        GoalSheet.Result sheet = GoalSheet.Parse(sheets, previous, errors);
        if (errors.Count > 0)
        {
            _failedHash = hash;
            Debug.LogError($"[{LogTag}] {SourcePath}에 오류가 {errors.Count}개 있어 반영하지 않았습니다.\n- " + string.Join("\n- ", errors));
            return false;
        }

        _failedHash = null;
        GoalTableData table = new GoalTableData { SourceHash = hash };
        table.Goals.AddRange(sheet.Goals.Select(g => g.Row));
        table.Retired.AddRange(sheet.Retired.Select(r => r.retired));

        SheetFiles.WriteText(JsonPath, JsonUtility.ToJson(table, true));
        AssetDatabase.ImportAsset(JsonPath);
        SheetFiles.WriteText(MarkdownPath, GoalSheetMarkdown.Build(sheet));
        GoalCatalog.Reload();

        Debug.Log($"[{LogTag}] {SourcePath} 반영: 퀘스트 {sheet.QuestCount}개, 업적 {sheet.AchievementCount}개");
        return true;
    }

    private static GoalTableData ReadPrevious()
    {
        string path = SheetFiles.FullPath(JsonPath);
        if (!File.Exists(path)) return null;
        try
        {
            return JsonUtility.FromJson<GoalTableData>(File.ReadAllText(path));
        }
        catch (ArgumentException)
        {
            return null;
        }
    }
}
