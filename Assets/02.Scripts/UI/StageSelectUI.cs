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

    private void Start()
    {
        ApplyTheme();
        UiAudio.AddClick(_backButton);
        if (_backButton != null) _backButton.onClick.AddListener(() => SceneManager.LoadScene(CampaignProgress.MainSceneName));
        if (_map != null) _map.Refresh();
        // 메인 화면에서 넘어왔으면 같은 곡이 이어지고, 게임 화면에서 돌아왔으면 새로 시작한다.
        MenuMusic.Play();
    }

    private void ApplyTheme()
    {
        UITheme theme = UIThemeStyle.Theme;
        if (theme == null) return;
        UIThemeStyle.SetMenuBackground();
        UIThemeStyle.StyleButton(_backButton, theme.ButtonOrange);
        if (_title != null)
        {
            _title.color = Color.white;
            UIThemeStyle.AddBacking(_title, theme.PillPurple, Color.white, 1f, new Vector4(30f, 0f, 30f, 0f));
        }
    }
}
