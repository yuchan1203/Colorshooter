using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

// 엔딩(GameDesign 8.13): 문장이 기획서와 같고, 장면 길이가 엔딩 곡의 마디에 맞는지 확인한다.
public class EndingTests
{
    private const int EndingTrack = 5;      // SoundSet 게임 곡의 엔딩 자리

    // GameDesign 8.13 표의 '글' 칸(장면 번호 순)
    private static List<string> DesignLines()
    {
        string path = Path.Combine(Application.dataPath, "..", "Docs", "Design", "08-Meta.md");
        string[] lines = File.ReadAllLines(path);
        int start = System.Array.FindIndex(lines, l => l.StartsWith("### 8.13"));
        Assert.That(start, Is.GreaterThanOrEqualTo(0), "기획서(Docs/Design/08-Meta.md)에 8.13 절이 없다");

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
    public void 엔딩_문장은_8_13과_같다()
    {
        CollectionAssert.AreEqual(DesignLines(), EndingDirector.Lines.ToList());
    }

    [Test]
    public void 장면마다_글과_길이가_있고_길이는_마디의_배수다()
    {
        Assert.That(EndingDirector.SceneDurations.Count, Is.EqualTo(EndingDirector.Lines.Count));
        foreach (float duration in EndingDirector.SceneDurations)
        {
            float bars = duration / EndingDirector.Bar;
            Assert.That(bars, Is.EqualTo(Mathf.Round(bars)).Within(0.001f));
        }
    }

    [Test]
    public void 장면_시간의_합은_엔딩_곡_한_바퀴와_같다()
    {
        AudioClip clip = GameAssets.Sounds.GameBgm(EndingTrack);
        Assert.IsNotNull(clip, "SoundSet에 엔딩 곡이 없다");
        Assert.That(EndingDirector.SceneDurations.Sum(), Is.EqualTo(clip.length).Within(0.05f));
    }
}
