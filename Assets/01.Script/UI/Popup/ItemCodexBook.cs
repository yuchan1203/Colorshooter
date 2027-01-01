using System.Collections.Generic;
using UnityEngine;

// 아이템 도감 탭(GameDesign 8.11.1). 페이지는 ItemConfig의 등급 순서대로, 등급 안에서는 아이템 줄 순서다.
// 분류는 등급이라 미니 아이콘 묶음이 등급마다 나뉜다. 아이템·등급 줄을 더하고 빼면 페이지도 따라 바뀐다.
public sealed class ItemCodexBook : CodexBook
{
    private const float PictureSide = 460f;   // 큰 그림의 한 변(물체는 그 안에 여백을 두고 그려져 있다)
    private const float MiniArtRatio = 1f;    // 미니 아이콘 판에 대한 그림 한 변

    private readonly List<ItemDefinition> _pages = new List<ItemDefinition>();
    private readonly List<int> _groups = new List<int>();
    private readonly List<ItemGradeDefinition> _grades = new List<ItemGradeDefinition>();

    public ItemCodexBook()
    {
        ItemConfig config = ItemConfig.Instance;
        foreach (ItemGradeDefinition grade in config.Grades)
        {
            if (grade == null) continue;
            int count = 0;
            foreach (ItemDefinition item in config.Items)
            {
                if (item == null || item.Grade != grade.Id) continue;
                _pages.Add(item);
                _groups.Add(_grades.Count);
                count++;
            }
            if (count > 0) _grades.Add(grade);
        }
    }

    public override string Title => "아이템 도감";
    public override int Count => _pages.Count;
    public override string UnknownText => CodexPopup.ItemUnknownText;
    public override string MetText => CodexPopup.ItemMetText;

    public ItemType Type(int page) => _pages[page].Type;

    public override CodexState State(int page) => CodexTracker.ItemState(Type(page));
    public override string Name(int page) => _pages[page].Name;
    public override string Description(int page) => _pages[page].Description;
    public override int Reward(int page) => Grade(page)?.CodexReward ?? 0;
    public ItemGradeDefinition Grade(int page) => _grades[_groups[page]];

    public override void BuildPicture(RectTransform parent, int page, bool silhouette)
    {
        ItemIcon.Create(parent, "Item", Vector2.zero, PictureSide).Show(Type(page), silhouette);
    }

    public override void BuildMiniPicture(RectTransform parent, int page, bool silhouette, float size)
    {
        ItemIcon.Create(parent, "Item", Vector2.zero, size * MiniArtRatio).Show(Type(page), silhouette);
    }

    public override int Group(int page) => _groups[page];
    public override string GroupName(int group) => _grades[group].Name;

    // 등급 판: 등급 색 바탕, 같은 색의 짙은 톤 윤곽과 글자(GameDesign 7.3)
    public override CodexTag Tag(int page)
    {
        ItemGradeDefinition grade = Grade(page);
        Color edge = UIPalette.ToneEdge(grade.Color);
        return new CodexTag(grade.Name, grade.Color, edge, UIPalette.ToneEdge(edge));
    }

    public override bool Claim(int page) => CodexTracker.ClaimItem(Type(page));
    public override int ClaimAll() => CodexTracker.ClaimAllItems();
}
