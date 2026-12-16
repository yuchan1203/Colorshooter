using System.Collections;
using UnityEngine;

// 먹은 아이템이 눌렸다 터지며 HUD 쪽으로 날아가는 연출(GameDesign 6.2). 효과 아이템은 효과 칩(왼쪽 위),
// 회복·최대 체력·방어막 효과 아이템은 오른쪽 위 체력 카드의 그 칸으로 간다. 색 지우기 아이템(물풍선·물 양동이)은 화면 전체가 터지므로 날리지 않는다. 실제 시간으로 움직인다.
public class ItemFlyer : MonoBehaviour
{
    private const float SquashTime = 0.08f;
    private const float FlyTime = 0.42f;
    private const int SortingOrder = 60;

    private static readonly Vector2 ChipViewport = new Vector2(0.16f, 0.86f);

    private SpriteRenderer _renderer;
    private Vector3 _target;
    private Vector3 _scale;

    private SpriteRenderer _edge;

    public static void Launch(ItemType type, Vector3 from)
    {
        // 화면 전체가 터지는 아이템은 날지 않는다(GameDesign 6.2 먹기).
        ItemArtSet art = ItemArtSet.Load();
        Sprite sprite = art != null ? art.Get(type) : null;
        if (type.Has(ItemEffectKind.RemoveColors) || sprite == null) return;
        Camera camera = Camera.main;
        if (camera == null) return;

        Vector3 target = Vector3.zero;
        bool toHealth = HudHealth.Current != null && HudHealth.Current.TryGetTarget(type, out target);
        if (!toHealth)
        {
            target = camera.ViewportToWorldPoint(new Vector3(ChipViewport.x, ChipViewport.y, -camera.transform.position.z));
        }
        target.z = from.z;

        GameObject go = new GameObject("ItemFlyer");
        go.transform.position = from;
        ItemFlyer flyer = go.AddComponent<ItemFlyer>();
        flyer._renderer = go.AddComponent<SpriteRenderer>();
        flyer._renderer.sprite = sprite;
        flyer._renderer.sortingOrder = SortingOrder;

        // 등급 윤곽도 함께 난다.
        Sprite edge = art.GetEdge(type);
        ItemGradeDefinition grade = type.Grade();
        if (edge != null && grade != null)
        {
            GameObject edgeObject = new GameObject("Edge");
            edgeObject.transform.SetParent(go.transform, false);
            flyer._edge = edgeObject.AddComponent<SpriteRenderer>();
            flyer._edge.sprite = edge;
            flyer._edge.color = grade.Color;
            flyer._edge.sortingOrder = SortingOrder - 1;
        }
        flyer._target = target;
        flyer._scale = Vector3.one * 0.8f;
        go.transform.localScale = flyer._scale;
    }

    private IEnumerator Start()
    {
        // 눌렸다가
        for (float t = 0f; t < SquashTime; t += Time.unscaledDeltaTime)
        {
            float k = t / SquashTime;
            transform.localScale = Vector3.Scale(_scale, new Vector3(1f + 0.35f * k, 1f - 0.3f * k, 1f));
            yield return null;
        }

        // 튀어 오르며 HUD로 날아간다(처음엔 살짝 위로, 끝에서 작아지며 흐려진다).
        Vector3 from = transform.position;
        Vector3 control = from + new Vector3(0f, 1.2f, 0f);
        for (float t = 0f; t < FlyTime; t += Time.unscaledDeltaTime)
        {
            float k = t / FlyTime;
            float e = k * k * (3f - 2f * k);
            Vector3 a = Vector3.Lerp(from, control, e);
            Vector3 b = Vector3.Lerp(control, _target, e);
            transform.position = Vector3.Lerp(a, b, e);
            transform.localScale = _scale * Mathf.Lerp(1.15f, 0.45f, e);
            float alpha = k < 0.75f ? 1f : 1f - (k - 0.75f) / 0.25f;
            _renderer.color = new Color(1f, 1f, 1f, alpha);
            if (_edge != null)
            {
                Color c = _edge.color;
                _edge.color = new Color(c.r, c.g, c.b, alpha);
            }
            yield return null;
        }
        Destroy(gameObject);
    }
}
