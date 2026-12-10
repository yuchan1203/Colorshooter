using System;
using UnityEngine;

// 아이템 그림 목록(GameDesign 6.2). 03.Data/ItemArtSet(GameAssets에서 참조)에 종류마다 한 줄. 그림 원본은 04.Image/Items의 SVG다.
[CreateAssetMenu(menuName = "ColorShooter/Item Art Set", fileName = "ItemArtSet")]
public class ItemArtSet : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public ItemType Type;
        public Sprite Sprite;
    }

    [SerializeField] private Entry[] _entries;
    [SerializeField] private Sprite _shadow;

    public static ItemArtSet Load() => GameAssets.ItemArt;

    public Sprite Shadow => _shadow;

    public Sprite Get(ItemType type)
    {
        if (_entries == null) return null;
        foreach (Entry entry in _entries)
        {
            if (entry != null && entry.Type == type) return entry.Sprite;
        }
        return null;
    }
}
