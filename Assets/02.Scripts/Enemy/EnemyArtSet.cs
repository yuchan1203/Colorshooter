using System;
using System.Collections.Generic;
using UnityEngine;

// 적 종류별 그림 목록(Resources/EnemyArtSet). EnemyLook이 적의 종류(Enemy.Kind)로 찾아 붙인다.
// 그림은 프리팹에 넣지 않으므로 빌더가 프리팹을 다시 만들어도 그대로다. 새 종류의 그림은 여기에 한 줄을 더한다.
// 그림 원본은 Assets/04.Images/Enemies의 SVG다(텍스처 스프라이트로 가져온다, 1유닛 기준).
[CreateAssetMenu(fileName = "EnemyArtSet", menuName = "ColorShooter/Enemy Art Set")]
public class EnemyArtSet : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public EnemyKind Kind;
        [Tooltip("현재 색을 곱하는 몸통. 흰 바탕에 음영은 회색으로 그린다.")]
        public Sprite Body;
        [Tooltip("색이 바뀌지 않는 무늬(윤곽선, 눈, 반사광).")]
        public Sprite Pattern;
    }

    [SerializeField] private Sprite _shadow;
    [Tooltip("그림자를 몸통 중심에서 얼마나 아래에 둘지(1유닛 기준, 적 배율을 따른다).")]
    [SerializeField] private float _shadowOffset = 0.72f;
    [SerializeField] private List<Entry> _entries = new List<Entry>();

    private static EnemyArtSet _instance;
    private static bool _loaded;

    // 도메인 리로드가 꺼져 있어 플레이를 다시 시작할 때 캐시를 지운다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _loaded = false;
    }

    public static EnemyArtSet Instance
    {
        get
        {
            if (!_loaded)
            {
                _loaded = true;
                _instance = Resources.Load<EnemyArtSet>("EnemyArtSet");
            }
            return _instance;
        }
    }

    public Sprite Shadow => _shadow;
    public float ShadowOffset => _shadowOffset;

    public Entry Find(EnemyKind kind)
    {
        foreach (Entry entry in _entries)
        {
            if (entry.Kind == kind && entry.Body != null) return entry;
        }
        return null;
    }
}
