using UnityEngine;

// 언덕의 수문장의 꿀방울 방패 하나(GameDesign 6.1.1). 보스 몸 앞을 좌우로 오가며 내 탄을 막는다.
// 맞으면 적과 같은 타격 규칙으로 색이 바뀌고, 색이 다 빠지면 터졌다가 5초(적 시계) 뒤 새 색으로 다시 생긴다.
public class HoneyDrop : MonoBehaviour
{
    private const float RespawnTime = 5f;
    private const float Size = 0.55f;
    private static readonly ColorType[] Colors =
        { ColorType.Red, ColorType.Green, ColorType.Blue, ColorType.Yellow, ColorType.Cyan, ColorType.Magenta };

    private BossEnemy _boss;
    private SpriteRenderer _body;
    private SpriteRenderer _pattern;
    private CircleCollider2D _collider;
    private float _phase;
    private float _respawnTimer;
    private float _pop;

    public ColorType CurrentColor { get; private set; }
    public bool Alive => _respawnTimer <= 0f;

    public static HoneyDrop Create(BossEnemy boss, float phase, Sprite body, Sprite pattern)
    {
        GameObject obj = new GameObject("HoneyDrop");
        HoneyDrop drop = obj.AddComponent<HoneyDrop>();
        drop._boss = boss;
        drop._phase = phase;
        SpriteRenderer bossRenderer = boss.GetComponent<SpriteRenderer>();
        int layer = bossRenderer != null ? bossRenderer.sortingLayerID : 0;
        drop._body = Layer(obj.transform, "Body", body, layer, 30);
        drop._pattern = Layer(obj.transform, "Pattern", pattern, layer, 31);
        drop._collider = obj.AddComponent<CircleCollider2D>();
        drop._collider.isTrigger = true;
        drop._collider.radius = 0.5f;
        obj.transform.localScale = Vector3.one * Size;
        drop.Spawn();
        drop.Follow();
        return drop;
    }

    private static SpriteRenderer Layer(Transform parent, string name, Sprite sprite, int sortingLayer, int order)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        SpriteRenderer r = obj.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingLayerID = sortingLayer;
        r.sortingOrder = order;
        return r;
    }

    private void Spawn()
    {
        _respawnTimer = 0f;
        _pop = 0.25f;
        SetColor(Colors[Random.Range(0, Colors.Length)]);
        SetVisible(true);
    }

    private void SetColor(ColorType color)
    {
        CurrentColor = color;
        if (_body != null) _body.color = color.ToColor();
    }

    private void SetVisible(bool visible)
    {
        if (_body != null) _body.enabled = visible;
        if (_pattern != null) _pattern.enabled = visible;
        _collider.enabled = visible;
    }

    // 플레이어 탄이 닿았을 때(Bullet이 부른다). 탄은 언제나 막힌다.
    public void Hit(ColorType bullet, bool wild)
    {
        if (!Alive) return;
        ColorType next = wild ? ColorType.None : CurrentColor.Apply(bullet, GameRules.Effective(_boss != null ? _boss.HitMode : HitMode.Toggle));
        if (next == ColorType.None)
        {
            Juice.BulletCancel(transform.position, CurrentColor);
            Juice.Sfx(SfxId.Split, 0.8f);
            _respawnTimer = RespawnTime;
            SetVisible(false);
            return;
        }
        Juice.Sfx(SfxId.Deflect, 1.2f);
        Juice.EnemyHit(transform.position, next);
        _pop = 0.15f;
        SetColor(next);
    }

    // 터뜨리며 지운다(무지개의 주인이 다음 단계로 넘어갈 때).
    public void Retire()
    {
        if (Alive) Juice.BulletCancel(transform.position, CurrentColor);
        Destroy(gameObject);
    }

    private void Update()
    {
        if (_boss == null || !_boss.IsInPlay)
        {
            if (Alive) Juice.BulletCancel(transform.position, CurrentColor);
            Destroy(gameObject);
            return;
        }

        float dt = Time.deltaTime * GameClock.EnemyScale;
        _phase += dt * 1.6f;
        if (!Alive)
        {
            _respawnTimer -= dt;
            if (_respawnTimer <= 0f) Spawn();
        }
        Follow();

        _pop = Mathf.Max(0f, _pop - Time.deltaTime);
        float wobble = 1f + Mathf.Sin(Time.time * 7f + _phase) * 0.04f + _pop * 1.2f;
        transform.localScale = new Vector3(Size * wobble, Size / wobble, 1f);
    }

    // 보스 몸 바로 아래에서 좌우로 오간다(둘은 반 바퀴 어긋나 서로 엇갈린다).
    private void Follow()
    {
        if (_boss == null) return;
        float radius = 0.47f * _boss.transform.lossyScale.x;
        Vector3 center = _boss.transform.position;
        transform.position = new Vector3(center.x + Mathf.Sin(_phase) * radius * 1.1f, center.y - radius - 0.3f, 0f);
    }
}
