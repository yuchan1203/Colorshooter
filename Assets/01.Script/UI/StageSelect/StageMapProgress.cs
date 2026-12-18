using UnityEngine;

// 지도 노드를 지금 진행 상태에 맞춰 칠하는 규칙. 스테이지 선택 지도와 막 공개 연출이 같이 쓴다.
public static class StageMapProgress
{
    // 현재 도전할 스테이지: 아직 깨지 않은 첫 스테이지 (준비 중이면 마지막 제작 스테이지)
    public static int FocusIndex(CampaignConfig campaign)
    {
        int focus = Mathf.Min(CampaignProgress.ClearedCount, CampaignProgress.TotalStages - 1);
        while (focus > 0 && (campaign == null || campaign.GetStage(focus) == null)) focus--;
        return focus;
    }

    public static void Apply(StageMapNode node, CampaignConfig campaign, int focusIndex)
    {
        StageConfig stage = campaign != null ? campaign.GetStage(node.Index) : null;
        bool ready = stage != null;
        bool unlocked = ready && CampaignProgress.IsUnlocked(node.Index);
        bool cleared = unlocked && CampaignProgress.IsCleared(node.Index);
        int stars = cleared ? CampaignProgress.GetStars(node.Index) : 0;
        node.Apply(ready, unlocked, cleared, stars, node.Index == focusIndex);
    }
}
