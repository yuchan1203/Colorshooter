using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Docs/Data/Stages/의 표 파일(스테이지 데이터의 원본)을 검증해 스테이지 에셋(03.Data/Stages/StageNN)과 Docs/Stages.md를 만든다.
// 파일을 고친 뒤 에디터로 돌아올 때, 플레이를 시작할 때, 스크립트를 다시 불러올 때 폴더 해시를 비교해 바뀌었으면 변환한다(SheetSource).
// 오류가 있으면 아무것도 쓰지 않고 시트·행 번호와 함께 콘솔에 알린다. 에셋은 지우지 않고 제자리에서 고쳐 GUID를 지킨다.
[InitializeOnLoad]
public static class StageSheetImporter
{
    public const string SourcePath = "Docs/Data/Stages";
    public const string MarkdownPath = "Docs/Stages.md";
    public const string StageDir = "Assets/03.Data/Stages";
    public const string CampaignPath = "Assets/03.Data/CampaignConfig.asset";
    public const string PrefabDir = "Assets/02.Prefab";
    private const string LogTag = "Stages";

    private static readonly SheetSource Source = new SheetSource(SourcePath, LogTag, ImportIfChanged);

    // [InitializeOnLoad]가 정적 생성자를 부를 때 Source가 만들어져 반영 시점 훅이 걸린다.
    static StageSheetImporter() { }

    [MenuItem("ColorShooter/Import Stages")]
    private static void ImportMenu() => Source.ShowResult(Import(force: true), "스테이지를 반영했습니다. 경고는 콘솔과 Docs/Stages.md에 있습니다.");

    public static bool ImportIfChanged() => Import(force: false);

    // 반영했거나 이미 최신이면 true.
    public static bool Import(bool force)
    {
        if (!Source.Read(force, out Dictionary<string, List<string[]>> sheets, out string hash)) return false;

        CampaignConfig campaign = AssetDatabase.LoadAssetAtPath<CampaignConfig>(CampaignPath);
        if (campaign == null)
        {
            Debug.LogError($"[Stages] {CampaignPath}이 없습니다.");
            return false;
        }
        if (!force && campaign.SourceHash == hash) return true;

        List<string> errors = new List<string>();
        List<string> warnings = new List<string>();
        List<StageSheet.Stage> stages = Build(sheets, errors, warnings, out Dictionary<int, StageSheetCheck.Estimate> estimates);
        if (errors.Count > 0)
        {
            Source.Fail(hash, $"{SourcePath}에 오류가 {errors.Count}개 있어 반영하지 않았습니다.\n- " + string.Join("\n- ", errors));
            return false;
        }

        // 난이도 어림은 보고일 뿐이지만 가중치 표가 틀리면 보고를 만들 수 없어 오류로 멈춘다.
        Dictionary<string, float> weights = StageDifficulty.ReadWeights(sheets, errors);
        if (errors.Count > 0)
        {
            Source.Fail(hash, $"{SourcePath}에 오류가 {errors.Count}개 있어 반영하지 않았습니다.\n- " + string.Join("\n- ", errors));
            return false;
        }
        Dictionary<int, StageDifficulty.Result> difficulty = StageDifficulty.Run(stages, weights);

        Source.Succeed();
        WriteAssets(campaign, stages, hash);
        SheetFiles.WriteText(MarkdownPath, StageSheetMarkdown.Build(stages, estimates, difficulty));
        Debug.Log($"[Stages] {SourcePath} 반영: 스테이지 {stages.Count}개" + (warnings.Count > 0 ? $", 경고 {warnings.Count}개\n- " + string.Join("\n- ", warnings) : ""));
        return true;
    }

    // 시트를 읽고 검증한다. 오류가 있어도 읽은 만큼 돌려준다(시험용).
    public static List<StageSheet.Stage> Build(Dictionary<string, List<string[]>> sheets, List<string> errors, List<string> warnings, out Dictionary<int, StageSheetCheck.Estimate> estimates)
    {
        estimates = new Dictionary<int, StageSheetCheck.Estimate>();
        List<StageSheet.Stage> stages = StageSheet.Parse(sheets, CampaignProgress.TotalStages, errors);
        if (errors.Count == 0) CheckPrefabs(stages, errors);
        if (errors.Count == 0) estimates = StageSheetCheck.Run(stages, errors, warnings);
        return stages;
    }

    // 쓰기 전에 시트가 쓰는 적의 프리팹이 모두 있는지 본다(프리팹 이름을 바꾸면 빈 참조가 저장되지 않게).
    private static void CheckPrefabs(List<StageSheet.Stage> stages, List<string> errors)
    {
        HashSet<string> used = new HashSet<string>();
        foreach (StageSheet.Stage stage in stages)
        {
            foreach (StageSheet.Wave wave in stage.Waves) used.Add(wave.Enemy);
            if (stage.Boss != null) used.UnionWith(stage.Boss.Minions);
        }
        foreach (string enemy in used)
        {
            string path = PrefabPath(StageSheetNames.Enemies[enemy].Prefab);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) errors.Add($"적 '{enemy}'의 프리팹 {path}이 없습니다(StageSheetNames.Prefabs).");
        }
    }

    public static string PrefabPath(string name) => $"{PrefabDir}/{name}.prefab";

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

        // 시트에 없는 번호는 준비 중이다. 에셋 파일은 지우지 않고 칸만 비운다.
        for (int i = stages.Count; i < slots.arraySize; i++) slots.GetArrayElementAtIndex(i).objectReferenceValue = null;

        so.FindProperty("_sourceHash").stringValue = hash;
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(campaign);   // 칸 수만 늘었을 때(OnValidate가 메모리에서 먼저 늘린 경우)도 파일에 남긴다
        AssetDatabase.SaveAssets();
    }

    private static bool IsNumberedName(string path)
    {
        string name = Path.GetFileNameWithoutExtension(path);
        // 두 자리 이상의 숫자(Stage01 ~ Stage100…)면 번호 이름이다.
        if (name.Length < 7 || !name.StartsWith("Stage", StringComparison.Ordinal)) return false;
        for (int i = 5; i < name.Length; i++)
        {
            if (!char.IsDigit(name[i])) return false;
        }
        return true;
    }

    public static void Apply(StageConfig asset, StageSheet.Stage stage)
    {
        asset.StageName = stage.Name;
        asset.Kind = stage.Kind;
        asset.HitMode = stage.Mode;
        asset.IntroElements = stage.Intro.ToArray();
        asset.ComboGoal = stage.ComboGoal;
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
            Type = stage.Boss.Type,
            ShellColors = stage.Boss.ShellColors.ToArray(),
            Shot = stage.Boss.Shot,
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
            InnerColors = wave.Inner.ToArray(),
            StartWithPrevious = wave.Together,
        };
    }

    private static GameObject LoadPrefab(string name)
    {
        // 있는지는 Build(CheckPrefabs)에서 이미 확인했다.
        return AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(name));
    }
}
