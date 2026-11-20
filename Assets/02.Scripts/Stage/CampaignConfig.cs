using UnityEngine;

// 스테이지 슬롯 20개. 비어 있는(null) 슬롯은 준비 중이다.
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
