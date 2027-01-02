using System;
using UnityEngine;

// 스테이지 지도 장식 그림 목록(GameDesign 5.2). 03.Data/StageMapArtSet(GameAssets에서 참조)에 땅색 지역마다 한 줄.
// 그림은 04.Image/StageMap의 PNG이고 Tools/background-svg.py가 만든다. 줄이 없는 지역은 예전 장식(타원 언덕·색 점)으로 그린다.
[CreateAssetMenu(menuName = "ColorShooter/Stage Map Art Set", fileName = "StageMapArtSet")]
public class StageMapArtSet : ScriptableObject
{
    // 그림은 지도 표시 크기의 2배로 굽고, 바닥 선은 그림 아래 끝에서 22만큼 위다(Tools/background-svg.py의 MAP_BASE).
    public const float PixelsPerUnit = 2f;
    public const float GroundInset = 22f;

    [Serializable]
    public class Region
    {
        [Tooltip("땅색 지역 번호(0 해변, 1 초원, 2 꿀빛 언덕, 3 하늘, 4 무지개 하늘)")]
        public int Theme;
        [Tooltip("무리의 중심이 되는 키 큰 것(나무)")]
        public Sprite[] Large;
        [Tooltip("큰 것 옆에 놓는 것(바위, 덤불)")]
        public Sprite[] Medium;
        [Tooltip("땅에 흩는 작은 것(꽃, 풀, 조개)")]
        public Sprite[] Small;

        public Sprite[] Tier(int tier) => tier == 0 ? Large : tier == 1 ? Medium : Small;
    }

    [SerializeField] private Region[] _regions;

    public Region[] Regions => _regions;

    public Region Find(int theme)
    {
        if (_regions == null) return null;
        foreach (Region region in _regions)
        {
            if (region != null && region.Theme == theme) return region;
        }
        return null;
    }

    public static Vector2 SizeOf(Sprite sprite) => sprite.rect.size / PixelsPerUnit;
}
