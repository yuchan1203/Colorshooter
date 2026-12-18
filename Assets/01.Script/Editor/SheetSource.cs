using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// 표 파일 폴더 하나의 반영 시점과 실패 기억. 두 시트 변환(StageSheetImporter, GoalSheetImporter)이 하나씩 둔다.
// 파일을 고친 뒤 에디터로 돌아올 때, 플레이를 시작할 때, 스크립트를 다시 불러올 때 importIfChanged를 부른다.
public sealed class SheetSource
{
    public readonly string Path;
    private readonly string _tag;

    // 같은 오류를 에디터에 돌아올 때마다 다시 띄우지 않도록, 마지막으로 실패한 파일 해시를 기억한다.
    private string _failedHash;

    public SheetSource(string path, string tag, Func<bool> importIfChanged)
    {
        Path = path;
        _tag = tag;
        EditorApplication.focusChanged += focused =>
        {
            if (focused && !EditorApplication.isPlaying) importIfChanged();
        };
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) importIfChanged();
        };
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode) importIfChanged();
        };
    }

    // 원본 폴더를 읽어 시트(시트 이름 → 행 목록)와 해시를 구한다. 강제가 아니고 지난번에 실패한 그 내용이면 false(다시 알리지 않는다).
    public bool Read(bool force, out Dictionary<string, List<string[]>> sheets, out string hash)
    {
        sheets = null;
        hash = null;
        if (!SheetFiles.ReadFolder(Path, _tag, force, out Dictionary<string, string> files)) return false;
        hash = SheetFiles.Hash(files);
        sheets = TextSheets.Parse(files);
        return force || hash != _failedHash;
    }

    public void Fail(string hash, string message)
    {
        _failedHash = hash;
        Debug.LogError($"[{_tag}] {message}");
    }

    public void Succeed() => _failedHash = null;

    // 메뉴로 강제 반영한 결과를 대화상자로 알린다.
    public void ShowResult(bool ok, string okMessage)
    {
        string title = System.IO.Path.GetFileName(Path.TrimEnd('/'));
        if (ok) EditorUtility.DisplayDialog(title, okMessage, "확인");
        else EditorUtility.DisplayDialog(title, "오류가 있어 반영하지 않았습니다. 콘솔을 확인하세요.", "확인");
    }
}
