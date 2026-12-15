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
    public void 에셋이_GameAssets에_연결되어_있고_15쪽이다()
    {
        CodexConfig asset = LoadAsset();
        Assert.AreSame(asset, GameAssets.Codex);
        Assert.AreEqual(15, asset.Pages.Count);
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
            if (!stage.HasBoss) continue;

            bossNames.Add(stage.BossName);
            List<CodexPage> matches = pages.Where(p => p.Kind == EnemyKind.Boss && p.BossName == stage.BossName).ToList();
            Assert.AreEqual(1, matches.Count, $"스테이지 {i + 1} 보스 '{stage.BossName}' 페이지 수");
            Assert.AreEqual(stage.Boss.Shells, matches[0].Rings, $"{matches[0].Id} 고리 수");
            Assert.AreEqual(stage.Boss.Scale, matches[0].Scale, 0.0001f, $"{matches[0].Id} 크기");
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
}
