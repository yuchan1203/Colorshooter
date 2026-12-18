using UnityEngine;

// 캠페인 스테이지 슬롯. 비어 있는(null) 슬롯은 준비 중이다. StageSheetImporter가 채운다.
[CreateAssetMenu(menuName = "ColorShooter/Campaign Config", fileName = "CampaignConfig")]
public class CampaignConfig : ScriptableObject
{
    [SerializeField] private StageConfig[] _stages = new StageConfig[CampaignProgress.TotalStages];
    // 마지막으로 반영한 Docs/Data/Stages 폴더의 해시. 바뀌었을 때만 다시 만든다.
    [SerializeField] private string _sourceHash;

    public string SourceHash => _sourceHash;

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
