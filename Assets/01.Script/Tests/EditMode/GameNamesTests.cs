using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

// 코드의 한국어 이름 표(GameNames, StageSheetNames, GoalSheetLabels, RunCondition)가 빠짐없는지 본다.
// 모든 적·아이템 종류에 이름이 있는지, 목표 표의 이름이 README에 설명돼 있는지 본다.
public class GameNamesTests
{
    private const string ReadmePath = "Docs/Data/README.md";

    // 목표 표 파일에 쓰는 이름(통계 키, 한 판 조건 이름)은 코드가 원본이고 뜻은 README에 적는다. 이름이 README에서 빠지면 알린다.
    [Test]
    public void README가_모든_통계_키와_한_판_조건_이름을_설명한다()
    {
        string readme = System.IO.File.ReadAllText(SheetFiles.FullPath(ReadmePath));
        foreach (string name in GoalSheetLabels.Stats.Keys.Append(GoalSheetLabels.AllKinds).Concat(RunCondition.FieldNames))
            StringAssert.Contains($"| {name} |", readme, $"{ReadmePath}에 '{name}' 설명이 없습니다.");
    }

    [Test]
    public void 모든_적_종류에_이름과_프리팹이_있다()
    {
        foreach (EnemyKind kind in Enum.GetValues(typeof(EnemyKind)))
        {
            if (GameNames.RetiredEnemies.Contains(kind)) continue;
            Assert.IsTrue(GameNames.Enemies.ContainsValue(kind), $"{kind}의 이름이 GameNames.Enemies에 없습니다.");
            Assert.IsTrue(StageSheetNames.Prefabs.ContainsKey(kind), $"{kind}의 프리팹이 StageSheetNames.Prefabs에 없습니다.");
            if (kind != EnemyKind.Boss)
                Assert.IsTrue(GameNames.EnemyElement.ContainsKey(kind), $"{kind}의 소개 요소가 GameNames.EnemyElement에 없습니다.");
        }
    }

    [Test]
    public void 모든_아이템과_적의_소개_요소는_소개_요소_목록에_있다()
    {
        foreach (string element in GameNames.EnemyElement.Values.Concat(GameNames.ItemElement.Values))
            CollectionAssert.Contains(GameNames.Elements, element);

        foreach (ItemType type in Enum.GetValues(typeof(ItemType)))
        {
            if (type.IsRetired()) continue;
            Assert.IsTrue(GameNames.ItemElement.ContainsKey(type), $"{type}의 소개 요소가 없습니다(ItemConfig에서 기본 등급 짝의 소개 요소를 적으세요).");
        }
    }

    private static GoalDefinition AllKindsGoal(int target)
    {
        GoalRow row = new GoalRow
        {
            Id = "T01", Kind = nameof(GoalKind.Achievement), Condition = nameof(GoalConditionType.KillsByKind), Target = target
        };
        Assert.IsTrue(GoalCatalog.TryCreate(row, out GoalDefinition goal, out string error), error);
        return goal;
    }

    [Test]
    public void 종류별_처치_목표는_등급마다_다르다_일반_50_엘리트_20_보스_10()
    {
        GoalDefinition goal = AllKindsGoal(50);
        Assert.AreEqual(RunStats.EnemyKindCount, goal.KindTargets.Length);
        Assert.AreEqual(50, goal.KindTargets[(int)EnemyKind.Normal]);
        Assert.AreEqual(50, goal.KindTargets[(int)EnemyKind.Heavy]);
        Assert.AreEqual(20, goal.KindTargets[(int)EnemyKind.Elite], "갑옷 슬라임");
        Assert.AreEqual(20, goal.KindTargets[(int)EnemyKind.Twin]);
        Assert.AreEqual(10, goal.KindTargets[(int)EnemyKind.Boss]);
        for (int i = 0; i < goal.KindTargets.Length; i++)
        {
            int expected = ((EnemyKind)i).Grade() switch { EnemyGrade.Elite => 20, EnemyGrade.Boss => 10, _ => 50 };
            if (!GameNames.RetiredEnemies.Contains((EnemyKind)i)) Assert.AreEqual(expected, goal.KindTargets[i], $"{(EnemyKind)i}");
        }

        int[] kills = (int[])goal.KindTargets.Clone();
        Assert.AreEqual((RunStats.EnemyKindCount, RunStats.EnemyKindCount), GoalTracker.KindProgress(goal.KindTargets, kills));
        kills[(int)EnemyKind.Twin] = 19;
        Assert.AreEqual((RunStats.EnemyKindCount - 1, RunStats.EnemyKindCount), GoalTracker.KindProgress(goal.KindTargets, kills));
    }

    [Test]
    public void 폐기한_적_종류는_종류별_처치_대상에서_빠진다()
    {
        // 폐기 목록을 잠시 바꿔 본다.
        GameNames.RetiredEnemies.Add(EnemyKind.Twin);
        try
        {
            GoalDefinition goal = AllKindsGoal(100);
            Assert.AreEqual(0, goal.KindTargets[(int)EnemyKind.Twin]);

            int[] kills = (int[])goal.KindTargets.Clone();   // 쌍둥이는 0마리
            Assert.AreEqual((RunStats.EnemyKindCount - 1, RunStats.EnemyKindCount - 1), GoalTracker.KindProgress(goal.KindTargets, kills));
        }
        finally
        {
            GameNames.RetiredEnemies.Remove(EnemyKind.Twin);
        }
    }

    [Test]
    public void 소개_요소로_적을_찾는다()
    {
        Assert.IsTrue(GameNames.TryElementEnemy("분열형", out EnemyKind splitter));
        Assert.AreEqual(EnemyKind.Splitter, splitter);
        Assert.IsTrue(GameNames.TryElementEnemy(GameNames.Shooter, out EnemyKind shooter));
        Assert.AreEqual(EnemyKind.Shooter, shooter);
        // 원색은 일반 적을 쓰게 하지만 첫 만남 표시를 붙일 적을 소개하지는 않는다.
        Assert.IsFalse(GameNames.TryElementEnemy(GameNames.Primary, out _));
        Assert.IsFalse(GameNames.TryElementEnemy(GameNames.Laser, out _));
    }
}
