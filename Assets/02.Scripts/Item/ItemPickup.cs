using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    [SerializeField] private float _fallSpeed = 1.5f;
    [SerializeField] private float _despawnY = -6f;
    [SerializeField] private SpriteRenderer _sprite;
    [SerializeField] private TMP_Text _label;

    public static event System.Action<ItemType> Collected;

    private static readonly List<ItemPickup> _all = new List<ItemPickup>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _all.Clear();

    private const float VanishTime = 0.35f;
    private bool _vanishing;

    // 클리어하면 화면의 아이템은 흐려지며 사라진다. 자동으로 먹지 않는다(업적 '맨손'은 아이템 0개 조건).
    public static void VanishAll()
    {
        for (int i = _all.Count - 1; i >= 0; i--)
        {
            if (_all[i] != null) _all[i].Vanish();
        }
    }

    private void OnEnable() => _all.Add(this);

    private void OnDisable() => _all.Remove(this);

    private void Vanish()
    {
        if (_vanishing) return;
        _vanishing = true;
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>()) col.enabled = false;
        StartCoroutine(VanishRoutine());
    }

    private IEnumerator VanishRoutine()
    {
        Color sprite = _sprite != null ? _sprite.color : Color.white;
        Color label = _label != null ? _label.color : Color.white;
        Vector3 scale = transform.localScale;
        for (float t = 0f; t < VanishTime; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / VanishTime;
            if (_sprite != null) _sprite.color = new Color(sprite.r, sprite.g, sprite.b, sprite.a * k);
            if (_label != null) _label.color = new Color(label.r, label.g, label.b, label.a * k);
            transform.localScale = scale * Mathf.Lerp(0.7f, 1f, k);
            yield return null;
        }
        Destroy(gameObject);
    }

    public ItemType Type { get; private set; }

    public void Init(ItemType type)
    {
        Type = type;
        if (_sprite != null) _sprite.color = type.ToColor();
        if (_label != null) _label.text = type.ToLabel();
    }

    private void Update()
    {
        transform.Translate(Vector3.down * (_fallSpeed * Time.deltaTime), Space.World);
        if (transform.position.y < _despawnY) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (_vanishing || !other.CompareTag("Player")) return;

        PlayerEffects effects = other.GetComponentInParent<PlayerEffects>();
        if (effects != null) effects.Apply(Type);
        Collected?.Invoke(Type);

        Destroy(gameObject);
    }
}
