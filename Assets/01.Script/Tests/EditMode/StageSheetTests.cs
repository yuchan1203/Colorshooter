using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 스테이지 데이터(Docs/Stages.xlsx)의 검증과, 스테이지 에셋이 원본과 같은지 본다.
public class StageSheetTests
{
    private byte[] _bytes;

    [OneTimeSetUp]
    public void ReadFile()
    {
        _bytes = File.ReadAllBytes(SheetFiles.FullPath(StageSheetImporter.SourcePath));
    }

    private static string AssetPath(int number) => $"Assets/03.Data/Stages/Stage{number:00}.asset";

    [Test]
    public void 지금_시트는_오류_없이_모든_스테이지를_채운다()
    {
        List<string> errors = new List<string>();
        List<StageSheet.Stage> stages = StageSheetImporter.Build(_bytes, errors, new List<string>(), out _);
        Assert.IsEmpty(errors, string.Join("\n", errors));
        CollectionAssert.AreEqual(Enumerable.Range(1, CampaignProgress.TotalStages), stages.Select(s => s.Number));
    }

    [Test]
    public void 스테이지_에셋은_시트를_다시_변환한_결과와_같다()
    {
        List<string> errors = new List<string>();
        List<StageSheet.Stage> stages = StageSheetImporter.Build(_bytes, errors, new List<string>(), out _);
        Assert.IsEmpty(errors, string.Join("\n", errors));

        List<string> different = new List<string>();
        foreach (StageSheet.Stage stage in stages)
        {
            StageConfig asset = AssetDatabase.LoadAssetAtPath<StageConfig>(AssetPath(stage.Number));
            Assert.IsNotNull(asset, $"{AssetPath(stage.Number)}이 없습니다.");

            // 사본에 시트를 반영해 보고 비교한다. 에셋 자체는 바꾸지 않는다.
            StageConfig rebuilt = ScriptableObject.CreateInstance<StageConfig>();
            try
            {
                EditorUtility.CopySerialized(asset, rebuilt);
                StageSheetImporter.Apply(rebuilt, stage);
                if (EditorJsonUtility.ToJson(asset) != EditorJsonUtility.ToJson(rebuilt)) different.Add(asset.name);
            }
            finally
            {
                Object.DestroyImmediate(rebuilt);
            }
        }

        Assert.IsEmpty(different,
            "Stages.xlsx와 다른 스테이지 에셋: " + string.Join(", ", different) + ". 메뉴 ColorShooter/Import Stages로 다시 변환하세요.");
    }

    [Test]
    public void 캠페인의_모든_칸은_같은_번호의_스테이지_에셋을_가리킨다()
    {
        string[] guids = AssetDatabase.FindAssets("t:CampaignConfig");
        Assert.AreEqual(1, guids.Length, "CampaignConfig는 하나만 둔다.");
        CampaignConfig campaign = AssetDatabase.LoadAssetAtPath<CampaignConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));

        for (int i = 0; i < campaign.SlotCount; i++)
        {
            StageConfig stage = campaign.GetStage(i);
            Assert.IsNotNull(stage, $"캠페인 {i + 1}번 칸이 비어 있습니다.");
            Assert.AreEqual(AssetPath(i + 1), AssetDatabase.GetAssetPath(stage), $"캠페인 {i + 1}번 칸");
        }
    }

    [Test]
    public void 없는_적_이름은_막는다()
    {
        Dictionary<string, List<string[]>> sheets = SheetTestData.Copy(XlsxReader.Read(new MemoryStream(_bytes)));
        List<string[]> waves = sheets[StageSheet.WaveSheetName];
        SheetTestData.Set(waves, SheetTestData.FirstDataRow(waves), "적", "없는적");

        List<string> errors = new List<string>();
        StageSheet.Parse(sheets, CampaignProgress.TotalStages, errors);
        Assert.IsTrue(errors.Any(e => e.Contains("없는적")), "받은 오류:\n- " + string.Join("\n- ", errors));
    }
}
