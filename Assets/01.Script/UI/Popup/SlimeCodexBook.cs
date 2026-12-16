using System.Collections.Generic;
using UnityEngine;

// 슬라임 도감 탭(GameDesign 8.11). 페이지는 CodexConfig 순서, 미니 아이콘은 두 줄(8개 + 나머지)이다.
public sealed class SlimeCodexBook : CodexBook
{
    private const float PictureUnit = 250f;   // 1유닛의 화면 크기(px)
    private const float MiniArtRatio = 0.69f; // 미니 아이콘 판에 대한 그림의 긴 변
    private const int FirstRow = 8;

    private static IReadOnlyList<CodexPage> Pages => CodexConfig.Instance.Pages;

    public override string TabName => "슬라임";
    public override int Count => Pages.Count;
    public override string UnknownText => CodexPopup.UnknownText;
    public override string MetText => CodexPopup.MetText;

    public override CodexState State(int page) => CodexTracker.State(Pages[page].Id);
    public override string Name(int page) => Pages[page].Name;
    public override string Description(int page) => Pages[page].Description;
    public override int Reward(int page) => GoldRewardConfig.Instance.CodexReward;

    public override void BuildPicture(RectTransform parent, int page, bool silhouette)
    {
        CodexPicture.Build(parent, Pages[page], PictureUnit * Pages[page].Scale, silhouette);
    }

    // 보스의 미니 아이콘은 껍질 고리를 빼고 몸만 그린다(8.11).
    public override void BuildMiniPicture(RectTransform parent, int page, bool silhouette, float size)
    {
        CodexPage codexPage = Pages[page];
        CodexPicture.Build(parent, codexPage, size * MiniArtRatio / CodexPicture.Extent(codexPage, rings: false), silhouette, rings: false);
    }

    public override int Row(int page) => page < FirstRow ? 0 : 1;
    public override int Column(int page) => page < FirstRow ? page : page - FirstRow;
    public override int RowLength(int row) => row == 0 ? Mathf.Min(Count, FirstRow) : Mathf.Max(0, Count - FirstRow);

    public override bool Claim(int page) => CodexTracker.Claim(Pages[page].Id);
}
