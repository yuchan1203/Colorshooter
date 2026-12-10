using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 고정 버튼(뒤로)만 담당한다. 노드와 스크롤은 StageMapView가 만든다.
// 진행 초기화와 개발용 전체 해금은 메인 화면 환경설정에만 둔다(초기화는 실수로 누르지 않도록 두 번 눌러 확인).
public class StageSelectUI : MonoBehaviour
{
    [SerializeField] private StageMapView _map;
    [SerializeField] private Button _backButton;
    [SerializeField] private TMP_Text _title;

    private const float TitlePadding = 40f;

    private void Start()
    {
        ApplyTheme();
        UiAudio.AddClick(_backButton);
        if (_backButton != null) _backButton.onClick.AddListener(() => SceneManager.LoadScene(CampaignProgress.MainSceneName));
        if (_map != null) _map.Refresh();
        // 메인 화면에서 넘어왔으면 같은 곡이 이어지고, 게임 화면에서 돌아왔으면 새로 시작한다.
        MenuMusic.Play();
    }

    // 제목은 메뉴 색 판 위 흰 글자, 메인으로 버튼은 돌아가기 색 판(GameDesign 7.3).
    // 메인으로 버튼의 판은 씬에 저장되어 있고, 제목 판은 글자 폭에 맞춰 여기서 만든다.
    private void ApplyTheme()
    {
        JellyStyle.SetMenuBackground(Camera.main);
        if (_backButton != null)
        {
            TMP_Text label = _backButton.GetComponentInChildren<TMP_Text>(true);
            JellyStyle.Label(label, UIRole.Back);
            JellyStyle.MakeButton(_backButton, label != null ? label.rectTransform : null);
        }
        if (_title != null)
        {
            RectTransform rect = _title.rectTransform;
            rect.sizeDelta = new Vector2(_title.GetPreferredValues(_title.text).x + TitlePadding * 2f, rect.sizeDelta.y);
            JellyStyle.Backing(_title, UIRole.Menu, new Vector4(TitlePadding, 0f, TitlePadding, 0f));
        }
    }
}
