using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 업그레이드 팝업(GameDesign 8.10): 항목마다 카드 한 줄(아이콘, 이름 LV.n, 지금 값 → 다음 값, 동전 + 비용 버튼).
// 화살표는 UI 글꼴에 → 글자가 없어(폴백 글꼴에서 가져오면 ThirdParty 에셋이 바뀐다) 아이콘으로 그린다.
// 카드는 처음 열 때 코드로 만들고, 열 때마다 보이는 항목(클리어 수 조건)을 다시 골라 늘어놓는다.
// 버튼을 누르면 확인 없이 바로 산다. 골드가 모자라면 버튼이 흐려지고, 최대 레벨이면 버튼 자리에 MAX를 보인다.
// 제목 아래 보유 골드(GoldDisplay)는 씬에 있고, 사면 굴러 내려간다.
public class UpgradePopup : PopupBase
{
    private const float RowHeight = 150f;
    private const float RowGap = 10f;
    private const float IconBoxSize = 104f;
    private const float IconSize = 64f;
    private const float TextLeft = 148f;
    private const float TextWidth = 392f;
    private static readonly Vector2 ButtonSize = new Vector2(200f, 90f);
    private const float ButtonLeft = 556f;
    private const float CoinSize = 40f;
    private const float ArrowSize = 24f;
    private const float ArrowGap = 10f;

    [SerializeField] private TMP_Text _title;
    [SerializeField] private ScrollRect _scroll;
    [SerializeField] private RectTransform _content;

    private class CardView
    {
        public UpgradeDefinition Definition;
        public RectTransform Rect;
        public TMP_Text Title;
        public TMP_Text Value;      // 지금 값
        public IconGraphic Arrow;   // 글꼴에 → 글자가 없어 아이콘으로 그린다
        public TMP_Text NextValue;
        public Button BuyButton;
        public JellyBoxGraphic BuyBox;
        public IconGraphic BuyCoin;
        public TMP_Text Cost;
        public GameObject MaxBox;
    }

    private readonly List<CardView> _cards = new List<CardView>();
    private bool _built;

    private void OnEnable()
    {
        UpgradeShop.Changed += OnUpgradeChanged;
        CurrencyWallet.Changed += OnGoldChanged;
    }

    private void OnDisable()
    {
        UpgradeShop.Changed -= OnUpgradeChanged;
        CurrencyWallet.Changed -= OnGoldChanged;
    }

    protected override void OnOpened()
    {
        if (!_built) Build();
        Arrange();
        Refresh();

        if (_scroll != null)
        {
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = 1f;
        }
    }

    private void OnUpgradeChanged(UpgradeType type, int level) => Refresh();

    private void OnGoldChanged(int gold, int delta) => Refresh();

    // 항목 아이콘(GameDesign 8.10 팝업). 효과와 가장 가까운 게임 속 그림을 쓴다.
    public static IconGraphic.Shape IconOf(UpgradeType type) => type switch
    {
        UpgradeType.DropChance => IconGraphic.Shape.Drop,
        UpgradeType.MaxHealth => IconGraphic.Shape.Heart,
        UpgradeType.MoveSpeed => IconGraphic.Shape.Wing,
        UpgradeType.AttractRange => IconGraphic.Shape.Magnet,
        UpgradeType.ItemDuration => IconGraphic.Shape.Slow,
        UpgradeType.StartShield => IconGraphic.Shape.Shield,
        UpgradeType.StartSupply => IconGraphic.Shape.Crate,
        _ => IconGraphic.Shape.ArrowUp
    };

    private void Build()
    {
        _built = true;
        if (_title != null)
        {
            _title.text = "업그레이드";
            JellyStyle.Label(_title, UIRole.Menu);
        }
        if (_content == null) return;

        TMP_FontAsset font = _title != null ? _title.font : null;
        foreach (UpgradeDefinition definition in UpgradeConfig.Instance.Items)
        {
            _cards.Add(BuildCard(definition, font));
        }
        if (_scroll != null) ScrollMoreHint.Attach(_scroll);
    }

    // 목록 줄 판(흰 바탕, 연한 윤곽) 위 왼쪽에 아이콘 판, 가운데 이름·값, 오른쪽에 구매 버튼 또는 MAX 판.
    // 글자와 버튼은 두께를 뺀 몸 가운데를 기준으로 둔다(lift).
    private CardView BuildCard(UpgradeDefinition definition, TMP_FontAsset font)
    {
        UIPalette palette = GameAssets.UIPalette;
        UIRoleColors paper = palette.Get(UIRole.Paper);
        CardView card = new CardView { Definition = definition };

        GameObject rowObject = new GameObject("Card_" + definition.Type, typeof(RectTransform));
        card.Rect = (RectTransform)rowObject.transform;
        card.Rect.SetParent(_content, false);
        card.Rect.anchorMin = new Vector2(0f, 1f);
        card.Rect.anchorMax = new Vector2(1f, 1f);
        card.Rect.pivot = new Vector2(0.5f, 1f);
        card.Rect.sizeDelta = new Vector2(0f, RowHeight);

        JellyBoxGraphic background = rowObject.AddComponent<JellyBoxGraphic>();
        background.SetColors(palette.RowFill, palette.RowEdge);
        background.raycastTarget = false;
        float lift = background.Depth * 0.5f;

        // 아이콘: 메뉴 색 판에 흰 아이콘(메인 화면 메뉴 슬라임과 같은 색)
        JellyBoxGraphic iconBox = JellyStyle.Box(card.Rect, "IconBox", UIRole.Menu);
        iconBox.raycastTarget = false;
        PlaceLeft(iconBox.rectTransform, new Vector2(24f, lift), Vector2.one * IconBoxSize);
        IconGraphic icon = MapUi.New<IconGraphic>("Icon", iconBox.rectTransform);
        icon.IconShape = IconOf(definition.Type);
        icon.color = palette.Get(UIRole.Menu).Text;
        icon.raycastTarget = false;
        MapUi.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, iconBox.Depth * 0.5f), Vector2.one * IconSize);

        // 가운데: 이름 LV.n, 그 아래 지금 값 → 다음 값
        card.Title = Text(card.Rect, "Title", font, UiText.Body, paper.Text, new Vector2(TextLeft, 26f + lift));
        card.Title.enableAutoSizing = true;
        card.Title.fontSizeMin = 28f;
        card.Title.fontSizeMax = UiText.Body;
        card.Value = Text(card.Rect, "Value", font, UiText.Small, paper.Text, new Vector2(TextLeft, -28f + lift));
        card.NextValue = Text(card.Rect, "NextValue", font, UiText.Small, paper.Text, new Vector2(TextLeft, -28f + lift));
        card.Arrow = MapUi.New<IconGraphic>("Arrow", card.Rect);
        card.Arrow.IconShape = IconGraphic.Shape.ArrowRight;
        card.Arrow.color = paper.Text;
        card.Arrow.raycastTarget = false;
        PlaceLeft(card.Arrow.rectTransform, new Vector2(TextLeft, -28f + lift), Vector2.one * ArrowSize);

        BuildBuyButton(card, font, lift);
        card.MaxBox = BuildMaxBox(card.Rect, font, lift);
        return card;
    }

    // 동전 + 레벨당 비용. 살 수 있으면 주 행동 색, 골드가 모자라면 잠긴 색으로 흐려지고 누를 수 없다.
    private void BuildBuyButton(CardView card, TMP_FontAsset font, float lift)
    {
        JellyBoxGraphic box = JellyStyle.Box(card.Rect, "BuyButton", UIRole.Primary);
        PlaceLeft(box.rectTransform, new Vector2(ButtonLeft, lift), ButtonSize);

        // 두께를 뺀 몸 자리. 누르면 JellyPress가 함께 내린다.
        RectTransform content = MapUi.NewRect("Content", box.rectTransform);
        MapUi.Stretch(content);
        content.offsetMin = new Vector2(0f, box.PressDepth);

        card.BuyCoin = MapUi.New<IconGraphic>("Coin", content);
        card.BuyCoin.IconShape = IconGraphic.Shape.Coin;
        card.BuyCoin.raycastTarget = false;
        MapUi.Place(card.BuyCoin.rectTransform, new Vector2(0f, 0.5f), new Vector2(22f + CoinSize * 0.5f, 0f), Vector2.one * CoinSize);

        card.Cost = JellyStyle.CreateText(content, "Cost", string.Empty, font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(CoinSize * 0.5f + 6f, 0f), new Vector2(ButtonSize.x - CoinSize - 40f, ButtonSize.y));

        Button button = box.gameObject.AddComponent<Button>();
        UpgradeType type = card.Definition.Type;
        button.onClick.AddListener(() => Buy(type));
        JellyStyle.MakeButton(button, content);
        card.BuyButton = button;
        card.BuyBox = box;
    }

    // 최대 레벨: 보상 색 판에 MAX. 버튼이 아니라 누를 수 없다.
    private static GameObject BuildMaxBox(RectTransform parent, TMP_FontAsset font, float lift)
    {
        JellyBoxGraphic box = JellyStyle.Box(parent, "MaxBox", UIRole.Reward);
        box.raycastTarget = false;
        PlaceLeft(box.rectTransform, new Vector2(ButtonLeft, lift), ButtonSize);

        TMP_Text label = JellyStyle.CreateText(box.rectTransform, "Label", "MAX", font, UiText.Body, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        MapUi.Stretch(label.rectTransform);
        label.margin = new Vector4(0f, 0f, 0f, box.PressDepth);
        JellyStyle.Label(label, UIRole.Reward);
        return box.gameObject;
    }

    // 받기와 같은 소리를 낸다(새 소리 없음, GameDesign 8.10). 버튼 클릭음은 붙이지 않는다.
    private static void Buy(UpgradeType type)
    {
        if (UpgradeShop.TryBuy(type)) UiAudio.Play(SfxId.UiClaim);
    }

    // 표 순서대로, 지금 보이는 항목만 위에서부터 늘어놓는다.
    private void Arrange()
    {
        int shown = 0;
        foreach (CardView card in _cards)
        {
            bool visible = UpgradeShop.IsVisible(card.Definition.Type);
            card.Rect.gameObject.SetActive(visible);
            if (!visible) continue;

            card.Rect.anchoredPosition = new Vector2(0f, -shown * (RowHeight + RowGap));
            shown++;
        }

        if (_content != null) _content.sizeDelta = new Vector2(_content.sizeDelta.x, shown * (RowHeight + RowGap));
    }

    private void Refresh()
    {
        if (!_built) return;

        UIPalette palette = GameAssets.UIPalette;
        foreach (CardView card in _cards) RefreshCard(card, palette);
    }

    private static void RefreshCard(CardView card, UIPalette palette)
    {
        UpgradeDefinition definition = card.Definition;
        UpgradeType type = definition.Type;
        int level = UpgradeShop.Level(type);
        bool maxed = definition.IsMaxed(level);

        card.Title.text = $"{definition.Name} LV.{level}";
        card.Value.text = definition.FormatValue(level);
        card.Arrow.gameObject.SetActive(!maxed);
        card.NextValue.gameObject.SetActive(!maxed);
        if (!maxed)
        {
            // 지금 값 글자 폭 뒤에 화살표와 다음 값을 잇는다.
            card.NextValue.text = definition.FormatValue(level + 1);
            float arrowX = TextLeft + card.Value.GetPreferredValues(card.Value.text).x + ArrowGap;
            card.Arrow.rectTransform.anchoredPosition = new Vector2(arrowX, card.Arrow.rectTransform.anchoredPosition.y);
            card.NextValue.rectTransform.anchoredPosition = new Vector2(arrowX + ArrowSize + ArrowGap, card.NextValue.rectTransform.anchoredPosition.y);
        }

        card.MaxBox.SetActive(maxed);
        card.BuyButton.gameObject.SetActive(!maxed);
        if (maxed) return;

        card.Cost.text = definition.Cost.ToString("N0");
        bool canBuy = UpgradeShop.CanBuy(type);
        card.BuyButton.interactable = canBuy;
        if (canBuy)
        {
            card.BuyBox.Role = UIRole.Primary;
            UIRoleColors primary = palette.Get(UIRole.Primary);
            card.BuyCoin.color = primary.Text;
            JellyStyle.Label(card.Cost, UIRole.Primary);
        }
        else
        {
            card.BuyBox.SetColors(palette.LockedFill, palette.LockedEdge);
            card.BuyCoin.color = palette.LockedEdge;
            JellyStyle.Label(card.Cost, UIRole.Paper);   // 어두운 글자라 밑그림자를 끈다
            card.Cost.color = palette.LockedEdge;
        }
    }

    private static TMP_Text Text(RectTransform parent, string name, TMP_FontAsset font, float size, Color color, Vector2 leftPosition)
    {
        TMP_Text text = JellyStyle.CreateText(parent, name, string.Empty, font, size, color,
            new Vector2(0f, 0.5f), leftPosition, new Vector2(TextWidth, 50f));
        text.rectTransform.pivot = new Vector2(0f, 0.5f);
        text.rectTransform.anchoredPosition = leftPosition;
        text.alignment = TextAlignmentOptions.Left;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Ellipsis;
        return text;
    }

    // 부모 왼쪽 가운데 기준으로 왼쪽 끝을 leftPosition에 둔다.
    private static void PlaceLeft(RectTransform rect, Vector2 leftPosition, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = leftPosition;
        rect.sizeDelta = size;
    }
}
