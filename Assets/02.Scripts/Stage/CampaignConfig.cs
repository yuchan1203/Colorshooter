using UnityEngine;

// 캠페인의 스테이지 슬롯 20개를 순서대로 가진다. 아직 제작되지 않은 슬롯은 비워 둔다(null = 준비 중).
[CreateAssetMenu(menuName = "ColorShooter/Campaign Config", fileName = "CampaignConfig")]
public class CampaignConfig : ScriptableObject
{
    [SerializeField] private StageConfig[] _stages = new StageConfig[CampaignProgress.TotalStages];

    public int SlotCount => CampaignProgress.TotalStages;

    public StageConfig GetStage(int index)
    {
        if (_stages == null || index < 0 || index >= _stages.Length) return null;
        return _stages[index];
    }

    private void OnValidate()
    {
        if (_stages != null && _stages.Length != CampaignProgress.TotalStages)
        {
            System.Array.Resize(ref _stages, CampaignProgress.TotalStages);
        }
    }
}
