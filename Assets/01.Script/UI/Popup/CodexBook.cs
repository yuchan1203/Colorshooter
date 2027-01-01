using UnityEngine;

// 이름 왼쪽의 분류 태그(GameDesign 8.11): 글자와 판 색.
public struct CodexTag
{
    public string Text;
    public Color Fill;
    public Color Edge;
    public Color TextColor;

    public CodexTag(string text, Color fill, Color edge, Color textColor)
    {
        Text = text;
        Fill = fill;
        Edge = edge;
        TextColor = textColor;
    }
}

// 도감 하나(GameDesign 8.11 슬라임, 8.11.1 아이템). 팝업(CodexPopup)은 틀만 그리고, 페이지 수·상태·글·그림·보상은 도감마다 여기서 꺼낸다.
// 새 도감을 더하려면 이것을 잇는 클래스와 CodexKind 값을 더하고, 씬에 팝업을 하나 두어 메인 화면 메뉴 목록에 한 줄 더한다.
public abstract class CodexBook
{
    public abstract string Title { get; }          // 팝업 제목 리본·메뉴 이름
    public abstract int Count { get; }
    public abstract string UnknownText { get; }   // 모름 페이지의 설명
    public abstract string MetText { get; }       // 만남 페이지의 설명

    public abstract CodexState State(int page);
    public abstract string Name(int page);
    public abstract string Description(int page);
    public abstract int Reward(int page);

    // 분류: 미니 아이콘 묶음과 이름 왼쪽 태그가 이것을 따른다. 같은 분류의 페이지는 이어져 있어야 한 묶음이 된다.
    public abstract int Group(int page);
    public abstract string GroupName(int group);
    public abstract CodexTag Tag(int page);

    // 큰 그림. parent 가운데에 맞춰 그린다.
    public abstract void BuildPicture(RectTransform parent, int page, bool silhouette);

    // 미니 아이콘 그림. size는 미니 아이콘 판 한 변이다.
    public abstract void BuildMiniPicture(RectTransform parent, int page, bool silhouette, float size);

    public abstract bool Claim(int page);

    // 받을 수 있는 페이지를 모두 받고 합계를 돌려준다.
    public abstract int ClaimAll();

    public bool HasClaimable => FirstClaimable >= 0;

    // 보상을 받을 수 있는 첫 페이지. 없으면 -1
    public int FirstClaimable
    {
        get
        {
            for (int i = 0; i < Count; i++)
            {
                if (State(i) == CodexState.Killed) return i;
            }
            return -1;
        }
    }
}
