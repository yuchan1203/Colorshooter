using System;
using UnityEngine;
using UnityEngine.InputSystem;

// 게임 화면의 일시정지와 키보드 단축키. 일시정지하면 시간을 멈추고 일시정지 팝업을 연다(열고 닫는 소리도 여기서 낸다).
// 판이 끝난 뒤(결과 화면)에는 일시정지하지 않고, 키가 결과 팝업의 버튼처럼 다시 도전·스테이지 선택·다음 스테이지로 보낸다.
public class StagePause
{
    private readonly GameHUD _hud;
    private readonly Func<GameState> _state;
    private readonly Action _nextStage;

    public bool IsPaused { get; private set; }

    public StagePause(GameHUD hud, Func<GameState> state, Action nextStage)
    {
        _hud = hud;
        _state = state;
        _nextStage = nextStage;
    }

    // 판이 끝난 뒤(결과 화면)에는 일시정지하지 않는다.
    public void Request()
    {
        if (IsPaused || !InPlay) return;
        Set(true);
    }

    public void Set(bool paused)
    {
        if (IsPaused == paused) return;

        IsPaused = paused;
        Time.timeScale = paused ? 0f : 1f;
        UiAudio.Play(paused ? SfxId.UiPause : SfxId.UiResume);

        if (paused) _hud.PausePanel.Show();
        else _hud.PausePanel.Hide();
    }

    // StageManager가 매 프레임 부른다.
    public void HandleKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (IsPaused)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) Set(false);
            else if (keyboard.rKey.wasPressedThisFrame) StageNavigation.Retry();
            else if (keyboard.qKey.wasPressedThisFrame) StageNavigation.ToStageSelect();
            return;
        }

        if (InPlay)
        {
            if (keyboard.escapeKey.wasPressedThisFrame) Request();
            return;
        }

        if (keyboard.rKey.wasPressedThisFrame) StageNavigation.Retry();
        else if (keyboard.escapeKey.wasPressedThisFrame) StageNavigation.ToStageSelect();
        else if (keyboard.nKey.wasPressedThisFrame) _nextStage();
    }

    // 인트로·플레이 중(아직 판이 끝나지 않음)
    private bool InPlay => _state() is GameState.Intro or GameState.Playing;
}
