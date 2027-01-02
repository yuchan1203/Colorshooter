using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 데이터에 쓴 글(목표·스테이지·안내 카드·프롤로그·엔딩·이름 표·업그레이드)이 화면에 그려지는지 본다.
// UI 글꼴(BMJUA_ttf SDF 2)은 정적 아틀라스라 없는 글자는 그려지지 않거나 ThirdParty 폴백 글꼴 에셋을 바꾼다(ui.md).
public class DataTextTests
{
    private const string FontName = "BMJUA_ttf SDF 2";

    // 아틀라스에 들어 있는 글자(유니코드)
    private static HashSet<uint> FontCharacters()
    {
        string guid = AssetDatabase.FindAssets(FontName).FirstOrDefault(g => AssetDatabase.GUIDToAssetPath(g).EndsWith(FontName + ".asset"));
        Assert.IsNotNull(guid, $"{FontName} 글꼴 에셋을 찾지 못했습니다.");
        Object font = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid));

        HashSet<uint> characters = new HashSet<uint>();
        SerializedProperty table = new SerializedObject(font).FindProperty("m_CharacterTable");
        Assert.IsNotNull(table, "글꼴 에셋에 m_CharacterTable이 없습니다.");
        for (int i = 0; i < table.arraySize; i++) characters.Add((uint)table.GetArrayElementAtIndex(i).FindPropertyRelative("m_Unicode").longValue);
        return characters;
    }

    // (어디, 글) 목록
    private static IEnumerable<(string where, string text)> DataTexts()
    {
        GoalTableData goals = JsonUtility.FromJson<GoalTableData>(GameAssets.GoalTable.text);
        List<GoalAchievement> sample = new List<GoalAchievement>();
        foreach (GoalRow row in goals.Goals)
        {
            // 반복 퀘스트의 제목·설명은 틀이라 화면에 나오는 모양(TitleAt·DescriptionAt)으로 검사한다.
            if (GoalCatalog.TryCreate(row, out GoalDefinition goal, out _))
            {
                yield return ($"목표 {row.Id} 제목", goal.TitleAt(1));
                yield return ($"목표 {row.Id} 설명", goal.DescriptionAt(1));
                sample.Add(new GoalAchievement(goal, 1));
            }
            else
            {
                yield return ($"목표 {row.Id} 제목", row.Title);
                yield return ($"목표 {row.Id} 설명", row.Description);
            }
        }
        foreach ((string message, _) in GoalToastQueue.BuildMessages(sample)) yield return ("목표 알림", message);
        foreach ((string message, _) in GoalToastQueue.BuildMessages(sample.GetRange(0, 4))) yield return ("목표 알림", message);

        CampaignConfig campaign = AssetDatabase.LoadAssetAtPath<CampaignConfig>(StageSheetImporter.CampaignPath);
        for (int i = 0; i < campaign.SlotCount; i++)
        {
            StageConfig stage = campaign.GetStage(i);
            if (stage == null) continue;   // 준비 중
            yield return ($"스테이지 {i + 1} 이름", stage.StageName);
            yield return ($"스테이지 {i + 1} 보스", stage.BossName);
            foreach (WaveData wave in stage.Waves) yield return ($"스테이지 {i + 1} 웨이브 안내", wave.Hint);
        }

        foreach (IntroCards.Entry entry in GameAssets.IntroCards.Entries)
        {
            yield return ($"안내 카드 {entry.Key} 이름", entry.Name);
            foreach (string text in IntroCardView.FormulaTexts(entry.Formula)) yield return ($"안내 카드 {entry.Key} 공식", text);
        }

        foreach (string line in PrologueDirector.Lines) yield return ("프롤로그", line);
        foreach (string line in EndingDirector.Lines) yield return ("엔딩", line);
        foreach (string label in new[] { EndingCard.Thanks, EndingCard.StarsLabel, EndingCard.KillsLabel, EndingCard.TimeLabel, EndingCard.HomeLabel })
            yield return ("엔딩 카드", label);

        // 첫 만남 표시(NEW + 적 소개 요소 이름), 아이템 획득 알림, 물풍선 알림의 색 이름. 아이템 소개 요소 이름은 시트 키로만 쓰여 화면에 나오지 않는다.
        yield return ("첫 만남 표시", "NEW");
        foreach (string element in GameNames.Elements.Where(e => GameNames.TryElementEnemy(e, out _))) yield return ("첫 만남 표시", element);
        foreach (string item in GameNames.Items.Keys) yield return ("아이템 이름", item);
        foreach (string color in GameNames.Colors.Keys) yield return ("색 이름", color);

        foreach (UpgradeDefinition upgrade in GameAssets.Upgrades.Items) yield return ($"업그레이드 {upgrade.Type}", upgrade.Name);
        yield return ("강화 되돌리기", UpgradePopup.RefundLabel);
        yield return ("강화 되돌리기", UpgradePopup.RefundHint);
        yield return ("강화 되돌리기", UpgradePopup.RefundDone);

        yield return ("도감 문구", CodexPopup.UnknownName);
        yield return ("도감 문구", CodexPopup.UnknownText);
        yield return ("도감 문구", CodexPopup.MetText);
        foreach (CodexPage page in GameAssets.Codex.Pages)
        {
            yield return ($"도감 {page.Id} 이름", page.Name);
            yield return ($"도감 {page.Id} 설명", page.Description);
        }

        // 도감 제목(메뉴 이름과 같다), 슬라임 분류, 아이템 도감(8.11.1)의 모름·만남 문구, 아이템 설명, 등급 판 글자
        yield return ("도감 제목", new SlimeCodexBook().Title);
        yield return ("도감 제목", new ItemCodexBook().Title);
        SlimeCodexBook slimes = new SlimeCodexBook();
        for (int i = 0; i < slimes.Count; i++) yield return ("슬라임 분류", slimes.GroupName(slimes.Group(i)));
        yield return ("아이템 도감 문구", CodexPopup.ItemUnknownText);
        yield return ("아이템 도감 문구", CodexPopup.ItemMetText);
        foreach (ItemDefinition item in GameAssets.Items.Items) yield return ($"아이템 도감 {item.Type} 설명", item.Description);
        foreach (ItemGradeDefinition grade in GameAssets.Items.Grades) yield return ($"등급 {grade.Id}", grade.Name);
    }

    [Test]
    public void 데이터_문구의_글자가_UI_글꼴에_모두_있다()
    {
        HashSet<uint> font = FontCharacters();
        Dictionary<char, List<string>> missing = new Dictionary<char, List<string>>();
        foreach ((string where, string text) in DataTexts())
        {
            foreach (char c in text ?? string.Empty)
            {
                if (char.IsWhiteSpace(c) || char.IsControl(c) || font.Contains(c)) continue;
                if (!missing.TryGetValue(c, out List<string> places)) missing[c] = places = new List<string>();
                if (places.Count < 3) places.Add(where);
            }
        }
        Assert.IsEmpty(missing, $"{FontName}에 없는 글자:\n- " +
            string.Join("\n- ", missing.Select(m => $"'{m.Key}' (U+{(int)m.Key:X4}): {string.Join(", ", m.Value)}")));
    }

    [Test]
    public void 안내_카드_공식의_모든_칸을_그릴_수_있다()
    {
        List<string> errors = new List<string>();
        foreach (IntroCards.Entry entry in GameAssets.IntroCards.Entries)
        {
            if (string.IsNullOrWhiteSpace(entry.Key)) errors.Add("키가 빈 카드가 있습니다.");
            if (string.IsNullOrWhiteSpace(entry.Formula)) errors.Add($"{entry.Key}: 공식이 비었습니다.");
            errors.AddRange(IntroCardView.FormulaErrors(entry.Formula).Select(e => $"{entry.Key}: {e}"));
        }
        List<string> keys = GameAssets.IntroCards.Entries.Select(e => e.Key).ToList();
        errors.AddRange(keys.GroupBy(k => k).Where(g => g.Count() > 1).Select(g => $"키 '{g.Key}'가 두 번 있습니다."));
        Assert.IsEmpty(errors, "안내 카드(03.Data/IntroCards) 오류:\n- " + string.Join("\n- ", errors));
    }

    [TestCase("적:없는적:빨강")]
    [TestCase("적:일반:보라")]
    [TestCase("아이템:Pierce")]
    [TestCase("아이템:3")]
    [TestCase("버튼:RX")]
    [TestCase("뭔가")]
    public void 안내_카드_공식의_잘못된_칸을_알아본다(string token)
    {
        Assert.IsNotEmpty(IntroCardView.FormulaErrors("적:일반:빨강 = " + token));
    }
}
