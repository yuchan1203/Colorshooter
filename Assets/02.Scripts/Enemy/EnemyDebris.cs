using UnityEngine;
using UnityEngine.Rendering;

// 적에서 떨어져 나가는 그림 조각(분열형의 반쪽, 보스의 깨진 고리). 날아가며 사라지는 꾸밈이라 실제 시간으로 움직인다.
public class EnemyDebris : MonoBehaviour
{
    private Vector2 _velocity;
    private float _spin;
    private float _duration = 0.4f;
    private float _endScale = 1f;
    private float _gravity;
    private float _age;
    private Vector3 _startScale;
    private SpriteRenderer[] _renderers;
    private Color[] _colors;
    private Material _material;
    private int _sortingLayerId;

    public static EnemyDebris Create(string name, Vector3 position, Vector3 scale, SpriteRenderer source)
    {
        GameObject obj = new GameObject(name);
        obj.transform.position = position;
        obj.transform.localScale = scale;

        SortingGroup group = obj.AddComponent<SortingGroup>();
        group.sortingLayerID = source.sortingLayerID;
        group.sortingOrder = source.sortingOrder + 1;

        EnemyDebris debris = obj.AddComponent<EnemyDebris>();
        debris._material = source.sharedMaterial;
        debris._sortingLayerId = source.sortingLayerID;
        return debris;
    }

    public SpriteRenderer AddLayer(Sprite sprite, int order, Color color)
    {
        GameObject obj = new GameObject("Layer");
        obj.transform.SetParent(transform, false);
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingLayerID = _sortingLayerId;
        renderer.sortingOrder = order;
        renderer.sharedMaterial = _material;
        renderer.color = color;
        return renderer;
    }

    // velocity·gravity는 월드 유닛/초, spin은 도/초. 끝날 때 크기는 endScale배, 투명해진다.
    public void Launch(Vector2 velocity, float spin, float duration, float endScale, float gravity = 0f)
    {
        _velocity = velocity;
        _spin = spin;
        _duration = Mathf.Max(0.05f, duration);
        _endScale = endScale;
        _gravity = gravity;
        _startScale = transform.localScale;
        _renderers = GetComponentsInChildren<SpriteRenderer>();
        _colors = new Color[_renderers.Length];
        for (int i = 0; i < _renderers.Length; i++) _colors[i] = _renderers[i].color;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _age += dt;
        float t = Mathf.Clamp01(_age / _duration);

        _velocity.y -= _gravity * dt;
        transform.position += (Vector3)(_velocity * dt);
        transform.Rotate(0f, 0f, _spin * dt);
        transform.localScale = _startScale * Mathf.Lerp(1f, _endScale, t);

        // 뒤쪽 절반에서 투명해진다.
        float alpha = 1f - Mathf.Clamp01((t - 0.5f) * 2f);
        for (int i = 0; i < _renderers.Length; i++)
        {
            Color c = _colors[i];
            c.a *= alpha;
            _renderers[i].color = c;
        }

        if (t >= 1f) Destroy(gameObject);
    }
}
