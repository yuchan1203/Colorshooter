using UnityEngine;

// 초원의 수문장: 졸개를 부르는 대신 게임 영역 위쪽에 씨앗 2개를 심는다. 씨앗은 3초(적 시계) 뒤 졸개로 자라고,
// 자라기 전에는 원색 한 발로 터진다(갑옷은 흰 씨앗이라 세 발).
public class SeedPlantPattern : BossPattern
{
    private const float GrowTime = 3f;

    public override ColorType MinionColor(EnemyKind kind, ColorType planned)
    {
        if (kind == EnemyKind.Elite) return planned;
        return ColorTypeExtensions.Primaries[Random.Range(0, ColorTypeExtensions.Primaries.Count)];
    }

    public override void OnMinionSpawned(Enemy minion, int index)
    {
        // 좌우로 하나씩, 보스보다 아래(플레이어가 노릴 수 있는 높이)에 심는다.
        float x = index == 0 ? Random.Range(-1.7f, -0.4f) : Random.Range(0.4f, 1.7f);
        float y = Random.Range(1.4f, 2.4f);
        minion.transform.position = new Vector3(x, y, minion.transform.position.z);
        minion.HoldAsSeed(GrowTime, Boss.PartSprite("SeedBody"), Boss.PartSprite("SeedPattern"));
        if (index == 0) Juice.Sfx(SfxId.Split, 1.4f);
    }
}
