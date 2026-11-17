using UnityEngine;

// 필터 게이트. 플레이어 탄이 통과하면 탄 색에 게이트 색이 OR로 합쳐진다.
// 예) 빨강 탄 + 초록 게이트 → 노랑 탄. 좌우로 왕복하는 이동형도 지원한다.
public class ColorGate : MonoBehaviour
{
    [SerializeField] private SpriteRenderer _sprite;
    [SerializeField, Range(0f, 1f)] private float _alpha = 0.45f;

    private ColorType _color;
    private float _originX;
    private float _moveRange;
    private float _moveSpeed;
    private float _phase;

    public ColorType GateColor => _color;

    public void Init(ColorType color, float width, float moveRange, float moveSpeed)
    {
        _color = color;
        _moveRange = moveRange;
        _moveSpeed = moveSpeed;
        _originX = transform.position.x;

        Vector3 scale = transform.localScale;
        transform.localScale = new Vector3(width, scale.y, scale.z);

        if (_sprite == null) _sprite = GetComponent<SpriteRenderer>();
        if (_sprite != null)
        {
            Color c = color.ToColor();
            c.a = _alpha;
            _sprite.color = c;
        }
    }

    private void Update()
    {
        if (_moveRange <= 0f) return;

        _phase += Time.deltaTime * _moveSpeed;
        Vector3 position = transform.position;
        position.x = _originX + Mathf.Sin(_phase) * _moveRange;
        transform.position = position;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.TryGetComponent<Bullet>(out var bullet)) bullet.AddColor(_color);
    }
}
