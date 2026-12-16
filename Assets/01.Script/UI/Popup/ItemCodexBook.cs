using System.Collections.Generic;
using UnityEngine;

// 아이템 도감 탭(GameDesign 8.11.1). 페이지는 ItemConfig의 등급 순서대로, 등급 안에서는 아이템 줄 순서다.
// 미니 아이콘은 등급마다 한 줄이라 줄이 곧 등급이다. 아이템·등급 줄을 더하고 빼면 페이지도 따라 바뀐다.
public sealed class ItemCodexBook : CodexBook
{
    private const float PictureSide = 400f;   // 큰 그림의 한 변(물체는 그 안에 여백을 두고 그려져 있다)
    private const float MiniArtRatio = 1f;    // 미니 아이콘 판에 대한 그림 한 변

    private readonly List<ItemDefinition> _pages = new List<ItemDefinition>();
    private readonly List<int> _rows = new List<int>();
    private readonly List<int> _columns = new List<int>();
    private readonly List<int> _rowLengths = new List<int>();

    public ItemCodexBook()
    {
        ItemConfig config = ItemConfig.Instance;
        foreach (ItemGradeDefinition grade in config.Grades)
        {
            if (grade == null) continue;
            int column = 0;
            foreach (ItemDefinition item in config.Items)
            {
                if (item == null || item.Grade != grade.Id) continue;
                _pages.Add(item);
                _rows.Add(_rowLengths.Count);
                _columns.Add(column++);
            }
            if (column > 0) _rowLengths.Add(column);
        }
    }

    public override string TabName => "아이템";
    public override int Count => _pages.Count;
    public override string UnknownText => CodexPopup.ItemUnknownText;
    public override string MetText => CodexPopup.ItemMetText;

    public ItemType Type(int page) => _pages[page].Type;

    public override CodexState State(int page) => CodexTracker.ItemState(Type(page));
    public override string Name(int page) => _pages[page].Name;
    public override string Description(int page) => _pages[page].Description;
    public override int Reward(int page) => Grade(page)?.CodexReward ?? 0;
    public override ItemGradeDefinition Grade(int page) => Type(page).Grade();

    public override void BuildPicture(RectTransform parent, int page, bool silhouette)
    {
        ItemIcon.Create(parent, "Item", Vector2.zero, PictureSide).Show(Type(page), silhouette);
    }

    public override void BuildMiniPicture(RectTransform parent, int page, bool silhouette, float size)
    {
        ItemIcon.Create(parent, "Item", Vector2.zero, size * MiniArtRatio).Show(Type(page), silhouette);
    }

    public override int Row(int page) => _rows[page];
    public override int Column(int page) => _columns[page];
    public override int RowLength(int row) => row < _rowLengths.Count ? _rowLengths[row] : 0;

    public override bool Claim(int page) => CodexTracker.ClaimItem(Type(page));
}
