using UnityEngine.Events;

// 개발자 모드(GameSettings.DevMode)의 DEV 창: 즉시 클리어 버튼과 진행 속도·실력 지표 표시.
// 환경설정의 개발자 묶음에서 버튼과 표시를 따로 끌 수 있다. 클리어 처리 자체는 StageManager가 한다.
public class StageDevTools
{
    private const float PaceRefresh = 0.25f;

    private readonly GameHUD _hud;
    private readonly StagePacing _pacing;
    private readonly bool _showPace;
    private float _paceTimer;

    public StageDevTools(GameHUD hud, StagePacing pacing, UnityAction clearStage)
    {
        _hud = hud;
        _pacing = pacing;
        hud.SetDevClearVisible(GameSettings.DevMode && GameSettings.DevClearButton);
        UiAudio.AddClick(hud.DevClearButton);
        hud.DevClearButton.onClick.AddListener(clearStage);
        _showPace = GameSettings.DevMode && GameSettings.DevPaceDisplay;
    }

    // 플레이 중 매 프레임: 진행 속도와 실력 지표를 0.25초마다 갱신해 보여 준다.
    public void Tick(float dt)
    {
        if (!_showPace) return;

        _paceTimer -= dt;
        if (_paceTimer > 0f) return;

        _paceTimer = PaceRefresh;
        _hud.SetDevPace(_pacing.DevLabel());
    }

    // 판이 끝나면 DEV 창을 숨긴다.
    public void Hide()
    {
        _hud.SetDevClearVisible(false);
        _hud.SetDevPace(null);
    }
}
