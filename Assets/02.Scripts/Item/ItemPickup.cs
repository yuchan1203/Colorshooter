using TMPro;
using UnityEngine;

public class ItemPickup : MonoBehaviour
{
    [SerializeField] private float _fallSpeed = 1.5f;
    [SerializeField] private float _despawnY = -6f;
    [SerializeField] private SpriteRenderer _sprite;
    [SerializeField] private TMP_Text _label;

    public static event System.Action<ItemType> Collected;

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
        if (!other.CompareTag("Player")) return;

        PlayerEffects effects = other.GetComponentInParent<PlayerEffects>();
        if (effects != null) effects.Apply(Type);
        Collected?.Invoke(Type);

        Destroy(gameObject);
    }
}
