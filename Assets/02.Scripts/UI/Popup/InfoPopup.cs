using TMPro;
using UnityEngine;

// 제목과 본문만 있는 팝업. 아직 내용이 없는 메뉴(통계·업적·퀘스트)의 자리 표시용으로 쓴다.
public class InfoPopup : PopupBase
{
    [SerializeField] private TMP_Text _title;
    [SerializeField] private TMP_Text _body;

    public void SetContent(string title, string body)
    {
        if (_title != null) _title.text = title;
        if (_body != null) _body.text = body;
    }
}
