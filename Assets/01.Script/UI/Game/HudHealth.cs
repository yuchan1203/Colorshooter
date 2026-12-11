using UnityEngine;

// 게임 화면 HUD의 체력 하트. 하트·방패는 같은 모양 두 겹(뒤 겹은 윤곽색으로 조금 크게)으로 톤 윤곽을 낸다(GameDesign 7.3).
// 잃은 하트는 빈 칸 색 하트로 남는다. 맞으면 하트가 깨지듯 흔들리고, 회복하면 차오른다.
// 방어막이 있으면 하트 앞(왼쪽)에 방패가 붙고, 카드는 오른쪽 끝을 기준으로 왼쪽으로 넓어진다.
// 히트스톱·일시정지와 무관하게 보이도록 연출은 실제 시간으로 돈다.
public class HudHealth : MonoBehaviour
{
    private const float HeartSize = 70f;
    private const float Gap = 10f;
    private const float Padding = 22f;
    private const float BreakDuration = 0.45f;
    private const float FillDuration = 0.35f;
    private const float EdgeScale = 1.18f;   // 뒤 겹(윤곽) 크기 / 앞 겹

    private static readonly Color ShieldColor = new Color(0.72f, 0.9f, 1f);

    // 하트·방패 하나: 앞 겹(바탕색)과 그 뒤에 조금 크게 깐 뒤 겹(윤곽색). 연출은 Root의 배율·회전을 바꾼다.
    private sealed class Icon
    {
        public RectTransform Root;
        public IconGraphic Edge;
        public IconGraphic Fill;

        public void SetColors(Color fill, Color edge)
        {
            Fill.color = fill;
            Edge.color = edge;
        }
    }

    private HealthComponent _health;
    private RectTransform _card;
    private float _depth;
    private Color _fullFill, _fullEdge, _emptyFill, _emptyEdge;
    private Icon[] _hearts;
    private Icon _shield;
    private float[] _animTime;
    private bool[] _breaking;
    private float _shieldAnim;
    private int _shownHealth = -1;
    private bool _shownShield;

    public float MinWidth { get; set; }

    // depth: 카드 판 아래 두께. 하트는 두께를 뺀 몸 가운데에 둔다.
    public void Build(HealthComponent health, RectTransform card, float depth)
    {
        _health = health;
        _card = card;
        _depth = depth;
        UIPalette palette = GameAssets.UIPalette;
        UIRoleColors danger = palette.Get(UIRole.Danger);
        _fullFill = danger.Fill;
        _fullEdge = danger.Edge;
        _emptyFill = palette.EmptyFill;
        _emptyEdge = palette.EmptyEdge;

        _shield = NewIcon("Shield", IconGraphic.Shape.Shield);
        _shield.SetColors(ShieldColor, UIPalette.ToneEdge(ShieldColor));
        _shield.Root.gameObject.SetActive(false);
        _shieldAnim = -1f;

        CreateHearts(health != null ? health.MaxHealth : 3);
        Refresh(true);
    }

    // 하트 칸 수는 최대 체력이다. 최대 체력 업그레이드(GameDesign 8.10)는 HUD를 만든 뒤에 정해질 수 있어, 바뀌면 다시 만든다.
    private void CreateHearts(int max)
    {
        if (_hearts != null)
        {
            foreach (Icon heart in _hearts) Destroy(heart.Root.gameObject);
        }

        _hearts = new Icon[max];
        _animTime = new float[max];
        _breaking = new bool[max];
        for (int i = 0; i < max; i++)
        {
            _hearts[i] = NewIcon($"Heart{i}", IconGraphic.Shape.Heart);
            _animTime[i] = -1f;
        }
        _shownHealth = -1;
    }

    private Icon NewIcon(string name, IconGraphic.Shape shape)
    {
        RectTransform rect = MapUi.NewRect(name, _card);
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(HeartSize, HeartSize);
        return new Icon { Root = rect, Edge = Layer(rect, "Edge", shape, EdgeScale), Fill = Layer(rect, "Fill", shape, 1f) };
    }

    private static IconGraphic Layer(RectTransform parent, string name, IconGraphic.Shape shape, float scale)
    {
        IconGraphic icon = MapUi.New<IconGraphic>(name, parent);
        icon.IconShape = shape;
        icon.raycastTarget = false;
        MapUi.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * HeartSize * scale);
        return icon;
    }

    // 하트는 왼쪽부터 차 있고 오른쪽 하트가 먼저 빈다. 카드는 오른쪽 끝에 붙어 있어 방패가 생기면 왼쪽으로 넓어진다.
    private void Layout()
    {
        int count = _hearts.Length;
        for (int i = 0; i < count; i++)
        {
            float x = -Padding - HeartSize * 0.5f - (count - 1 - i) * (HeartSize + Gap);
            _hearts[i].Root.anchoredPosition = new Vector2(x, _depth * 0.5f);
        }

        float heartsWidth = count * HeartSize + (count - 1) * Gap;
        bool shield = _shield.Root.gameObject.activeSelf;
        _shield.Root.anchoredPosition = new Vector2(-Padding - heartsWidth - Gap - HeartSize * 0.5f, _depth * 0.5f);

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
        if (_health != null && _health.MaxHealth != _hearts.Length)
        {
            CreateHearts(_health.MaxHealth);
            force = true;
        }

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
                else if (_animTime[i] < 0f) SetFull(i, full ? 1f : 0f);
            }
            _shownHealth = current;
        }

        if (force || shield != _shownShield)
        {
            _shownShield = shield;
            if (shield)
            {
                _shield.Root.gameObject.SetActive(true);
                _shieldAnim = force ? -1f : 0f;
            }
            else
            {
                _shield.Root.gameObject.SetActive(false);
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
            RectTransform rect = _hearts[i].Root;
            if (_breaking[i])
            {
                // 하얗게 번쩍이며 부풀었다가 좌우로 떨리고, 빈 칸 색 하트로 식는다.
                float p = Mathf.Clamp01(_animTime[i] / BreakDuration);
                float decay = 1f - p;
                rect.localScale = Vector3.one * (1f + 0.35f * decay * decay);
                rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(p * Mathf.PI * 6f) * 16f * decay);
                if (p < 0.15f) _hearts[i].SetColors(Color.white, _fullEdge);
                else SetFull(i, 1f - (p - 0.15f) / 0.85f);
                if (p >= 1f) Finish(i, 0f);
            }
            else
            {
                float p = Mathf.Clamp01(_animTime[i] / FillDuration);
                rect.localScale = Vector3.one * StageResultPanel.StarPopScale(p);
                SetFull(i, 1f);
                if (p >= 1f) Finish(i, 1f);
            }
        }

        if (_shieldAnim >= 0f)
        {
            _shieldAnim += dt;
            float p = Mathf.Clamp01(_shieldAnim / FillDuration);
            _shield.Root.localScale = Vector3.one * StageResultPanel.StarPopScale(p);
            if (p >= 1f)
            {
                _shield.Root.localScale = Vector3.one;
                _shieldAnim = -1f;
            }
        }
    }

    // full: 1 = 찬 하트(위험 색), 0 = 빈 하트(빈 칸 색). 사이는 두 색을 섞는다.
    private void SetFull(int index, float full)
    {
        _hearts[index].SetColors(Color.Lerp(_emptyFill, _fullFill, full), Color.Lerp(_emptyEdge, _fullEdge, full));
    }

    private void Finish(int index, float full)
    {
        _animTime[index] = -1f;
        RectTransform rect = _hearts[index].Root;
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        SetFull(index, full);
    }
}
