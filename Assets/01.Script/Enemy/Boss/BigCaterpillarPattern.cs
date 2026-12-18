using UnityEngine;

// 대왕 애벌레 슬라임(GameDesign 6.1.1): 큰 머리 뒤로 몸 마디(부품 Seg1~3)가 이어져 있다. 남은 껍질보다 하나 적게 보인다.
// 껍질이 깨질 때마다 맨 끝 마디가 떨어져 나가 2마디 애벌레(CaterpillarEnemy)가 되어 내려온다. 마디 색은 지금 껍질 색에 든 원색에서 고른다.
public class BigCaterpillarPattern : BossPattern
{
    private static readonly string[] Segments = { "Seg1", "Seg2", "Seg3" };

    public override bool Move(float dt)
    {
        int shown = Mathf.Clamp(Boss.ShellsLeft - 1, 0, Segments.Length);
        Color tint = Boss.CurrentColor.ToColor();
        for (int i = 0; i < Segments.Length; i++)
        {
            SpriteRenderer seg = Boss.Part(Segments[i]);
            if (seg == null) continue;
            seg.enabled = i < shown;
            seg.color = tint;
        }
        return false;
    }

    public override bool OnShellBroken()
    {
        // 껍질 수를 줄인 뒤 불린다: 떨어지는 마디는 새로 남은 껍질 수 - 1번째.
        int index = Mathf.Clamp(Boss.ShellsLeft - 1, 0, Segments.Length - 1);
        SpriteRenderer seg = Boss.Part(Segments[index]);
        Vector2 at = seg != null ? (Vector2)seg.transform.position : (Vector2)Boss.transform.position;
        if (Boss.Spawner == null || Boss.DropPrefab == null) return false;

        ColorType head = PickPrimary(Boss.ShellColor);
        ColorType tail = PickPrimary(Boss.ShellColor);
        Enemy spawned = Boss.Spawner.SpawnWorld(EnemyKind.Caterpillar, head, Boss.HitMode, 1f, at, Boss.DropPrefab);
        if (spawned is CaterpillarEnemy caterpillar) caterpillar.SetTail(tail);
        Juice.Split(at, head, false);
        Juice.Sfx(SfxId.CaterpillarDrop);
        return false;
    }

    private static ColorType PickPrimary(ColorType color)
    {
        var inside = new System.Collections.Generic.List<ColorType>();
        foreach (ColorType c in ColorTypeExtensions.Primaries)
            if (color.Has(c)) inside.Add(c);
        if (inside.Count == 0) inside.AddRange(ColorTypeExtensions.Primaries);
        return inside[Random.Range(0, inside.Count)];
    }
}
