using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

// Docs/Stages.xlsx(스테이지 데이터의 원본)를 검증해 스테이지 에셋(04.Data/Stages/StageNN)과 Docs/Stages.md를 만든다.
// 엑셀에서 저장한 뒤 에디터로 돌아올 때, 플레이를 시작할 때, 스크립트를 다시 불러올 때 해시를 비교해 바뀌었으면 변환한다.
// 오류가 있으면 아무것도 쓰지 않고 시트·행 번호와 함께 콘솔에 알린다. 에셋은 지우지 않고 제자리에서 고쳐 GUID를 지킨다.
[InitializeOnLoad]
public static class StageSheetImporter
{
    public const string SourcePath = "Docs/Stages.xlsx";
    public const string MarkdownPath = "Docs/Stages.md";
    public const string StageDir = "Assets/04.Data/Stages";
    public const string CampaignPath = "Assets/04.Data/CampaignConfig.asset";
    public const string PrefabDir = "Assets/03.Prefabs";

    private static string _failedHash;

    static StageSheetImporter()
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

    [MenuItem("ColorShooter/Import Stages (Stages.xlsx)")]
    private static void ImportMenu()
    {
        if (Import(force: true)) EditorUtility.DisplayDialog("Stages.xlsx", "스테이지를 반영했습니다. 경고는 콘솔과 Docs/Stages.md에 있습니다.", "확인");
        else EditorUtility.DisplayDialog("Stages.xlsx", "오류가 있어 반영하지 않았습니다. 콘솔을 확인하세요.", "확인");
    }

    public static bool ImportIfChanged() => Import(force: false);

    // 반영했거나 이미 최신이면 true.
    public static bool Import(bool force)
    {
        if (!ReadSource(force, out byte[] bytes)) return false;

        string hash = Hash(bytes);
        CampaignConfig campaign = AssetDatabase.LoadAssetAtPath<CampaignConfig>(CampaignPath);
        if (campaign == null)
        {
            Debug.LogError($"[Stages] {CampaignPath}이 없습니다.");
            return false;
        }
        if (!force && campaign.SourceHash == hash) return true;
        if (!force && hash == _failedHash) return false;

        List<string> errors = new List<string>();
        List<string> warnings = new List<string>();
        List<StageSheet.Stage> stages = Build(bytes, errors, warnings, out Dictionary<int, StageSheetCheck.Estimate> estimates);
        if (errors.Count > 0)
        {
            _failedHash = hash;
            Debug.LogError($"[Stages] {SourcePath}에 오류가 {errors.Count}개 있어 반영하지 않았습니다.\n- " + string.Join("\n- ", errors));
            return false;
        }

        _failedHash = null;
        WriteAssets(campaign, stages, hash);
        WriteText(MarkdownPath, StageSheetMarkdown.Build(stages, estimates));
        Debug.Log($"[Stages] {SourcePath} 반영: 스테이지 {stages.Count}개" + (warnings.Count > 0 ? $", 경고 {warnings.Count}개\n- " + string.Join("\n- ", warnings) : ""));
        return true;
    }

    // 시트를 읽고 검증한다. 오류가 있어도 읽은 만큼 돌려준다(시험용).
    public static List<StageSheet.Stage> Build(byte[] bytes, List<string> errors, List<string> warnings, out Dictionary<int, StageSheetCheck.Estimate> estimates)
    {
        estimates = new Dictionary<int, StageSheetCheck.Estimate>();
        Dictionary<string, List<string[]>> sheets;
        try
        {
            using MemoryStream stream = new MemoryStream(bytes);
            sheets = XlsxReader.Read(stream);
        }
        catch (Exception e)
        {
            errors.Add($"{SourcePath}을 열지 못했습니다: {e.Message}");
            return new List<StageSheet.Stage>();
        }

        List<StageSheet.Stage> stages = StageSheet.Parse(sheets, CampaignProgress.TotalStages, errors);
        if (errors.Count == 0) estimates = StageSheetCheck.Run(stages, errors, warnings);
        return stages;
    }

    public static bool ReadSource(bool force, out byte[] bytes)
    {
        bytes = null;
        string full = FullPath(SourcePath);
        if (!File.Exists(full))
        {
            if (force) Debug.LogError($"[Stages] {SourcePath}이 없습니다.");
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
            Debug.LogWarning($"[Stages] {SourcePath}을 읽지 못했습니다: {e.Message}");
            return false;
        }
    }

    // 스테이지 n은 StageNN.asset 한 곳에 둔다. 처음에는 캠페인 슬롯의 옛 에셋 이름을 바꿔 GUID를 이어 간다.
    private static void WriteAssets(CampaignConfig campaign, List<StageSheet.Stage> stages, string hash)
    {
        SerializedObject so = new SerializedObject(campaign);
        SerializedProperty slots = so.FindProperty("_stages");
        slots.arraySize = CampaignProgress.TotalStages;

        foreach (StageSheet.Stage stage in stages)
        {
            string path = $"{StageDir}/Stage{stage.Number:00}.asset";
            StageConfig asset = AssetDatabase.LoadAssetAtPath<StageConfig>(path);
            if (asset == null)
            {
                StageConfig old = slots.GetArrayElementAtIndex(stage.Number - 1).objectReferenceValue as StageConfig;
                string oldPath = old != null ? AssetDatabase.GetAssetPath(old) : null;
                if (!string.IsNullOrEmpty(oldPath) && oldPath.StartsWith(StageDir + "/", StringComparison.Ordinal) && !IsNumberedName(oldPath))
                {
                    string message = AssetDatabase.RenameAsset(oldPath, $"Stage{stage.Number:00}");
                    if (!string.IsNullOrEmpty(message)) Debug.LogWarning($"[Stages] {oldPath} 이름을 바꾸지 못했습니다: {message}");
                    asset = AssetDatabase.LoadAssetAtPath<StageConfig>(path);
                }
            }
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<StageConfig>();
                AssetDatabase.CreateAsset(asset, path);
            }

            Apply(asset, stage);
            EditorUtility.SetDirty(asset);
            slots.GetArrayElementAtIndex(stage.Number - 1).objectReferenceValue = asset;
        }

        so.FindProperty("_sourceHash").stringValue = hash;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
    }

    private static bool IsNumberedName(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        return name.Length == 7 && name.StartsWith("Stage", StringComparison.Ordinal) && char.IsDigit(name[5]) && char.IsDigit(name[6]);
    }

    public static void Apply(StageConfig asset, StageSheet.Stage stage)
    {
        asset.StageName = stage.Name;
        asset.Kind = stage.Kind;
        asset.HitMode = stage.Mode;
        asset.IntroElements = stage.Intro.ToArray();
        asset.ComboGoal = stage.ComboGoal;
        asset.ItemDropChance = stage.DropChance;
        asset.ItemPool = stage.Pool.ToArray();
        asset.Lasers = stage.Lasers.ToArray();
        asset.Waves = stage.Waves.Select(ToWave).ToArray();
        asset.HasBoss = stage.Boss != null;
        asset.BossName = stage.Boss?.Name ?? string.Empty;
        asset.Boss = stage.Boss == null ? new BossSettings() : new BossSettings
        {
            Shells = stage.Boss.Shells,
            Regen = stage.Boss.Regen,
            FireInterval = stage.Boss.FireInterval,
            SummonInterval = stage.Boss.SummonInterval,
            MaxMinions = stage.Boss.MaxMinions,
            Minions = stage.Boss.Minions.Select(m => LoadPrefab(StageSheetNames.Enemies[m].Prefab)).ToArray(),
            Scale = stage.Boss.Scale,
        };
    }

    private static WaveData ToWave(StageSheet.Wave wave)
    {
        StageSheetNames.EnemyEntry enemy = StageSheetNames.Enemies[wave.Enemy];
        return new WaveData
        {
            Hint = wave.Hint,
            Kind = enemy.Kind,
            Colors = wave.Colors.ToArray(),
            Formations = wave.Formations.Select(f => new FormationData
            {
                Name = f.Name,
                Slots = f.Slots.Select(s => new FormationSlot { X = s.X, Y = s.Y, Color = s.Color }).ToArray()
            }).ToArray(),
            MirrorRandomly = wave.Mirror,
            Count = wave.Count,
            Interval = wave.Interval,
            SpeedMultiplier = wave.Speed,
            DelayAfter = wave.Delay,
            PrefabOverride = enemy.Override ? LoadPrefab(enemy.Prefab) : null,
            SupplyItems = wave.Supply.ToArray(),
            StartWithPrevious = wave.Together,
        };
    }

    private static GameObject LoadPrefab(string name)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabDir}/{name}.prefab");
        if (prefab == null) Debug.LogError($"[Stages] 프리팹 {PrefabDir}/{name}.prefab이 없습니다.");
        return prefab;
    }

    private static string Hash(byte[] bytes)
    {
        using SHA256 sha = SHA256.Create();
        return string.Concat(sha.ComputeHash(bytes).Select(b => b.ToString("x2", CultureInfo.InvariantCulture)));
    }

    private static string FullPath(string projectPath) => Path.GetFullPath(Path.Combine(Application.dataPath, "..", projectPath));

    private static void WriteText(string projectPath, string text)
    {
        string full = FullPath(projectPath);
        if (File.Exists(full) && File.ReadAllText(full, Encoding.UTF8) == text) return;
        File.WriteAllText(full, text, new UTF8Encoding(false));
    }
}
