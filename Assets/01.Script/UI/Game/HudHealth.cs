using UnityEngine;

// 게임 화면 HUD의 체력 칸(GameDesign 7장 HUD): [방패 칸][하트 × 최대 체력]. 방패 칸은 늘 있고 방어막이 없으면 빈 칸 색이다.
// 하트·방패는 같은 모양 두 겹(뒤 겹은 윤곽색으로 조금 크게)으로 톤 윤곽을 낸다(GameDesign 7.3).
// 피해는 방패 → 왼쪽 하트 순으로 빠지고, 잃은 칸은 빈 칸 색으로 남는다. 잃으면 깨지듯 흔들리고, 얻으면 차오른다.
// 카드는 오른쪽 끝에 붙어 있고 폭은 내용에 꼭 맞다. 칸이 한 줄(PerRow)을 넘으면 아래로 줄이 늘고 카드도 그만큼 길어진다.
// 히트스톱·일시정지와 무관하게 연출은 실제 시간으로 돈다.
public class HudHealth : MonoBehaviour
{
    public const float HeartSize = 70f;
    public const float Gap = 10f;
    public const float Padding = 22f;
    public const float RowGap = 10f;
    public const int PerRow = 6;             // 한 줄의 칸 수(방패 + 하트 5). 넘치면 다음 줄로 넘어간다
    private const float BreakDuration = 0.45f;
    private const float FillDuration = 0.35f;
    private const float EdgeScale = 1.18f;   // 뒤 겹(윤곽) 크기 / 앞 겹

    // 칸 하나: 앞 겹(바탕색)과 그 뒤에 조금 크게 깐 뒤 겹(윤곽색). 연출은 Root의 배율·회전을 바꾼다.
    private sealed class Slot
    {
        public RectTransform Root;
        public IconGraphic Edge;
        public IconGraphic Fill;
        public Color FullFill, FullEdge;
        public float AnimTime = -1f;
        public bool Breaking;

        public void SetColors(Color fill, Color edge)
        {
            Fill.color = fill;
            Edge.color = edge;
        }
    }

    // 지금 게임 화면의 체력 칸(아이템이 날아갈 자리를 찾는다)
    public static HudHealth Current { get; private set; }

    private HealthComponent _health;
    private RectTransform _card;
    private Camera _camera;
    private float _depth;
    private float _baseHeight;   // 한 줄일 때 카드 높이(두께 포함)
    private Color _emptyFill, _emptyEdge;
    private Slot _shield;
    private Slot[] _hearts;
    private int _shownHealth = -1;
    private bool _shownShield;

    // 칸은 0이 방패, 1~max가 하트이고 왼쪽 위부터 읽는 순서로 놓는다(한 줄에 PerRow칸, 마지막 줄은 왼쪽부터 채운다).
    // 피해도 이 순서로 빠진다: 방패 → 맨 위 줄 왼쪽 하트.
    public static int Columns(int maxHealth) => Mathf.Min(maxHealth + 1, PerRow);
    public static int Rows(int maxHealth) => (maxHealth + PerRow) / PerRow;
    public static int SlotRow(int slot) => slot / PerRow;

    // 오른쪽 끝(카드 오른쪽 안쪽 여백)에서 잰 칸 가운데의 x(음수)
    public static float SlotX(int slot, int maxHealth)
    {
        int column = slot % PerRow;
        return -Padding - HeartSize * 0.5f - (Columns(maxHealth) - 1 - column) * (HeartSize + Gap);
    }

    // 한 줄에 가장 많이 들어간 칸 수에 꼭 맞는 카드 폭
    public static float CardWidth(int maxHealth)
    {
        int columns = Columns(maxHealth);
        return Padding * 2f + columns * HeartSize + (columns - 1) * Gap;
    }

    // 한 줄일 때보다 길어지는 카드 높이
    public static float ExtraHeight(int maxHealth) => (Rows(maxHealth) - 1) * (HeartSize + RowGap);

    // 하트(0 = 맨 왼쪽)가 차 있는지. 왼쪽 하트가 먼저 빈다.
    public static bool HeartFull(int heart, int maxHealth, int currentHealth) => heart >= maxHealth - currentHealth;

    // depth: 카드 판 아래 두께. 칸은 두께를 뺀 몸 가운데에 둔다.
    public void Build(HealthComponent health, RectTransform card, float depth)
    {
        _health = health;
        _card = card;
        _depth = depth;
        _baseHeight = card.sizeDelta.y;
        Canvas canvas = card.GetComponentInParent<Canvas>();
        _camera = canvas != null && canvas.rootCanvas.worldCamera != null ? canvas.rootCanvas.worldCamera : Camera.main;

        UIPalette palette = GameAssets.UIPalette;
        UIRoleColors danger = palette.Get(UIRole.Danger);
        _emptyFill = palette.EmptyFill;
        _emptyEdge = palette.EmptyEdge;

        _shield = NewSlot("Shield", IconGraphic.Shape.Shield, palette.Shield, UIPalette.ToneEdge(palette.Shield));
        CreateHearts(health != null ? health.MaxHealth : 3, danger.Fill, danger.Edge);
        Current = this;
        Refresh(true);
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
    }

    // 하트 칸 수는 최대 체력이다. 최대 체력 업그레이드(GameDesign 8.10)는 HUD를 만든 뒤에 정해질 수 있어, 바뀌면 다시 만든다.
    private void CreateHearts(int max, Color fill, Color edge)
    {
        if (_hearts != null)
        {
            foreach (Slot heart in _hearts) Destroy(heart.Root.gameObject);
        }

        _hearts = new Slot[max];
        for (int i = 0; i < max; i++) _hearts[i] = NewSlot($"Heart{i}", IconGraphic.Shape.Heart, fill, edge);
        _shownHealth = -1;
    }

    private Slot NewSlot(string name, IconGraphic.Shape shape, Color fill, Color edge)
    {
        RectTransform rect = MapUi.NewRect(name, _card);
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(HeartSize, HeartSize);
        return new Slot
        {
            Root = rect,
            Edge = Layer(rect, "Edge", shape, EdgeScale),
            Fill = Layer(rect, "Fill", shape, 1f),
            FullFill = fill,
            FullEdge = edge
        };
    }

    private static IconGraphic Layer(RectTransform parent, string name, IconGraphic.Shape shape, float scale)
    {
        IconGraphic icon = MapUi.New<IconGraphic>(name, parent);
        icon.IconShape = shape;
        icon.raycastTarget = false;
        MapUi.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * HeartSize * scale);
        return icon;
    }

    private void Layout()
    {
        int max = _hearts.Length;
        Place(_shield, 0, max);
        for (int i = 0; i < max; i++) Place(_hearts[i], i + 1, max);
        _card.sizeDelta = new Vector2(CardWidth(max), _baseHeight + ExtraHeight(max));
    }

    // 첫 줄은 한 줄 카드에서처럼 두께를 뺀 몸 가운데, 다음 줄은 그 아래로 한 칸씩 내려간다.
    private void Place(Slot slot, int index, int max)
    {
        float firstRow = -(_baseHeight - _depth) * 0.5f;
        slot.Root.anchoredPosition = new Vector2(SlotX(index, max), firstRow - SlotRow(index) * (HeartSize + RowGap));
    }

    // 아이템이 날아갈 월드 자리: 방어막 효과는 방패 칸, 회복·최대 체력 효과는 방금 찬(없으면 맨 왼쪽의 찬) 하트 칸.
    // 그 밖의 아이템은 false(효과 칩으로 난다). 아이템 효과는 날리기 전에 적용되므로 지금 체력으로 고른다.
    public bool TryGetTarget(ItemType type, out Vector3 world)
    {
        world = Vector3.zero;
        RectTransform rect;
        if (type.Has(ItemEffectKind.Shield)) rect = _shield.Root;
        else if ((type.Has(ItemEffectKind.Heal) || type.Has(ItemEffectKind.MaxHealth)) && _hearts.Length > 0)
        {
            int current = _health != null ? _health.CurrentHealth : _hearts.Length;
            rect = _hearts[Mathf.Clamp(_hearts.Length - current, 0, _hearts.Length - 1)].Root;
        }
        else return false;

        if (_camera == null) return false;
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(_camera, rect.position);
        world = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -_camera.transform.position.z));
        return true;
    }

    private void Update()
    {
        Refresh(false);
        float dt = Time.unscaledDeltaTime;
        Animate(_shield, dt);
        foreach (Slot heart in _hearts) Animate(heart, dt);
    }

    private void Refresh(bool force)
    {
        if (_health != null && _health.MaxHealth != _hearts.Length)
        {
            Slot any = _hearts.Length > 0 ? _hearts[0] : null;
            UIRoleColors danger = GameAssets.UIPalette.Get(UIRole.Danger);
            CreateHearts(_health.MaxHealth, any != null ? any.FullFill : danger.Fill, any != null ? any.FullEdge : danger.Edge);
            force = true;
        }

        int max = _hearts.Length;
        int current = _health != null ? _health.CurrentHealth : max;
        bool shield = _health != null && _health.HasShield;

        if (force || current != _shownHealth)
        {
            for (int i = 0; i < max; i++)
            {
                ApplyState(_hearts[i], HeartFull(i, max, current), _shownHealth >= 0 && HeartFull(i, max, _shownHealth), force);
            }
            _shownHealth = current;
        }

        if (force || shield != _shownShield)
        {
            ApplyState(_shield, shield, _shownShield, force);
            _shownShield = shield;
        }

        if (force) Layout();
    }

    private void ApplyState(Slot slot, bool full, bool wasFull, bool force)
    {
        if (!force && wasFull && !full) StartAnim(slot, true);
        else if (!force && !wasFull && full) StartAnim(slot, false);
        else if (slot.AnimTime < 0f) SetFull(slot, full ? 1f : 0f);
    }

    private static void StartAnim(Slot slot, bool breaking)
    {
        slot.AnimTime = 0f;
        slot.Breaking = breaking;
    }

    private void Animate(Slot slot, float dt)
    {
        if (slot.AnimTime < 0f) return;

        slot.AnimTime += dt;
        RectTransform rect = slot.Root;
        if (slot.Breaking)
        {
            // 하얗게 번쩍이며 부풀었다가 좌우로 떨리고, 빈 칸 색으로 식는다.
            float p = Mathf.Clamp01(slot.AnimTime / BreakDuration);
            float decay = 1f - p;
            rect.localScale = Vector3.one * (1f + 0.35f * decay * decay);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(p * Mathf.PI * 6f) * 16f * decay);
            if (p < 0.15f) slot.SetColors(Color.white, slot.FullEdge);
            else SetFull(slot, 1f - (p - 0.15f) / 0.85f);
            if (p >= 1f) Finish(slot, 0f);
        }
        else
        {
            float p = Mathf.Clamp01(slot.AnimTime / FillDuration);
            rect.localScale = Vector3.one * JellyMotion.Pop(p);
            SetFull(slot, 1f);
            if (p >= 1f) Finish(slot, 1f);
        }
    }

    // full: 1 = 찬 칸(제 색), 0 = 빈 칸(빈 칸 색). 사이는 두 색을 섞는다.
    private void SetFull(Slot slot, float full)
    {
        slot.SetColors(Color.Lerp(_emptyFill, slot.FullFill, full), Color.Lerp(_emptyEdge, slot.FullEdge, full));
    }

    private void Finish(Slot slot, float full)
    {
        slot.AnimTime = -1f;
        slot.Root.localScale = Vector3.one;
        slot.Root.localRotation = Quaternion.identity;
        SetFull(slot, full);
    }
}
