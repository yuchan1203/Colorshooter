using UnityEngine;

// 밤하늘의 수문장이 띄운 별 하나(GameDesign 6.1.1). 떠오르기 → 예고(가는 선, 레이저 레인과 같은 모양) → 발사(굵은 빔) → 사라짐.
// 빔은 별 아래로만 뻗고, 발사 중 빔 안의 플레이어만 한 번 피해를 입는다. 시간은 적 시계다.
public class StarLaser : MonoBehaviour
{
    private const float RiseTime = 0.35f;
    private const float WarnTime = 1.3f;
    private const float FireTime = 0.55f;
    private const float FadeTime = 0.3f;
    private const float Width = 0.8f;
    private const float StarSize = 0.6f;
    private const float PlayerHalfWidth = 0.3f;

    private BossEnemy _boss;
    private Transform _player;
    private SpriteRenderer _star;
    private SpriteRenderer _beam;
    private float _age;
    private bool _warned, _fired, _hit;

    public static StarLaser Create(BossEnemy boss, Transform player, Vector2 position, Sprite star)
    {
        GameObject obj = new GameObject("StarLaser");
        obj.transform.position = position;
        StarLaser laser = obj.AddComponent<StarLaser>();
        laser._boss = boss;
        laser._player = player;

        laser._star = new GameObject("Star").AddComponent<SpriteRenderer>();
        laser._star.transform.SetParent(obj.transform, false);
        laser._star.sprite = star;
        laser._star.sortingOrder = 41;
        laser._star.transform.localScale = Vector3.zero;

        laser._beam = new GameObject("Beam").AddComponent<SpriteRenderer>();
        laser._beam.transform.SetParent(obj.transform, false);
        laser._beam.sprite = ProcSprites.Square;
        laser._beam.sortingOrder = 40;
        laser._beam.enabled = false;
        return laser;
    }

    private void Update()
    {
        if (_boss == null || !_boss.IsInPlay)
        {
            Destroy(gameObject);
            return;
        }

        _age += Time.deltaTime * GameClock.EnemyScale;
        float spin = Mathf.Sin(Time.time * 3f + transform.position.x) * 12f;
        _star.transform.localRotation = Quaternion.Euler(0f, 0f, spin);

        if (_age < RiseTime)
        {
            float t = _age / RiseTime;
            _star.transform.localScale = Vector3.one * (StarSize * (1f + Mathf.Sin(t * Mathf.PI) * 0.3f) * t);
            return;
        }
        _star.transform.localScale = Vector3.one * StarSize;

        float t2 = _age - RiseTime;
        float length = transform.position.y - (PlayfieldCamera.VisibleBottom - 1f);
        _beam.transform.localPosition = new Vector3(0f, -length * 0.5f, 0f);

        if (t2 < WarnTime)
        {
            if (!_warned)
            {
                _warned = true;
                _beam.enabled = true;
                Juice.Sfx(SfxId.LaserWarn, 1.15f);
            }
            float urgency = t2 / WarnTime;
            float blink = Mathf.Sin(Time.time * Mathf.Lerp(10f, 45f, urgency)) > 0f ? 0.6f : 0.2f;
            _beam.color = new Color(1f, 0.9f, 0.35f, blink);
            _beam.transform.localScale = new Vector3(0.1f, length, 1f);
            return;
        }

        float t3 = t2 - WarnTime;
        if (t3 < FireTime)
        {
            if (!_fired)
            {
                _fired = true;
                Juice.LaserFire(transform.position.x);
            }
            float fade = Mathf.Clamp01((FireTime - t3) / FireTime / 0.25f);
            float width = Width * Mathf.Lerp(0.3f, 1f, fade);
            _beam.color = new Color(1f, 0.92f, 0.45f, 0.35f + 0.65f * fade);
            _beam.transform.localScale = new Vector3(width, length, 1f);
            if (!_hit && _player != null && _player.position.y < transform.position.y
                && Mathf.Abs(_player.position.x - transform.position.x) < width * 0.5f + PlayerHalfWidth)
            {
                _hit = true;
                HealthComponent health = _player.GetComponentInParent<HealthComponent>();
                if (health != null) health.TakeDamage(1);
            }
            return;
        }

        _beam.enabled = false;
        float t4 = (t3 - FireTime) / FadeTime;
        _star.color = new Color(1f, 1f, 1f, 1f - t4);
        _star.transform.localScale = Vector3.one * (StarSize * (1f - t4 * 0.5f));
        if (t4 >= 1f) Destroy(gameObject);
    }
}
