using UnityEngine;
using UnityEngine.Rendering;

// 적의 그림 겹(GameDesign 7, 말랑 젤리)을 실행 시 붙인다. 그림은 EnemyArtSet에서 종류(Enemy.Kind)로 찾는다.
// - 몸통: 루트 SpriteRenderer의 스프라이트를 바꾼다. 색 변경·페널티 플래시(색)와 팝인·펀치·찌그러짐(루트 크기)이 그대로 몸통에 걸린다.
// - 무늬: 색이 바뀌지 않는 윤곽선·눈·반사광. 몸통 바로 위에 그린다.
// - 그림자: 공중에 뜬 적 아래 땅에 떨어지는 작은 타원. 몸통 아래에 그린다.
// SortingGroup으로 적 하나의 겹을 묶어, 적끼리 겹쳐도 뒤 적의 무늬가 앞 적 위로 비치지 않게 한다.
// 그림이 없는 종류는 지금 그림(사각형)을 그대로 둔다.
public class EnemyLook : MonoBehaviour
{
    private SpriteRenderer _pattern;
    private SpriteRenderer _shadow;

    public static EnemyLook Attach(Enemy enemy, SpriteRenderer body)
    {
        EnemyArtSet set = EnemyArtSet.Instance;
        if (set == null || body == null) return null;

        EnemyArtSet.Entry entry = set.Find(enemy.Kind);
        if (entry == null) return null;

        EnemyLook look = enemy.gameObject.AddComponent<EnemyLook>();
        look.Build(entry, set, body);
        return look;
    }

    private void Build(EnemyArtSet.Entry entry, EnemyArtSet set, SpriteRenderer body)
    {
        body.sprite = entry.Body;

        SortingGroup group = gameObject.GetComponent<SortingGroup>();
        if (group == null) group = gameObject.AddComponent<SortingGroup>();
        group.sortingLayerID = body.sortingLayerID;
        group.sortingOrder = body.sortingOrder;

        if (entry.Pattern != null)
        {
            _pattern = NewLayer("Pattern", entry.Pattern, body, 1);
        }

        if (set.Shadow != null)
        {
            _shadow = NewLayer("Shadow", set.Shadow, body, -1);
            _shadow.transform.localPosition = new Vector3(0f, -set.ShadowOffset, 0f);
        }
    }

    private SpriteRenderer NewLayer(string name, Sprite sprite, SpriteRenderer body, int orderOffset)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = body.sortingLayerID;
        renderer.sortingOrder = body.sortingOrder + orderOffset;
        renderer.sharedMaterial = body.sharedMaterial;
        return renderer;
    }
}
