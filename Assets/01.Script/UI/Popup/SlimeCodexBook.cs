using System.Collections.Generic;
using UnityEngine;

// 슬라임 도감(GameDesign 8.11). 페이지는 CodexConfig 순서이고, 분류는 적 등급(일반·엘리트·보스, 6.1)이다.
// 한 등급의 페이지는 CodexConfig에서 이어져 있어야 한 묶음이 된다(CodexTests가 확인한다).
public sealed class SlimeCodexBook : CodexBook
{
    private const float PictureUnit = 280f;   // 1유닛의 화면 크기(px)
    private const float MiniArtRatio = 0.69f; // 미니 아이콘 판에 대한 그림의 긴 변

    private static IReadOnlyList<CodexPage> Pages => CodexConfig.Instance.Pages;

    public override string Title => "슬라임 도감";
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

    public override int Group(int page) => (int)Pages[page].Kind.Grade();
    public override string GroupName(int group) => GameNames.GradeName((EnemyGrade)group);

    // 일반은 메뉴 색, 엘리트는 보상 색, 보스는 위험 색 판(GameDesign 8.11, 7.3 색 역할)
    public override CodexTag Tag(int page)
    {
        UIRoleColors colors = GameAssets.UIPalette.Get(TagRole((EnemyGrade)Group(page)));
        return new CodexTag(GroupName(Group(page)), colors.Fill, colors.Edge, colors.Text);
    }

    private static UIRole TagRole(EnemyGrade grade)
    {
        switch (grade)
        {
            case EnemyGrade.Elite: return UIRole.Reward;
            case EnemyGrade.Boss: return UIRole.Danger;
            default: return UIRole.Menu;
        }
    }

    public override bool Claim(int page) => CodexTracker.Claim(Pages[page].Id);
    public override int ClaimAll() => CodexTracker.ClaimAllSlimes();
}
