using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 도감 페이지 데이터(GameDesign 8.11). 저장(PlayerPrefs)은 쓰지 않는다.
public class CodexTests
{
    private const string AssetPath = "Assets/03.Data/CodexConfig.asset";
    private const string RewardPath = "Assets/03.Data/GoldRewardConfig.asset";

    private static CodexConfig LoadAsset()
    {
        CodexConfig config = AssetDatabase.LoadAssetAtPath<CodexConfig>(AssetPath);
        Assert.IsNotNull(config, $"{AssetPath}가 없습니다.");
        return config;
    }

    [Test]
    public void 에셋이_GameAssets에_연결되어_있고_32쪽이다()
    {
        CodexConfig asset = LoadAsset();
        Assert.AreSame(asset, GameAssets.Codex);
        Assert.AreEqual(32, asset.Pages.Count);
    }

    [Test]
    public void 코드_기본값이_에셋과_같다()
    {
        CodexConfig defaults = ScriptableObject.CreateInstance<CodexConfig>();
        try
        {
            CodexConfig asset = LoadAsset();
            Assert.AreEqual(asset.Pages.Count, defaults.Pages.Count);
            for (int i = 0; i < asset.Pages.Count; i++)
            {
                Assert.AreEqual(JsonUtility.ToJson(asset.Pages[i]), JsonUtility.ToJson(defaults.Pages[i]), $"{i + 1}쪽 {asset.Pages[i].Id}");
            }
        }
        finally
        {
            Object.DestroyImmediate(defaults);
        }
    }

    [Test]
    public void Id가_비거나_겹치지_않고_이름과_설명이_있다()
    {
        IReadOnlyList<CodexPage> pages = LoadAsset().Pages;
        foreach (CodexPage page in pages)
        {
            Assert.IsFalse(string.IsNullOrWhiteSpace(page.Id), "Id가 빈 페이지");
            Assert.IsFalse(string.IsNullOrWhiteSpace(page.Name), $"{page.Id} 이름");
            Assert.IsFalse(string.IsNullOrWhiteSpace(page.Description), $"{page.Id} 설명");
        }
        Assert.IsEmpty(pages.GroupBy(p => p.Id).Where(g => g.Count() > 1).Select(g => g.Key), "겹치는 Id");
    }

    [Test]
    public void 보스를_뺀_모든_적_종류에_페이지가_하나씩_있다()
    {
        IReadOnlyList<CodexPage> pages = LoadAsset().Pages;
        foreach (EnemyKind kind in System.Enum.GetValues(typeof(EnemyKind)))
        {
            if (kind == EnemyKind.Boss || GameNames.RetiredEnemies.Contains(kind)) continue;
            Assert.AreEqual(1, pages.Count(p => p.Kind == kind), $"{kind} 페이지 수");
        }
    }

    [Test]
    public void 보스_스테이지마다_이름과_고리_크기가_같은_보스_페이지가_하나씩_있다()
    {
        IReadOnlyList<CodexPage> pages = LoadAsset().Pages;
        CampaignConfig campaign = AssetDatabase.LoadAssetAtPath<CampaignConfig>(StageSheetImporter.CampaignPath);
        HashSet<string> bossNames = new HashSet<string>();
        for (int i = 0; i < campaign.SlotCount; i++)
        {
            StageConfig stage = campaign.GetStage(i);
            if (stage == null || !stage.HasBoss) continue;   // 준비 중인 칸은 건너뛴다

            bossNames.Add(stage.BossName);
            List<CodexPage> matches = pages.Where(p => p.Kind == EnemyKind.Boss && p.BossName == stage.BossName).ToList();
            Assert.AreEqual(1, matches.Count, $"스테이지 {i + 1} 보스 '{stage.BossName}' 페이지 수");
            Assert.AreEqual(stage.Boss.Shells, matches[0].Rings, $"{matches[0].Id} 고리 수");
            Assert.AreEqual(stage.Boss.Scale, matches[0].Scale, 0.0001f, $"{matches[0].Id} 크기");
            Assert.AreEqual(stage.Boss.Type, matches[0].BossType, $"{matches[0].Id} 보스 종류");
            Assert.AreEqual(stage.Boss.ShellColors[0], matches[0].Color, $"{matches[0].Id} 그림 색(첫 껍질)");
        }
        Assert.AreEqual(bossNames.Count, pages.Count(p => p.Kind == EnemyKind.Boss), "보스 페이지 수");
    }

    [Test]
    public void 도감_보상은_100이다()
    {
        GoldRewardConfig reward = AssetDatabase.LoadAssetAtPath<GoldRewardConfig>(RewardPath);
        Assert.IsNotNull(reward);
        Assert.AreEqual(100, reward.CodexReward);
    }

    // ---- 기록 반영(CodexTracker.Apply) ----

    private static RunStats Run(string bossName = "")
    {
        return new RunStats(0) { BossName = bossName };
    }

    private static int StateOf(List<CodexRecord> records, string id)
    {
        CodexRecord record = records.Find(r => r.Id == id);
        return record != null ? record.State : 0;
    }

    [Test]
    public void 만나기만_한_종류는_만남_처치한_종류는_처치가_된다()
    {
        RunStats run = Run();
        run.SeenKinds[(int)EnemyKind.Normal] = true;
        run.SeenKinds[(int)EnemyKind.ZigZag] = true;
        run.KillsByKind[(int)EnemyKind.ZigZag] = 2;
        List<CodexRecord> records = new List<CodexRecord>();

        Assert.IsTrue(CodexTracker.Apply(records, LoadAsset().Pages, run));

        Assert.AreEqual((int)CodexState.Met, StateOf(records, "Normal"));
        Assert.AreEqual((int)CodexState.Killed, StateOf(records, "ZigZag"));
        Assert.AreEqual(0, StateOf(records, "Elite"));
    }

    [Test]
    public void 만남_표시가_꺼져_있어도_처치했으면_처치다()
    {
        RunStats run = Run();
        run.KillsByKind[(int)EnemyKind.Shooter] = 1;
        List<CodexRecord> records = new List<CodexRecord>();

        CodexTracker.Apply(records, LoadAsset().Pages, run);

        Assert.AreEqual((int)CodexState.Killed, StateOf(records, "Shooter"));
    }

    [Test]
    public void 받음인_페이지는_다시_만나거나_처치해도_그대로다()
    {
        List<CodexRecord> records = new List<CodexRecord> { new CodexRecord { Id = "Normal", State = (int)CodexState.Claimed } };
        RunStats run = Run();
        run.SeenKinds[(int)EnemyKind.Normal] = true;
        run.KillsByKind[(int)EnemyKind.Normal] = 3;

        Assert.IsFalse(CodexTracker.Apply(records, LoadAsset().Pages, run));
        Assert.AreEqual((int)CodexState.Claimed, StateOf(records, "Normal"));
    }

    [Test]
    public void 처치한_보스는_이_판의_보스_페이지만_바꾼다()
    {
        RunStats run = Run("보스 2");
        run.SeenKinds[(int)EnemyKind.Boss] = true;
        run.KillsByKind[(int)EnemyKind.Boss] = 1;
        List<CodexRecord> records = new List<CodexRecord>();

        CodexTracker.Apply(records, LoadAsset().Pages, run);

        Assert.AreEqual((int)CodexState.Killed, StateOf(records, "Boss10"));
        foreach (string id in new[] { "Boss05", "Boss15", "Boss20", "Boss25" })
            Assert.AreEqual(0, StateOf(records, id), id);
    }

    // ── 아이템 도감(GameDesign 8.11.1) ──

    [Test]
    public void 아이템_페이지는_아이템마다_하나이고_슬라임_페이지와_Id가_겹치지_않는다()
    {
        IReadOnlyList<ItemDefinition> items = GameAssets.Items.Items;
        List<string> itemIds = items.Select(i => CodexTracker.ItemPageId(i.Type)).ToList();
        Assert.AreEqual(items.Count, itemIds.Distinct().Count(), "아이템 페이지 Id가 겹친다");
        Assert.IsEmpty(itemIds.Intersect(LoadAsset().Pages.Select(p => p.Id)), "슬라임 페이지와 겹치는 Id");
        Assert.AreEqual(20, new ItemCodexBook().Count);
    }

    [Test]
    public void 아이템_도감은_등급이_분류이고_일반이_먼저다()
    {
        ItemCodexBook book = new ItemCodexBook();
        Assert.AreEqual(ItemType.Sponge, book.Type(0));
        Assert.AreEqual(ItemType.BigSponge, book.Type(10));
        for (int i = 0; i < book.Count; i++)
            Assert.AreEqual(book.Group(i) == 0, book.Type(i).IsBaseGrade(), $"{i + 1}쪽 {book.Type(i)}");
        Assert.AreEqual(2, CodexSheets.Split(Groups(book)).Count, "일반, 영웅 두 묶음");
    }

    [Test]
    public void 슬라임_도감은_등급마다_묶음_하나이고_일반_엘리트_보스_순이다()
    {
        // 한 등급의 페이지가 CodexConfig에서 흩어지면 같은 등급이 묶음 여럿으로 갈라진다(GameDesign 8.11).
        SlimeCodexBook book = new SlimeCodexBook();
        List<CodexSheets.Sheet> sheets = CodexSheets.Split(Groups(book));
        Assert.AreEqual(new[] { "일반", "엘리트", "보스" }, sheets.Select(s => book.GroupName(s.Group)).ToArray());
        Assert.IsTrue(sheets.All(s => s.Parts == 1), "한 등급은 18쪽 안이다");
        Assert.AreEqual("엘리트", book.Tag(sheets[1].Start).Text);
    }

    // ── 미니 아이콘 묶음(CodexSheets): 종류·등급이 늘어도 한 묶음이 6 × 3칸을 넘지 않는다 ──

    [Test]
    public void 한_분류가_18개를_넘으면_여러_묶음으로_자른다()
    {
        List<int> groups = Enumerable.Repeat(0, 40).Concat(Enumerable.Repeat(1, 5)).ToList();
        List<CodexSheets.Sheet> sheets = CodexSheets.Split(groups);

        Assert.AreEqual(new[] { 18, 18, 4, 5 }, sheets.Select(s => s.Count).ToArray());
        Assert.AreEqual(new[] { 0, 1, 2, 0 }, sheets.Select(s => s.Part).ToArray());
        Assert.AreEqual(new[] { 3, 3, 3, 1 }, sheets.Select(s => s.Parts).ToArray());
        Assert.AreEqual(2, CodexSheets.SheetOf(sheets, 36));
        Assert.AreEqual(3, CodexSheets.SheetOf(sheets, 40));
    }

    [Test]
    public void 등급을_더하면_묶음이_하나_더_생긴다()
    {
        List<CodexSheets.Sheet> sheets = CodexSheets.Split(new[] { 0, 0, 0, 1, 1, 2 });
        Assert.AreEqual(3, sheets.Count);
        Assert.AreEqual(2, sheets[2].Group);
    }

    [Test]
    public void 묶음_안의_자리는_6칸_3줄을_넘지_않는다([Values(1, 5, 6, 7, 12, 13, 18)] int count)
    {
        const float gap = 96f;
        for (int i = 0; i < count; i++)
        {
            Vector2 position = CodexSheets.Position(i, count, gap);
            Assert.LessOrEqual(Mathf.Abs(position.x), (CodexSheets.Columns - 1) * 0.5f * gap + 0.01f, $"{i}번 x");
            Assert.LessOrEqual(Mathf.Abs(position.y), (CodexSheets.Rows - 1) * 0.5f * gap + 0.01f, $"{i}번 y");
        }
        // 첫 아이콘은 늘 맨 윗줄이다(묶음을 넘겨도 줄 자리가 같다). 화살표 높이는 쓰는 줄들의 가운데다.
        Assert.AreEqual(gap, CodexSheets.Position(0, count, gap).y, 0.01f);
        float last = CodexSheets.Position(count - 1, count, gap).y;
        Assert.AreEqual((gap + last) * 0.5f, CodexSheets.UsedRowsCenter(count, gap), 0.01f);
    }

    private static List<int> Groups(CodexBook book)
    {
        List<int> groups = new List<int>();
        for (int i = 0; i < book.Count; i++) groups.Add(book.Group(i));
        return groups;
    }

    [Test]
    public void 아이템_보상은_일반_100_영웅_200이고_합이_3000이다()
    {
        ItemCodexBook book = new ItemCodexBook();
        int total = 0;
        for (int i = 0; i < book.Count; i++)
        {
            Assert.AreEqual(book.Type(i).IsBaseGrade() ? 100 : 200, book.Reward(i), book.Type(i).ToString());
            total += book.Reward(i);
        }
        Assert.AreEqual(3000, total);
    }

    [Test]
    public void 본_아이템은_만남_먹은_아이템은_획득이_된다()
    {
        RunStats run = Run();
        run.SeenItems.Add(ItemType.Sponge);
        run.SeenItems.Add(ItemType.Prism);
        run.CollectedItems.Add(ItemType.Prism);
        List<CodexRecord> records = new List<CodexRecord>();

        Assert.IsTrue(CodexTracker.ApplyItems(records, GameAssets.Items.Items, run));

        Assert.AreEqual((int)CodexState.Met, StateOf(records, CodexTracker.ItemPageId(ItemType.Sponge)));
        Assert.AreEqual((int)CodexState.Killed, StateOf(records, CodexTracker.ItemPageId(ItemType.Prism)));
        Assert.AreEqual(0, StateOf(records, CodexTracker.ItemPageId(ItemType.PotLid)));
    }

    [Test]
    public void 받음인_아이템_페이지는_다시_먹어도_그대로다()
    {
        string id = CodexTracker.ItemPageId(ItemType.Bandage);
        List<CodexRecord> records = new List<CodexRecord> { new CodexRecord { Id = id, State = (int)CodexState.Claimed } };
        RunStats run = Run();
        run.SeenItems.Add(ItemType.Bandage);
        run.CollectedItems.Add(ItemType.Bandage);

        Assert.IsFalse(CodexTracker.ApplyItems(records, GameAssets.Items.Items, run));
        Assert.AreEqual((int)CodexState.Claimed, StateOf(records, id));
    }

    [Test]
    public void 모두_받기는_받을_수_있는_페이지만_받고_합계를_낸다()
    {
        List<CodexRecord> records = new List<CodexRecord>
        {
            new CodexRecord { Id = "Met", State = (int)CodexState.Met },
            new CodexRecord { Id = "A", State = (int)CodexState.Killed },
            new CodexRecord { Id = "B", State = (int)CodexState.Killed },
            new CodexRecord { Id = "Done", State = (int)CodexState.Claimed },
            new CodexRecord { Id = "Other", State = (int)CodexState.Killed }
        };
        (string, int)[] pages = { ("None", 100), ("Met", 100), ("A", 100), ("B", 200), ("Done", 100) };

        Assert.IsTrue(CodexTracker.MarkAllClaimed(records, pages, out int total));
        Assert.AreEqual(300, total);
        CollectionAssert.AreEqual(new[] { 1, 3, 3, 3, 2 }, records.ConvertAll(r => r.State), "다른 도감의 기록은 그대로다");

        Assert.IsFalse(CodexTracker.MarkAllClaimed(records, pages, out total));
        Assert.AreEqual(0, total);
    }
}
