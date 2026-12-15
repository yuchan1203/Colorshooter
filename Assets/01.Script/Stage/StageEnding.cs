using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 판이 끝난 뒤의 연출(GameDesign 7). 클리어면 마지막 처치 자리에 피니시 히트스톱을 준 뒤 플레이어가 달려 나가고,
// 게임오버면 시간을 멈추고 플레이어가 쓰러진 뒤 결과 팝업을 띄운다. 결과 팝업 연출이 끝나면 새로 이룬 목표를 알린다.
// 언제 끝나는지와 판 상태·정산은 StageManager가 정하고, 코루틴은 StageManager에서 돈다.
public class StageEnding
{
    private const float RunOutTime = 0.9f;
    // 마지막 처치 → 피니시 히트스톱 → 달려 나가기 → 결과 팝업(실제 시간). 보스는 터지는 연출이 커서 팝업을 조금 늦춘다.
    private const float FinishHold = 0.12f;
    private const float ClearPopupDelay = 0.45f;
    private const float BossClearPopupDelay = 0.8f;
    private const float GameOverPopupDelay = 0.8f;

    private readonly MonoBehaviour _host;
    private readonly GameHUD _hud;
    private readonly StageResultPanel _resultPanel;
    private readonly GoalToastQueue _goalToasts;
    private readonly PlayerLook _playerLook;
    private readonly StageScore _score;
    private readonly string _stageTitle;

    public StageEnding(MonoBehaviour host, GameHUD hud, StageResultPanel resultPanel, GoalToastQueue goalToasts,
        PlayerLook playerLook, StageScore score, string stageTitle)
    {
        _host = host;
        _hud = hud;
        _resultPanel = resultPanel;
        _goalToasts = goalToasts;
        _playerLook = playerLook;
        _score = score;
        _stageTitle = stageTitle;
    }

    // 클리어한 순간: 마지막 처치 자리에 피니시 히트스톱을 주고, 남은 적 탄·아이템을 치운 뒤 클리어 소리를 낸다.
    public void Finish(bool campaignClear)
    {
        Juice.StageFinish(_score.LastKillPos, _score.HasLastKill, _score.FinishBig);
        EnemyBullet.FizzleAll();
        ItemPickup.VanishAll();
        Juice.StageClear(campaignClear);
    }

    // 클리어 정산 뒤 결과 팝업을 늦게 띄운다.
    public void ShowClear(StageSettlement.Result settlement, bool campaignClear, bool hasNext)
    {
        string title = campaignClear ? "CAMPAIGN CLEAR!" : "STAGE CLEAR!";
        string subtitle = campaignClear ? "모든 색을 되찾았습니다" : _stageTitle;
        _host.StartCoroutine(ShowClearLater(title, subtitle, settlement.Stage, settlement.Gold.Total, hasNext,
            settlement.NewGoals, _score.FinishBig));
    }

    // 게임오버 정산 뒤 시간을 멈추고 플레이어를 쓰러뜨린 다음 결과 팝업을 늦게 띄운다.
    public void ShowGameOver(StageSettlement.Result settlement)
    {
        if (_playerLook != null) _playerLook.Fall();
        Time.timeScale = 0f;
        _host.StartCoroutine(ShowGameOverLater(settlement.Gold.Total, settlement.NewGoals));
    }

    // 피니시 히트스톱 뒤 플레이어가 달려 나가기 시작하고, 달려 나가는 중에 결과 팝업을 띄운다(실제 시간으로 잰다).
    private IEnumerator ShowClearLater(string title, string subtitle, StageResult result, int gold, bool hasNext,
        IReadOnlyList<GoalAchievement> newGoals, bool boss)
    {
        yield return new WaitForSecondsRealtime(FinishHold);
        if (_playerLook != null) _playerLook.RunOut(RunOutTime);
        yield return new WaitForSecondsRealtime((boss ? BossClearPopupDelay : ClearPopupDelay) - FinishHold);
        if (_resultPanel != null)
        {
            _resultPanel.ShowClear(title, subtitle, result.Stars, _score.Score, result.IsNewBest, result.BestScore, gold, hasNext);
        }
        else
        {
            _hud.ShowCenter($"{title}\n점수 {_score.Score}\n\nR 다시 도전\nEsc 스테이지 선택");
        }

        if (_goalToasts != null) _goalToasts.Enqueue(newGoals, ResultSequencePlaying);
    }

    // 시간이 멈춘 화면에서 플레이어가 쓰러지는 것을 보인 뒤 결과 팝업을 띄운다(실제 시간으로 기다린다).
    private IEnumerator ShowGameOverLater(int gold, IReadOnlyList<GoalAchievement> newGoals)
    {
        yield return new WaitForSecondsRealtime(GameOverPopupDelay);
        if (_resultPanel != null) _resultPanel.ShowGameOver(_stageTitle, _score.Score, gold);
        else _hud.ShowCenter($"GAME OVER\n점수 {_score.Score}\n\nR 같은 스테이지 다시 도전\nEsc 스테이지 선택");
        if (_goalToasts != null) _goalToasts.Enqueue(newGoals, ResultSequencePlaying);
    }

    // 목표 알림은 결과 팝업의 별·골드·최고 기록 연출이 끝난 뒤 띄워 소리가 겹치지 않게 한다.
    private bool ResultSequencePlaying() => _resultPanel != null && _resultPanel.IsPlayingSequence;
}
