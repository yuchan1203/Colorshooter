using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 프롤로그(GameDesign 8.9): 문장·길이가 기획서와 같고, 씬이 빌드 설정에서 메뉴 흐름 뒤에 있는지 확인한다.
public class PrologueTests
{
    // GameDesign 8.9 표의 '글' 칸(장면 번호 순)
    private static List<string> DesignLines()
    {
        string path = Path.Combine(Application.dataPath, "..", "Docs", "Design", "08-Meta.md");
        string[] lines = File.ReadAllLines(path);
        int start = System.Array.FindIndex(lines, l => l.StartsWith("### 8.9"));
        Assert.That(start, Is.GreaterThanOrEqualTo(0), "기획서(Docs/Design/08-Meta.md)에 8.9 절이 없다");

        var result = new List<string>();
        for (int i = start + 1; i < lines.Length && !lines[i].StartsWith("#"); i++)
        {
            string[] cells = lines[i].Split('|').Select(c => c.Trim()).ToArray();
            // | 장면 | 시간 | 화면 | 글 | → 앞뒤 빈 칸 포함 6칸
            if (cells.Length == 6 && int.TryParse(cells[1], out _)) result.Add(cells[4]);
        }
        return result;
    }

    [Test]
    public void 프롤로그_문장은_8_9와_같다()
    {
        CollectionAssert.AreEqual(DesignLines(), PrologueDirector.Lines.ToList());
    }

    [Test]
    public void 장면_시간의_합은_15초에서_20초_사이다()
    {
        Assert.That(PrologueDirector.SceneDurations.Count, Is.EqualTo(PrologueDirector.Lines.Count));
        Assert.That(PrologueDirector.SceneDurations.Sum(), Is.InRange(15f, 20f));
    }

    [Test]
    public void 프롤로그_씬이_빌드_설정에서_게임_씬_뒤에_있다()
    {
        // 전체 순서는 AssetIntegrityTests가 본다. 여기서는 프롤로그가 첫 씬(시작 화면)이 아니라 게임 씬 뒤인지만 본다.
        string[] scenes = EditorBuildSettings.scenes.Select(s => Path.GetFileNameWithoutExtension(s.path)).ToArray();
        int prologue = System.Array.IndexOf(scenes, CampaignProgress.PrologueSceneName);
        Assert.That(prologue, Is.GreaterThan(System.Array.IndexOf(scenes, CampaignProgress.GameSceneName)));
    }
}
