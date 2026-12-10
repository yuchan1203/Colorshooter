using System;
using UnityEngine;

// 아이템 그림 목록(GameDesign 6.2). Resources/ItemArtSet에 종류마다 한 줄. 그림 원본은 04.Images/Items의 SVG다.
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

    private static ItemArtSet _cached;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _cached = null;

    public static ItemArtSet Load()
    {
        if (_cached == null) _cached = Resources.Load<ItemArtSet>("ItemArtSet");
        return _cached;
    }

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
