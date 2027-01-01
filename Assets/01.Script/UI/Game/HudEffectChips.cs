using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 게임 화면 HUD의 효과 칩. 켜진 아이템 효과·보스 껍질을 아이콘 칩으로 스테이지 카드 아래에 늘어놓는다.
// 아이템 효과 칩은 그 효과의 남은 시간을 정한 아이템 그림(등급 윤곽 포함, GameDesign 7장)이다.
// 시간이 정해진 효과는 칩 테두리 고리가 남은 시간만큼 줄어들고, 끝나기 직전에는 깜빡인다. 방어막은 하트 옆에 따로 보인다.
public class HudEffectChips : MonoBehaviour
{
    private const float ChipSize = 92f;
    private const float ItemSide = 84f;   // 아이템 그림 한 변(물체는 그 안에 여백을 두고 그려져 있다)
    private const float Gap = 12f;
    private const int PerRow = 4;
    private const float PopDuration = 0.3f;
    private const float BlinkTime = 1.5f;

    private enum Kind
    {
        Boss,
        SafeZone,
        Spread,
        Slow,
        Wild,
        Magnet,
        Compass,
        BulletSpeed,
        MoveSpeed,
        Mix
    }

    private class Chip
    {
        public RectTransform Rect;
        public RingGraphic Ring;
        public IconGraphic Icon;    // 보스 칩
        public ItemIcon Item;       // 아이템 효과 칩
        public TMP_Text Badge;
        public bool Active;
        public float Total;
        public float Pop = -1f;
        public int BadgeValue = int.MinValue;   // 지금 배지 글자를 만든 값. 같으면 글자를 다시 만들지 않는다
        public int BadgeTotal = int.MinValue;
    }

    private readonly Chip[] _chips = new Chip[System.Enum.GetValues(typeof(Kind)).Length];
    private PlayerEffects _effects;
    private RectTransform _root;
    private int _activeCount = -1;

    public void Build(PlayerEffects effects, TMP_FontAsset font)
    {
        _effects = effects;
        _root = (RectTransform)transform;

        UIPalette palette = GameAssets.UIPalette;
        Color ring = palette.Shield;
        _chips[(int)Kind.Boss] = NewChip("Boss", IconGraphic.Shape.Crown, font, palette.BossChip);
        _chips[(int)Kind.SafeZone] = NewChip("SafeZone", null, font, ring);
        _chips[(int)Kind.Spread] = NewChip("Spread", null, font, ring);
        _chips[(int)Kind.Slow] = NewChip("Slow", null, font, ring);
        _chips[(int)Kind.Wild] = NewChip("Wild", null, font, ring);
        _chips[(int)Kind.Magnet] = NewChip("Magnet", null, font, ring);
        _chips[(int)Kind.Compass] = NewChip("Compass", null, font, ring);
        _chips[(int)Kind.BulletSpeed] = NewChip("BulletSpeed", null, font, ring);
        _chips[(int)Kind.MoveSpeed] = NewChip("MoveSpeed", null, font, ring);
        _chips[(int)Kind.Mix] = NewChip("Mix", null, font, ring);
        Layout();
    }

    // 칩은 어두운 판 원(아래 두께 포함)이다. 자리(anchoredPosition)는 두께를 뺀 원 가운데라 pivot을 그만큼 올린다.
    // shape가 없으면 아이템 그림 칩이다.
    private Chip NewChip(string name, IconGraphic.Shape? shape, TMP_FontAsset font, Color ringColor)
    {
        JellyBoxGraphic back = HudUi.Card(_root, name);
        float depth = back.Depth;
        RectTransform rect = back.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.sizeDelta = new Vector2(ChipSize, ChipSize + depth);
        rect.pivot = new Vector2(0.5f, (ChipSize * 0.5f + depth) / (ChipSize + depth));
        Vector2 center = new Vector2(0f, depth * 0.5f);

        RingGraphic ring = MapUi.New<RingGraphic>("Ring", rect);
        ring.raycastTarget = false;
        ring.color = ringColor;
        ring.Thickness = 7f;
        MapUi.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), center, new Vector2(ChipSize - 20f, ChipSize - 20f));

        IconGraphic icon = null;
        ItemIcon item = null;
        if (shape.HasValue)
        {
            icon = MapUi.New<IconGraphic>("Icon", rect);
            icon.IconShape = shape.Value;
            icon.color = shape.Value == IconGraphic.Shape.Crown ? GameAssets.UIPalette.BossChip : GameAssets.UIPalette.ChipIcon;
            icon.raycastTarget = false;
            MapUi.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), center, new Vector2(44f, 44f));
        }
        else
        {
            item = ItemIcon.Create(rect, "Item", center, ItemSide);
        }

        TMP_Text badge = JellyStyle.CreateText(rect, "Badge", string.Empty, font, UiText.Small, Color.white,
            new Vector2(1f, 0f), new Vector2(-6f, depth + 8f), new Vector2(80f, 34f));
        badge.fontStyle = FontStyles.Bold;
        badge.alignment = TextAlignmentOptions.BottomRight;
        JellyStyle.Label(badge, UIRole.Dark);
        badge.rectTransform.pivot = new Vector2(1f, 0f);

        rect.gameObject.SetActive(false);
        return new Chip { Rect = rect, Ring = ring, Icon = icon, Item = item, Badge = badge };
    }

    private void Update()
    {
        if (_effects == null) return;

        BossEnemy boss = BossEnemy.Current;
        int count = 0;
        count += Counted(SetCount(Kind.Boss, boss != null, boss != null ? boss.ShellsLeft : 0, boss != null ? boss.ShellCount : 0));
        count += Counted(SetTimed(Kind.SafeZone, _effects.SafeZoneRemaining, ItemEffectKind.Safe));
        count += Counted(SetTimed(Kind.Spread, _effects.SpreadRemaining, ItemEffectKind.Spread));
        count += Counted(SetTimed(Kind.Slow, _effects.SlowRemaining, ItemEffectKind.Slow));
        int wild = PlayerEffects.WildCharges;
        count += Counted(SetCount(Kind.Wild, wild > 0, wild, 0));
        if (wild > 0) _chips[(int)Kind.Wild].Item.Show(_effects.SourceOf(ItemEffectKind.Wild));
        count += Counted(SetTimed(Kind.Magnet, _effects.MagnetRemaining, ItemEffectKind.Magnet));
        count += Counted(SetTimed(Kind.Compass, _effects.CompassRemaining, ItemEffectKind.MagnetAll));
        count += Counted(SetTimed(Kind.BulletSpeed, _effects.BulletSpeedRemaining, ItemEffectKind.BulletSpeed));
        count += Counted(SetTimed(Kind.MoveSpeed, _effects.MoveSpeedRemaining, ItemEffectKind.MoveSpeed));
        int mix = PlayerEffects.MixCharges;
        count += Counted(SetCount(Kind.Mix, mix > 0, mix, 0));
        if (mix > 0) _chips[(int)Kind.Mix].Item.Show(_effects.SourceOf(ItemEffectKind.Mix));

        if (count != _activeCount) Layout();
        Animate(Time.unscaledDeltaTime);
    }

    private static int Counted(bool active) => active ? 1 : 0;

    private bool SetTimed(Kind kind, float remaining, ItemEffectKind effect)
    {
        Chip chip = _chips[(int)kind];
        bool active = remaining > 0f;
        if (!SetActive(chip, active)) return false;
        chip.Item.Show(_effects.SourceOf(effect));

        // 새로 켜지거나 다시 먹어 남은 시간이 늘면 그 값을 전체 시간으로 본다.
        if (remaining > chip.Total) chip.Total = remaining;
        chip.Ring.Fill = chip.Total > 0f ? remaining / chip.Total : 1f;

        bool blink = remaining < BlinkTime && Mathf.Repeat(Time.unscaledTime * 4f, 1f) < 0.5f;
        chip.Item.SetAlpha(blink ? 0.35f : 1f);
        return true;
    }

    // 배지: 보스는 남은 껍질/전체 껍질, 와일드는 2개 이상일 때 xN, 합성탄은 남은 공격 횟수.
    private bool SetCount(Kind kind, bool active, int value, int total)
    {
        Chip chip = _chips[(int)kind];
        if (!SetActive(chip, active)) return false;

        chip.Ring.Fill = 1f;
        if (chip.BadgeValue == value && chip.BadgeTotal == total) return true;

        chip.BadgeValue = value;
        chip.BadgeTotal = total;
        string text = kind == Kind.Boss ? $"{value}/{total}" : kind == Kind.Mix ? $"{value}" : value > 1 ? $"x{value}" : string.Empty;
        if (chip.Badge.text != text) chip.Badge.text = text;
        return true;
    }

    private bool SetActive(Chip chip, bool active)
    {
        if (chip.Active == active) return active;

        chip.Active = active;
        chip.Total = 0f;
        chip.Rect.gameObject.SetActive(active);
        chip.Pop = active ? 0f : -1f;
        if (active) chip.Rect.localScale = Vector3.zero;
        return active;
    }

    // 켜진 칩을 왼쪽 위부터 한 줄에 PerRow개씩 놓고, 바탕 영역(겹침 판정용)을 칩 묶음 크기에 맞춘다.
    private void Layout()
    {
        int index = 0;
        foreach (Chip chip in _chips)
        {
            if (chip == null || !chip.Active) continue;
            int column = index % PerRow;
            int row = index / PerRow;
            chip.Rect.anchoredPosition = new Vector2(ChipSize * 0.5f + column * (ChipSize + Gap),
                -ChipSize * 0.5f - row * (ChipSize + Gap));
            index++;
        }

        _activeCount = index;
        int columns = Mathf.Min(index, PerRow);
        int rows = (index + PerRow - 1) / PerRow;
        float depth = rows > 0 ? GameAssets.UIPalette.DepthSmall : 0f;
        _root.sizeDelta = new Vector2(columns * ChipSize + Mathf.Max(0, columns - 1) * Gap,
            rows * ChipSize + Mathf.Max(0, rows - 1) * Gap + depth);
    }

    private void Animate(float dt)
    {
        foreach (Chip chip in _chips)
        {
            if (chip == null || chip.Pop < 0f) continue;

            chip.Pop += dt;
            float p = Mathf.Clamp01(chip.Pop / PopDuration);
            chip.Rect.localScale = Vector3.one * JellyMotion.Pop(p);
            if (p >= 1f)
            {
                chip.Rect.localScale = Vector3.one;
                chip.Pop = -1f;
            }
        }
    }
}
