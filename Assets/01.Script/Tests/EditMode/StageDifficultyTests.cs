using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 스테이지 난이도 어림(GameDesign 5.4.1)의 가중치 표 검증과 계산을 본다. 어림 값 자체가 아니라 계산이 말이 되는 방향으로 움직이는지를 본다.
public class StageDifficultyTests
{
    private Dictionary<string, List<string[]>> _sheets;
    private Dictionary<string, float> _weights;

    [OneTimeSetUp]
    public void ReadFile()
    {
        _sheets = SheetTestData.Read(StageSheetImporter.SourcePath);
        _weights = StageDifficulty.ReadWeights(SheetTestData.Copy(_sheets), new List<string>());
    }

    private static StageSheet.Stage Stage(int number, int count, float interval, string enemy = "일반")
    {
        StageSheet.Wave wave = new StageSheet.Wave { Order = 1, Enemy = enemy, Count = count, Interval = interval, Speed = 1f, Delay = 2f };
        wave.Colors.Add(ColorType.Red);
        StageSheet.Stage stage = new StageSheet.Stage { Number = number, Name = "시험" };
        stage.Waves.Add(wave);
        return stage;
    }

    [Test]
    public void 가중치_표는_보스를_뺀_모든_적을_덮는다()
    {
        List<string> errors = new List<string>();
        Dictionary<string, float> weights = StageDifficulty.ReadWeights(SheetTestData.Copy(_sheets), errors);
        Assert.IsEmpty(errors, string.Join("\n", errors));
        CollectionAssert.AreEquivalent(GameNames.Enemies.Keys.Where(n => n != StageSheetNames.Boss), weights.Keys);
        Assert.AreEqual(1f, weights["일반"], "일반 슬라임이 기준(1)이다");
    }

    [Test]
    public void 가중치가_없거나_0이하이면_오류다()
    {
        Dictionary<string, List<string[]>> sheets = SheetTestData.Copy(_sheets);
        List<string[]> rows = sheets[StageDifficulty.SheetName];
        string[] row = SheetTestData.FirstDataRow(rows);
        SheetTestData.Set(rows, row, "가중치", "0");
        List<string> errors = new List<string>();
        StageDifficulty.ReadWeights(sheets, errors);
        Assert.IsNotEmpty(errors);

        sheets = SheetTestData.Copy(_sheets);
        sheets[StageDifficulty.SheetName].RemoveAt(1);
        errors = new List<string>();
        StageDifficulty.ReadWeights(sheets, errors);
        Assert.IsNotEmpty(errors, "적 하나의 줄이 없으면 오류다");

        sheets = SheetTestData.Copy(_sheets);
        sheets.Remove(StageDifficulty.SheetName);
        errors = new List<string>();
        StageDifficulty.ReadWeights(sheets, errors);
        Assert.IsNotEmpty(errors, "시트가 없으면 오류다");
    }

    [Test]
    public void 가중치는_맞혀야_하는_횟수와_색_다양성에_따라_는다()
    {
        Assert.AreEqual(1f, StageDifficulty.Weight(1f, 1, 1f), 1e-5f);
        Assert.AreEqual(1.3f, StageDifficulty.Weight(1f, 2, 1f), 1e-5f, "2차색은 두 번");
        Assert.AreEqual(2.4f, StageDifficulty.Weight(1.5f, 3, 1f), 1e-5f, "흰색 갑옷은 세 번");
        Assert.Greater(StageDifficulty.Weight(1f, 1, 1.4f), StageDifficulty.Weight(1f, 1, 1f));
    }

    [Test]
    public void 간격이_좁을수록_더_바쁘고_넓을수록_공백이_길다()
    {
        Dictionary<int, StageDifficulty.Result> loose = StageDifficulty.Run(new List<StageSheet.Stage> { Stage(1, 20, 4f) }, _weights);
        Dictionary<int, StageDifficulty.Result> busy = StageDifficulty.Run(new List<StageSheet.Stage> { Stage(1, 20, 0.4f) }, _weights);
        Assert.Greater(busy[1].Average, loose[1].Average);
        Assert.Greater(busy[1].MaxWait, loose[1].MaxWait);
        Assert.Greater(loose[1].LongestGap, busy[1].LongestGap);
        Assert.AreEqual(0f, loose[1].MaxWait, 1e-4f, "여유 있게 나오면 기다리는 적이 없다");
        Assert.AreEqual(20f, loose[1].Total, 1e-3f, "원색 일반 20마리의 가중치 합은 20이다");
    }

    [Test]
    public void 무거운_적은_같은_수라도_총량이_크다()
    {
        Dictionary<int, StageDifficulty.Result> normal = StageDifficulty.Run(new List<StageSheet.Stage> { Stage(1, 10, 2f) }, _weights);
        Dictionary<int, StageDifficulty.Result> heavy = StageDifficulty.Run(new List<StageSheet.Stage> { Stage(1, 10, 2f, "헤비") }, _weights);
        Assert.Greater(heavy[1].Total, normal[1].Total);
    }

    [Test]
    public void 지금_시트의_모든_스테이지가_값을_갖고_보스_스테이지는_막_비교에서_빠진다()
    {
        List<string> errors = new List<string>();
        List<StageSheet.Stage> stages = StageSheetImporter.Build(SheetTestData.Copy(_sheets), errors, new List<string>(), out _);
        Assert.IsEmpty(errors, string.Join("\n", errors));

        Dictionary<int, StageDifficulty.Result> results = StageDifficulty.Run(stages, _weights);
        Assert.AreEqual(stages.Count, results.Count);
        foreach (StageSheet.Stage stage in stages)
        {
            StageDifficulty.Result r = results[stage.Number];
            Assert.IsFalse(float.IsNaN(r.Average) || float.IsInfinity(r.Average), $"스테이지 {stage.Number}");
            Assert.Greater(r.Total, 0f, $"스테이지 {stage.Number}");
            Assert.AreEqual(stage.Boss != null, r.HasBoss);
            Assert.AreEqual(stage.Boss != null, r.Notes.Contains("보스 제외"));
        }
    }
}
