// 도감 팝업. 아직 내용이 없는 빈 팝업이다(제목 리본과 닫기 버튼만 있다).
public class CodexPopup : ListPopup
{
    protected override string TitleText => "도감";

    protected override void BuildList()
    {
        SetContentHeight(0f);
    }
}
