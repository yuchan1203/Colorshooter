using UnityEngine;

// 도감 팝업의 탭 하나(GameDesign 8.11 슬라임, 8.11.1 아이템). 팝업(CodexPopup)은 틀만 그리고, 페이지 수·상태·글·그림·보상은 탭마다 여기서 꺼낸다.
// 새 도감을 더하려면 이것을 잇는 클래스를 만들어 CodexPopup의 탭 목록에 더한다.
public abstract class CodexBook
{
    public abstract string TabName { get; }
    public abstract int Count { get; }
    public abstract string UnknownText { get; }   // 모름 페이지의 설명
    public abstract string MetText { get; }       // 만남 페이지의 설명

    public abstract CodexState State(int page);
    public abstract string Name(int page);
    public abstract string Description(int page);
    public abstract int Reward(int page);

    // 이름 옆 등급 판. 등급이 없는 도감은 null
    public virtual ItemGradeDefinition Grade(int page) => null;

    // 큰 그림. parent 가운데에 맞춰 그린다.
    public abstract void BuildPicture(RectTransform parent, int page, bool silhouette);

    // 미니 아이콘 그림. size는 미니 아이콘 판 한 변이다.
    public abstract void BuildMiniPicture(RectTransform parent, int page, bool silhouette, float size);

    // 미니 아이콘의 줄과 그 줄에서의 자리
    public abstract int Row(int page);
    public abstract int Column(int page);
    public abstract int RowLength(int row);

    public abstract bool Claim(int page);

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
