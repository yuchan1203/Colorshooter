using UnityEngine;

// 보스의 껍질 그림(GameDesign 7.2): 남은 껍질 수만큼 몸을 감싸고 천천히 도는 고리와 무적 중에 반짝이는 별빛. 꾸밈이라 실제 시간으로 돈다.
public class BossShellRings
{
    public const int Max = 3;

    // 별빛 자리(1유닛 기준)와 크기
    private static readonly Vector3[] SparkSpots =
    {
        new Vector3(-0.36f, 0.38f, 1f), new Vector3(0.38f, 0.19f, 0.78f),
        new Vector3(-0.21f, -0.32f, 0.67f), new Vector3(0.32f, -0.32f, 0.89f)
    };

    private readonly EnemyLook _look;
    private readonly SpriteRenderer _body;
    private readonly SpriteRenderer[] _rings = new SpriteRenderer[Max];   // 안쪽부터 Ring1·2·3
    private SpriteRenderer[] _sparks;

    // 그림이 없는 보스면 look이 null이고, 그때는 아무것도 그리지 않는다.
    public BossShellRings(EnemyLook look, SpriteRenderer body)
    {
        _look = look;
        _body = body;
    }

    public void Create(int count)
    {
        if (_look == null) return;

        if (_sparks != null)
        {
            foreach (SpriteRenderer spark in _sparks)
            {
                if (spark != null) Object.Destroy(spark.gameObject);
            }
        }

        for (int i = 0; i < Max; i++)
        {
            if (_rings[i] != null) Object.Destroy(_rings[i].gameObject);
            _rings[i] = i < count ? _look.NewPart("Ring" + (i + 1)) : null;
        }

        _sparks = new SpriteRenderer[SparkSpots.Length];
        for (int i = 0; i < SparkSpots.Length; i++)
        {
            _sparks[i] = _look.NewPart("Spark");
            if (_sparks[i] == null) continue;
            _sparks[i].transform.localPosition = new Vector3(SparkSpots[i].x, SparkSpots[i].y, 0f);
            _sparks[i].enabled = false;
        }
    }

    // 껍질이 깨지면 바깥 고리가 떨어져 나간다. left는 깨진 뒤 남은 껍질 수다.
    public void DropOuter(int left)
    {
        if (left < 0 || left >= Max || _rings[left] == null) return;

        SpriteRenderer ring = _rings[left];
        _rings[left] = null;
        EnemyDebris debris = EnemyDebris.Create("FallingRing", ring.transform.position, _body.transform.lossyScale, _body);
        SpriteRenderer copy = debris.AddLayer(ring.sprite, 0, ring.color);
        copy.transform.rotation = ring.transform.rotation;
        debris.Launch(new Vector2(0f, -0.6f), 0f, 0.7f, 1.3f, 5f);
        Object.Destroy(ring.gameObject);
    }

    // 고리는 안쪽과 바깥이 반대로 돈다.
    public void Tick(bool invulnerable)
    {
        for (int i = 0; i < Max; i++)
        {
            if (_rings[i] == null) continue;
            float speed = i % 2 == 0 ? -360f / 14f : 360f / 18f;
            _rings[i].transform.Rotate(0f, 0f, speed * Time.deltaTime);
        }

        if (_sparks == null) return;
        for (int i = 0; i < _sparks.Length; i++)
        {
            SpriteRenderer spark = _sparks[i];
            if (spark == null) continue;
            spark.enabled = invulnerable;
            if (!invulnerable) continue;

            float wave = 0.5f + 0.5f * Mathf.Sin((Time.time + i * 0.2f) * Mathf.PI / 0.7f);
            spark.transform.localScale = Vector3.one * (SparkSpots[i].z * Mathf.Lerp(0.3f, 1f, wave));
            spark.color = new Color(1f, 1f, 1f, Mathf.Lerp(0.2f, 1f, wave));
        }
    }
}
