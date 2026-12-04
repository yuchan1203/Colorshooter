using UnityEngine;

// 게임 화면 HUD의 체력 하트. 잃은 하트는 어두운 빈 하트로 남는다. 맞으면 하트가 깨지듯 흔들리고, 회복하면 차오른다.
// 방어막이 있으면 하트 앞(왼쪽)에 방패가 붙고, 카드는 오른쪽 끝을 기준으로 왼쪽으로 넓어진다.
// 히트스톱·일시정지와 무관하게 보이도록 연출은 실제 시간으로 돈다.
public class HudHealth : MonoBehaviour
{
    private const float HeartSize = 70f;
    private const float Gap = 10f;
    private const float Padding = 22f;
    private const float BreakDuration = 0.45f;
    private const float FillDuration = 0.35f;

    public static readonly Color FullColor = new Color(1f, 0.38f, 0.46f);
    private static readonly Color EmptyColor = new Color(0.22f, 0.28f, 0.48f, 0.95f);
    private static readonly Color ShieldColor = new Color(0.72f, 0.9f, 1f);

    private HealthComponent _health;
    private RectTransform _card;
    private IconGraphic[] _hearts;
    private IconGraphic _shield;
    private float[] _animTime;
    private bool[] _breaking;
    private float _shieldAnim;
    private int _shownHealth = -1;
    private bool _shownShield;

    public float MinWidth { get; set; }

    public void Build(HealthComponent health, RectTransform card)
    {
        _health = health;
        _card = card;
        int max = health != null ? health.MaxHealth : 3;

        _hearts = new IconGraphic[max];
        _animTime = new float[max];
        _breaking = new bool[max];
        for (int i = 0; i < max; i++)
        {
            _hearts[i] = NewIcon($"Heart{i}", IconGraphic.Shape.Heart);
            _animTime[i] = -1f;
        }

        _shield = NewIcon("Shield", IconGraphic.Shape.Shield);
        _shield.color = ShieldColor;
        _shield.gameObject.SetActive(false);
        _shieldAnim = -1f;

        Refresh(true);
    }

    private IconGraphic NewIcon(string name, IconGraphic.Shape shape)
    {
        IconGraphic icon = MapUi.New<IconGraphic>(name, _card);
        icon.IconShape = shape;
        icon.raycastTarget = false;
        RectTransform rect = icon.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(HeartSize, HeartSize);
        return icon;
    }

    // 하트는 왼쪽부터 차 있고 오른쪽 하트가 먼저 빈다. 카드는 오른쪽 끝에 붙어 있어 방패가 생기면 왼쪽으로 넓어진다.
    private void Layout()
    {
        int count = _hearts.Length;
        for (int i = 0; i < count; i++)
        {
            float x = -Padding - HeartSize * 0.5f - (count - 1 - i) * (HeartSize + Gap);
            _hearts[i].rectTransform.anchoredPosition = new Vector2(x, 0f);
        }

        float heartsWidth = count * HeartSize + (count - 1) * Gap;
        bool shield = _shield.gameObject.activeSelf;
        _shield.rectTransform.anchoredPosition = new Vector2(-Padding - heartsWidth - Gap - HeartSize * 0.5f, 0f);

        float width = Padding * 2f + heartsWidth + (shield ? Gap + HeartSize : 0f);
        _card.sizeDelta = new Vector2(Mathf.Max(MinWidth, width), _card.sizeDelta.y);
    }

    private void Update()
    {
        Refresh(false);
        Animate(Time.unscaledDeltaTime);
    }

    private void Refresh(bool force)
    {
        int current = _health != null ? _health.CurrentHealth : _hearts.Length;
        bool shield = _health != null && _health.HasShield;

        if (force || current != _shownHealth)
        {
            for (int i = 0; i < _hearts.Length; i++)
            {
                bool full = i < current;
                bool wasFull = i < _shownHealth;
                if (!force && wasFull && !full) StartAnim(i, true);
                else if (!force && !wasFull && full) StartAnim(i, false);
                else if (_animTime[i] < 0f) _hearts[i].color = full ? FullColor : EmptyColor;
            }
            _shownHealth = current;
        }

        if (force || shield != _shownShield)
        {
            _shownShield = shield;
            if (shield)
            {
                _shield.gameObject.SetActive(true);
                _shieldAnim = force ? -1f : 0f;
            }
            else
            {
                _shield.gameObject.SetActive(false);
                _shieldAnim = -1f;
            }
            Layout();
        }
    }

    private void StartAnim(int index, bool breaking)
    {
        _animTime[index] = 0f;
        _breaking[index] = breaking;
    }

    private void Animate(float dt)
    {
        for (int i = 0; i < _hearts.Length; i++)
        {
            if (_animTime[i] < 0f) continue;

            _animTime[i] += dt;
            RectTransform rect = _hearts[i].rectTransform;
            if (_breaking[i])
            {
                // 하얗게 번쩍이며 부풀었다가 좌우로 떨리고, 어두운 빈 하트로 식는다.
                float p = Mathf.Clamp01(_animTime[i] / BreakDuration);
                float decay = 1f - p;
                rect.localScale = Vector3.one * (1f + 0.35f * decay * decay);
                rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(p * Mathf.PI * 6f) * 16f * decay);
                Color flash = p < 0.15f ? Color.white : Color.Lerp(FullColor, EmptyColor, (p - 0.15f) / 0.85f);
                _hearts[i].color = flash;
                if (p >= 1f) Finish(i, EmptyColor);
            }
            else
            {
                float p = Mathf.Clamp01(_animTime[i] / FillDuration);
                rect.localScale = Vector3.one * StageResultPanel.StarPopScale(p);
                _hearts[i].color = FullColor;
                if (p >= 1f) Finish(i, FullColor);
            }
        }

        if (_shieldAnim >= 0f)
        {
            _shieldAnim += dt;
            float p = Mathf.Clamp01(_shieldAnim / FillDuration);
            _shield.rectTransform.localScale = Vector3.one * StageResultPanel.StarPopScale(p);
            if (p >= 1f)
            {
                _shield.rectTransform.localScale = Vector3.one;
                _shieldAnim = -1f;
            }
        }
    }

    private void Finish(int index, Color color)
    {
        _animTime[index] = -1f;
        RectTransform rect = _hearts[index].rectTransform;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        _hearts[index].color = color;
    }
}
