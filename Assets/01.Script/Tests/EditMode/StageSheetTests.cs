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
    public void 지금_시트는_오류_없이_1번부터_빈틈없이_채우고_나머지는_준비_중이다()
    {
        List<string> errors = new List<string>();
        List<StageSheet.Stage> stages = StageSheetImporter.Build(_bytes, errors, new List<string>(), out _);
        Assert.IsEmpty(errors, string.Join("\n", errors));
        Assert.That(stages.Count, Is.InRange(1, CampaignProgress.TotalStages));
        CollectionAssert.AreEqual(Enumerable.Range(1, stages.Count), stages.Select(s => s.Number));
    }

    [Test]
    public void 시트가_캠페인_칸보다_많으면_막는다()
    {
        Dictionary<string, List<string[]>> sheets = SheetTestData.Copy(XlsxReader.Read(new MemoryStream(_bytes)));
        List<string> errors = new List<string>();
        List<StageSheet.Stage> stages = StageSheet.Parse(sheets, CampaignProgress.TotalStages, errors);
        Assert.IsEmpty(errors, string.Join("\n", errors));

        errors.Clear();
        StageSheet.Parse(sheets, stages.Count - 1, errors);
        Assert.IsTrue(errors.Any(e => e.Contains("캠페인은") && e.Contains("개까지")), "받은 오류:\n- " + string.Join("\n- ", errors));
    }

    [Test]
    public void 보스_번호는_5의_배수이고_끝자리_5는_중간_보스_0은_막_보스다()
    {
        Assert.AreEqual(50, CampaignProgress.TotalStages);
        Assert.AreEqual(5, CampaignProgress.TotalStages / CampaignProgress.StagesPerAct, "막 수");
        int[] mid = { 5, 15, 25, 35, 45 };
        int[] act = { 10, 20, 30, 40, 50 };
        for (int n = 1; n <= CampaignProgress.TotalStages; n++)
        {
            Assert.AreEqual(mid.Contains(n) || act.Contains(n), CampaignProgress.IsBossNumber(n), $"{n}번 보스");
            Assert.AreEqual(mid.Contains(n), CampaignProgress.IsMidBossNumber(n), $"{n}번 중간 보스");
            Assert.AreEqual(act.Contains(n), CampaignProgress.IsActBossNumber(n), $"{n}번 막 보스");
        }
    }

    [Test]
    public void 보스_종류는_중간_보스_다섯과_막_보스_다섯으로_나뉜다()
    {
        BossType[] all = (BossType[])System.Enum.GetValues(typeof(BossType));
        Assert.AreEqual(10, all.Length);
        Assert.AreEqual(5, all.Count(t => t.IsMiddle()));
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

        List<string> errors = new List<string>();
        int sheetCount = StageSheetImporter.Build(_bytes, errors, new List<string>(), out _).Count;
        Assert.IsEmpty(errors, string.Join("\n", errors));

        for (int i = 0; i < campaign.SlotCount; i++)
        {
            StageConfig stage = campaign.GetStage(i);
            if (i >= sheetCount)
            {
                Assert.IsNull(stage, $"캠페인 {i + 1}번 칸은 시트에 없으니 준비 중(빈 칸)이어야 합니다.");
                continue;
            }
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

    // 영웅은 승급 굴림으로만 나온다(GameDesign 6.2). 보급에는 적을 수 있다(지금 시트의 16번 프리즘).
    [Test]
    public void 드롭_목록에_영웅_아이템을_적으면_막는다()
    {
        Dictionary<string, List<string[]>> sheets = SheetTestData.Copy(XlsxReader.Read(new MemoryStream(_bytes)));
        List<string[]> stages = sheets[StageSheet.StageSheetName];
        SheetTestData.Set(stages, SheetTestData.FirstDataRow(stages), "드롭 목록", "스펀지, 프리즘");

        List<string> errors = new List<string>();
        StageSheet.Parse(sheets, CampaignProgress.TotalStages, errors);
        Assert.IsTrue(errors.Any(e => e.Contains("'프리즘'은 영웅 아이템")), "받은 오류:\n- " + string.Join("\n- ", errors));
    }

    // 빈 칸이 기본값(콤보 목표 0 → 셋째 별 공짜 등)으로 조용히 바뀌지 않는다.
    [TestCase(StageSheet.StageSheetName, "콤보 목표")]
    [TestCase(StageSheet.StageSheetName, "번호")]
    [TestCase(StageSheet.WaveSheetName, "수")]
    [TestCase(StageSheet.WaveSheetName, "속도")]
    [TestCase(StageSheet.FormationSheetName, "x")]
    [TestCase(StageSheet.BossSheetName, "껍질")]
    [TestCase(StageSheet.LaserSheetName, "x")]
    public void 필수_칸이_비면_막는다(string sheet, string column)
    {
        Dictionary<string, List<string[]>> sheets = SheetTestData.Copy(XlsxReader.Read(new MemoryStream(_bytes)));
        List<string[]> rows = sheets[sheet];
        SheetTestData.Set(rows, SheetTestData.FirstDataRow(rows), column, "");

        List<string> errors = new List<string>();
        StageSheet.Parse(sheets, CampaignProgress.TotalStages, errors);
        Assert.IsTrue(errors.Any(e => e.Contains($"'{column}': 비었습니다")), "받은 오류:\n- " + string.Join("\n- ", errors));
    }

    [Test]
    public void 프리팹을_찾지_못하면_쓰기_전에_막는다()
    {
        // 이름 표의 프리팹 이름만 잠시 바꿔 본다(프리팹 파일은 건드리지 않는다).
        StageSheetNames.EnemyEntry original = StageSheetNames.Enemies["일반"];
        StageSheetNames.EnemyEntry broken = original;
        broken.Prefab = "없는프리팹";
        StageSheetNames.Enemies["일반"] = broken;
        try
        {
            List<string> errors = new List<string>();
            StageSheetImporter.Build(_bytes, errors, new List<string>(), out _);
            Assert.IsTrue(errors.Any(e => e.Contains("없는프리팹")), "받은 오류:\n- " + string.Join("\n- ", errors));
        }
        finally
        {
            StageSheetNames.Enemies["일반"] = original;
        }
    }
}
