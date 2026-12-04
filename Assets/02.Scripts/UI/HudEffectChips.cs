using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 게임 화면 HUD의 효과 칩. 켜진 아이템 효과·보스 껍질·룰 반전을 아이콘 칩으로 스테이지 카드 아래에 늘어놓는다.
// 시간이 정해진 효과는 칩 테두리 고리가 남은 시간만큼 줄어들고, 끝나기 직전에는 깜빡인다. 방어막은 하트 옆에 따로 보인다.
public class HudEffectChips : MonoBehaviour
{
    private const float ChipSize = 92f;
    private const float Gap = 12f;
    private const int PerRow = 4;
    private const float PopDuration = 0.3f;
    private const float BlinkTime = 1.5f;

    private static readonly Color ChipColor = new Color(1f, 1f, 1f, 0.78f);
    private static readonly Color IconColor = new Color(0.95f, 0.97f, 1f);
    private static readonly Color RingColor = new Color(0.72f, 0.9f, 1f);
    private static readonly Color BossColor = new Color(1f, 0.85f, 0.45f);

    private enum Kind
    {
        Boss,
        SafeZone,
        Pierce,
        Spread,
        Slow,
        Wild,
        Flip
    }

    private class Chip
    {
        public RectTransform Rect;
        public RingGraphic Ring;
        public IconGraphic Icon;
        public TMP_Text Badge;
        public bool Active;
        public float Total;
        public float Pop = -1f;
    }

    private readonly Chip[] _chips = new Chip[7];
    private PlayerEffects _effects;
    private RectTransform _root;
    private int _activeCount = -1;

    public void Build(PlayerEffects effects, TMP_FontAsset font)
    {
        _effects = effects;
        _root = (RectTransform)transform;
        Sprite sprite = UIThemeStyle.Theme != null ? UIThemeStyle.Theme.Chip : null;

        _chips[(int)Kind.Boss] = NewChip("Boss", IconGraphic.Shape.Crown, sprite, font, BossColor);
        _chips[(int)Kind.SafeZone] = NewChip("SafeZone", IconGraphic.Shape.SafeZone, sprite, font, RingColor);
        _chips[(int)Kind.Pierce] = NewChip("Pierce", IconGraphic.Shape.Pierce, sprite, font, RingColor);
        _chips[(int)Kind.Spread] = NewChip("Spread", IconGraphic.Shape.Spread, sprite, font, RingColor);
        _chips[(int)Kind.Slow] = NewChip("Slow", IconGraphic.Shape.Slow, sprite, font, RingColor);
        _chips[(int)Kind.Wild] = NewChip("Wild", IconGraphic.Shape.Wild, sprite, font, RingColor);
        _chips[(int)Kind.Flip] = NewChip("Flip", IconGraphic.Shape.Flip, sprite, font, RingColor);
        Layout();
    }

    private Chip NewChip(string name, IconGraphic.Shape shape, Sprite sprite, TMP_FontAsset font, Color ringColor)
    {
        Image back = MapUi.NewImage(name, _root, sprite, ChipColor);
        back.type = Image.Type.Sliced;
        back.pixelsPerUnitMultiplier = 2f;
        RectTransform rect = back.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(ChipSize, ChipSize);

        RingGraphic ring = MapUi.New<RingGraphic>("Ring", rect);
        ring.raycastTarget = false;
        ring.color = ringColor;
        ring.Thickness = 7f;
        MapUi.Place(ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(ChipSize - 12f, ChipSize - 12f));

        IconGraphic icon = MapUi.New<IconGraphic>("Icon", rect);
        icon.IconShape = shape;
        icon.color = shape == IconGraphic.Shape.Crown ? BossColor : IconColor;
        icon.raycastTarget = false;
        MapUi.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(48f, 48f));

        TMP_Text badge = UIThemeStyle.CreateText(rect, "Badge", string.Empty, font, 26f, Color.white,
            new Vector2(1f, 0f), new Vector2(-6f, 12f), new Vector2(80f, 34f));
        badge.fontStyle = FontStyles.Bold;
        badge.alignment = TextAlignmentOptions.BottomRight;
        badge.outlineWidth = 0.25f;
        badge.outlineColor = new Color32(10, 16, 40, 255);
        badge.rectTransform.pivot = new Vector2(1f, 0f);

        rect.gameObject.SetActive(false);
        return new Chip { Rect = rect, Ring = ring, Icon = icon, Badge = badge };
    }

    private void Update()
    {
        if (_effects == null) return;

        BossEnemy boss = BossEnemy.Current;
        int count = 0;
        count += Counted(SetCount(Kind.Boss, boss != null, boss != null ? $"{boss.ShellsLeft}/{boss.ShellCount}" : null));
        count += Counted(SetTimed(Kind.SafeZone, _effects.SafeZoneRemaining));
        count += Counted(SetTimed(Kind.Pierce, _effects.PierceRemaining));
        count += Counted(SetTimed(Kind.Spread, _effects.SpreadRemaining));
        count += Counted(SetTimed(Kind.Slow, _effects.SlowRemaining));
        int wild = PlayerEffects.WildCharges;
        count += Counted(SetCount(Kind.Wild, wild > 0, wild > 1 ? $"x{wild}" : null));
        count += Counted(SetCount(Kind.Flip, GameRules.Flipped, null));

        if (count != _activeCount) Layout();
        Animate(Time.unscaledDeltaTime);
    }

    private static int Counted(bool active) => active ? 1 : 0;

    private bool SetTimed(Kind kind, float remaining)
    {
        Chip chip = _chips[(int)kind];
        bool active = remaining > 0f;
        if (!SetActive(chip, active)) return false;

        // 새로 켜지거나 다시 먹어 남은 시간이 늘면 그 값을 전체 시간으로 본다.
        if (remaining > chip.Total) chip.Total = remaining;
        chip.Ring.Fill = chip.Total > 0f ? remaining / chip.Total : 1f;

        bool blink = remaining < BlinkTime && Mathf.Repeat(Time.unscaledTime * 4f, 1f) < 0.5f;
        chip.Icon.canvasRenderer.SetAlpha(blink ? 0.35f : 1f);
        return true;
    }

    private bool SetCount(Kind kind, bool active, string badge)
    {
        Chip chip = _chips[(int)kind];
        if (!SetActive(chip, active)) return false;

        chip.Ring.Fill = 1f;
        string text = badge ?? string.Empty;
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
        _root.sizeDelta = new Vector2(columns * ChipSize + Mathf.Max(0, columns - 1) * Gap,
            rows * ChipSize + Mathf.Max(0, rows - 1) * Gap);
    }

    private void Animate(float dt)
    {
        foreach (Chip chip in _chips)
        {
            if (chip == null || chip.Pop < 0f) continue;

            chip.Pop += dt;
            float p = Mathf.Clamp01(chip.Pop / PopDuration);
            chip.Rect.localScale = Vector3.one * StageResultPanel.StarPopScale(p);
            if (p >= 1f)
            {
                chip.Rect.localScale = Vector3.one;
                chip.Pop = -1f;
            }
        }
    }
}
