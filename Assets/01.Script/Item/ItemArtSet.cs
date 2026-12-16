using System;
using UnityEngine;

// 아이템 그림 목록(GameDesign 6.2 그림). 03.Data/ItemArtSet(GameAssets에서 참조)에 종류마다 한 줄. 그림 원본은 04.Image/Items의 SVG다.
// 줄마다 물체 그림(Sprite)과 같은 모양을 조금 크게 칠한 흰 실루엣(Edge)을 둔다. 실루엣에 등급 색(ItemConfig 등급 줄)을 곱해 물체 뒤에 깔면 등급 윤곽이 된다.
[CreateAssetMenu(menuName = "ColorShooter/Item Art Set", fileName = "ItemArtSet")]
public class ItemArtSet : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public ItemType Type;
        public Sprite Sprite;
        public Sprite Edge;
    }

    [SerializeField] private Entry[] _entries;
    [SerializeField] private Sprite _shadow;
    [Tooltip("등급 반짝임(ItemGradeDefinition의 반짝임 수만큼 물체 둘레에 깜빡인다). 흰 그림에 색을 곱한다")]
    [SerializeField] private Sprite _sparkle;

    public static ItemArtSet Load() => GameAssets.ItemArt;

    public Sprite Shadow => _shadow;
    public Sprite Sparkle => _sparkle;

    // 그림이 없는 아이템은 짝인 기본 등급 아이템의 그림을 쓴다(새 아이템을 그리기 전에도 보이게).
    public Sprite Get(ItemType type) => Find(type)?.Sprite ?? Find(type.BaseItem())?.Sprite;

    public Sprite GetEdge(ItemType type)
    {
        Entry entry = Find(type);
        if (entry == null || entry.Sprite == null) entry = Find(type.BaseItem());
        return entry?.Edge;
    }

    // 이 종류의 줄(그림이 있는 줄만). 테스트가 모든 아이템에 그림이 있는지 본다.
    public Entry Find(ItemType type)
    {
        if (_entries == null) return null;
        foreach (Entry entry in _entries)
        {
            if (entry != null && entry.Type == type && entry.Sprite != null) return entry;
        }
        return null;
    }
}
