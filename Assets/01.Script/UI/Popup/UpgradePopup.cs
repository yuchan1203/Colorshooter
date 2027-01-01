using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 업그레이드 팝업(GameDesign 8.10): 항목마다 카드 하나를 두 열로 늘어놓는다.
// 카드는 위에서부터 아이콘 옆에 이름·지금 값, 강화 횟수 칸(한 줄에 다섯), 동전 + 비용 버튼이다.
// 강화 횟수 칸은 최대 레벨만큼 있고 지금 레벨만큼 차 있다. 레벨 숫자는 따로 쓰지 않는다.
// 카드는 처음 열 때 코드로 만들고, 열 때마다 보이는 항목(클리어 수 조건)을 다시 골라 늘어놓는다.
// 버튼을 누르면 확인 없이 바로 산다. 골드가 모자라면 버튼이 흐려지고, 최대 레벨이면 버튼 자리에 MAX를 보인다.
// 목록 맨 아래의 [강화 되돌리기]는 두 번 눌러 모두 LV.0으로 되돌리고 쓴 골드를 돌려받는다.
// 보유 골드는 팝업 안에 따로 두지 않는다. 메인 화면 왼쪽 위 골드(GoldDisplay)를 열려 있는 동안 어두운 막 위로 올려 보이고
// (RaisesGold, 올리고 내리는 일은 PopupManager), 사면 그 숫자가 줄어든다.
public class UpgradePopup : ListPopup
{
    private const int Columns = 2;
    private static readonly Vector2 CardSize = new Vector2(385f, 260f);   // 두 장이 목록 폭(780)을 채우고, 네 줄과 강화 되돌리기가 목록 높이(1240)에 들어간다
    private const float CardGap = 10f;
    private const float Inset = 22f;          // 카드 왼쪽 끝에서 내용까지
    private const float IconBoxSize = 86f;
    private const float IconSize = 54f;
    private const float TextLeft = Inset + IconBoxSize + 14f;
    private static readonly float TextWidth = CardSize.x - TextLeft - Inset;
    private static readonly Vector2 ButtonSize = new Vector2(CardSize.x - Inset * 2f, 72f);
    private const float CoinSize = 40f;
    private const float CoinGap = 12f;

    // 카드 안 세로 자리(카드 가운데 기준)
    private const float IconY = 71f;
    private const float TitleY = 91f;
    private const float ValueY = 48f;
    private const float CellsY = 4f;
    private const float ButtonY = -60f;

    // 강화 횟수 칸. 한 줄에 다섯 칸씩 가운데로 모으고, 넘으면 두 줄이 된다.
    private const int CellsPerLine = 5;
    private static readonly Vector2 CellSize = new Vector2(40f, 16f);
    private const float CellGap = 8f;
    private const float CellRadius = 8f;

    // 강화 되돌리기: 버튼 위 말풍선이 마지막 카드를 잠시 가린다.
    private const float RefundHeight = 130f;
    private const float RefundGap = 14f;
    public const string RefundLabel = "강화 되돌리기";
    public const string RefundHint = "강화를 모두 되돌리고 쓴 골드를 돌려받습니다.\n한 번 더 눌러 되돌리세요.";
    public const string RefundDone = "모두 되돌렸습니다";

    private class CardView
    {
        public UpgradeDefinition Definition;
        public RectTransform Rect;
        public TMP_Text Title;
        public JellyBoxGraphic[] Cells;
        public TMP_Text Value;      // 지금 값
        public Button BuyButton;
        public JellyBoxGraphic BuyBox;
        public IconGraphic BuyCoin;
        public TMP_Text Cost;
        public GameObject MaxBox;
    }

    private readonly List<CardView> _cards = new List<CardView>();

    private RectTransform _refundRow;
    private ResetConfirmButton _refund;
    private IconGraphic _refundCoin;

    protected override string TitleText => "업그레이드";

    protected override bool RaisesGold => true;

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

    protected override void OnClosed()
    {
        if (_refund != null) _refund.Cancel();
    }

    protected override void RefreshList()
    {
        Arrange();
        Refresh();
    }

    private void OnUpgradeChanged(UpgradeType type, int level) => Refresh();

    private void OnGoldChanged(int gold, int delta) => Refresh();

    // 항목 아이콘(GameDesign 8.10 팝업). 효과와 가장 가까운 게임 속 그림을 쓴다.
    public static IconGraphic.Shape IconOf(UpgradeType type) => type switch
    {
        UpgradeType.DropChance => IconGraphic.Shape.Drop,
        UpgradeType.MaxHealth => IconGraphic.Shape.Heart,
        UpgradeType.MoveSpeed => IconGraphic.Shape.Shoe,
        UpgradeType.BulletSpeed => IconGraphic.Shape.Shot,
        UpgradeType.AttractRange => IconGraphic.Shape.Magnet,
        UpgradeType.ItemDuration => IconGraphic.Shape.Slow,
        UpgradeType.StartShield => IconGraphic.Shape.Shield,
        UpgradeType.StartSupply => IconGraphic.Shape.Crate,
        _ => IconGraphic.Shape.ArrowUp
    };

    protected override void BuildList()
    {
        TMP_FontAsset font = Font;
        foreach (UpgradeDefinition definition in UpgradeConfig.Instance.Items)
        {
            _cards.Add(BuildCard(definition, font));
        }
        BuildRefund(font);
    }

    // 목록의 마지막 줄. 카드보다 나중에 만들어 말풍선이 카드 위에 그려진다.
    private void BuildRefund(TMP_FontAsset font)
    {
        _refundRow = MapUi.NewRect("Refund", _content);
        _refundRow.anchorMin = new Vector2(0f, 1f);
        _refundRow.anchorMax = new Vector2(1f, 1f);
        _refundRow.pivot = new Vector2(0.5f, 1f);
        _refundRow.sizeDelta = new Vector2(0f, RefundHeight);

        _refund = ResetConfirmButton.Create(_refundRow, font, UIRole.Back, RefundLabel, RefundHint, RefundDone);
        _refund.Confirmed += Refund;
        _refundCoin = MapUi.New<IconGraphic>("Coin", _refund.Content);
        _refundCoin.IconShape = IconGraphic.Shape.Coin;
        _refundCoin.raycastTarget = false;
        MapUi.Place(_refundCoin.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * CoinSize);
    }

    // 코인이 버튼에서 골드 칩으로 날아간다(GameDesign 8.12 얻을 때).
    private void Refund()
    {
        GoldFx.Reserve(GoldFxKind.Gain, _refund.ButtonRect);
        UpgradeShop.TryRefundAll();
    }

    // 돌려받을 금액을 동전과 함께 보인다. 산 것이 없으면 글자만 두고 잠근다.
    private void RefreshRefund()
    {
        int amount = UpgradeShop.RefundAmount;
        _refund.SetInteractable(amount > 0);
        _refundCoin.gameObject.SetActive(amount > 0);

        TMP_Text label = _refund.Label;
        label.text = RefundLabel;
        if (amount <= 0) return;

        // 글자 가운데 맞춤은 그대로 두고, 이름과 금액 사이에 비운 칸에 동전을 놓는다.
        const float slot = CoinSize + 36f;
        float nameWidth = label.GetPreferredValues(RefundLabel).x;
        string text = $"{RefundLabel}<space={slot}>{amount:N0}";
        float width = label.GetPreferredValues(text).x;
        label.text = text;
        _refundCoin.color = GameAssets.UIPalette.Get(UIRole.Back).Text;
        _refundCoin.rectTransform.anchoredPosition = new Vector2(-width * 0.5f + nameWidth + slot * 0.5f + 6f, label.margin.w * 0.5f);
    }

    // 목록 줄 판(흰 바탕, 연한 윤곽) 위에 아이콘 판과 이름·값, 가운데 강화 횟수 칸, 아래에 구매 버튼 또는 MAX 판.
    private CardView BuildCard(UpgradeDefinition definition, TMP_FontAsset font)
    {
        UIPalette palette = GameAssets.UIPalette;
        UIRoleColors paper = palette.Get(UIRole.Paper);
        CardView card = new CardView { Definition = definition };

        card.Rect = NewRow("Card_" + definition.Type, CardSize.y, out _);
        card.Rect.anchorMin = card.Rect.anchorMax = new Vector2(0f, 1f);
        card.Rect.pivot = new Vector2(0f, 1f);
        card.Rect.sizeDelta = CardSize;

        // 아이콘: 메뉴 색 판에 흰 아이콘(메인 화면 메뉴 슬라임과 같은 색)
        JellyBoxGraphic iconBox = JellyStyle.Box(card.Rect, "IconBox", UIRole.Menu);
        iconBox.raycastTarget = false;
        PlaceLeft(iconBox.rectTransform, new Vector2(Inset, IconY), Vector2.one * IconBoxSize);
        IconGraphic icon = MapUi.New<IconGraphic>("Icon", iconBox.rectTransform);
        icon.IconShape = IconOf(definition.Type);
        icon.color = palette.Get(UIRole.Menu).Text;
        icon.raycastTarget = false;
        MapUi.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, iconBox.Depth * 0.5f), Vector2.one * IconSize);

        // 아이콘 오른쪽에 이름과 지금 값, 그 아래 강화 횟수 칸
        card.Title = Text(card.Rect, "Title", font, UiText.Body, paper.Text, new Vector2(TextLeft, TitleY));
        card.Title.enableAutoSizing = true;
        card.Title.fontSizeMin = 28f;
        card.Title.fontSizeMax = UiText.Body;
        card.Title.text = definition.Name;
        card.Cells = BuildCells(card.Rect, definition.MaxLevel, CellsY);
        card.Value = Text(card.Rect, "Value", font, UiText.Small, paper.Text, new Vector2(TextLeft, ValueY));

        BuildBuyButton(card, font);
        card.MaxBox = BuildMaxBox(card.Rect, font);
        return card;
    }

    private static JellyBoxGraphic[] BuildCells(RectTransform parent, int count, float y)
    {
        int lines = (count + CellsPerLine - 1) / CellsPerLine;
        JellyBoxGraphic[] cells = new JellyBoxGraphic[count];
        for (int i = 0; i < count; i++)
        {
            JellyBoxGraphic cell = JellyStyle.Box(parent, "Cell_" + (i + 1), UIRole.Reward);
            cell.Flat = true;
            cell.Highlight = false;
            cell.Radius = CellRadius;
            cell.raycastTarget = false;

            int line = i / CellsPerLine;
            int inLine = Mathf.Min(CellsPerLine, count - line * CellsPerLine);
            float x = (i % CellsPerLine - (inLine - 1) * 0.5f) * (CellSize.x + CellGap);
            float lineY = ((lines - 1) * 0.5f - line) * (CellSize.y + CellGap);
            MapUi.Place(cell.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(x, y + lineY), CellSize);
            cells[i] = cell;
        }
        return cells;
    }

    // 동전 + 다음 레벨 비용. 살 수 있으면 주 행동 색, 골드가 모자라면 잠긴 색으로 흐려지고 누를 수 없다.
    private void BuildBuyButton(CardView card, TMP_FontAsset font)
    {
        JellyBoxGraphic box = JellyStyle.Box(card.Rect, "BuyButton", UIRole.Primary);
        PlaceLeft(box.rectTransform, new Vector2(Inset, ButtonY), ButtonSize);

        // 두께를 뺀 몸 자리. 누르면 JellyPress가 함께 내린다.
        RectTransform content = MapUi.NewRect("Content", box.rectTransform);
        MapUi.Stretch(content);
        content.offsetMin = new Vector2(0f, box.PressDepth);

        card.BuyCoin = MapUi.New<IconGraphic>("Coin", content);
        card.BuyCoin.IconShape = IconGraphic.Shape.Coin;
        card.BuyCoin.raycastTarget = false;
        MapUi.Place(card.BuyCoin.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * CoinSize);

        card.Cost = JellyStyle.CreateText(content, "Cost", string.Empty, font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2((CoinSize + CoinGap) * 0.5f, 0f), new Vector2(ButtonSize.x - CoinSize - 40f, ButtonSize.y));

        Button button = box.gameObject.AddComponent<Button>();
        UpgradeType type = card.Definition.Type;
        button.onClick.AddListener(() => Buy(type, button));
        JellyStyle.MakeButton(button, content);
        card.BuyButton = button;
        card.BuyBox = box;
    }

    // 최대 레벨: 보상 색 판에 MAX. 버튼이 아니라 누를 수 없다.
    private static GameObject BuildMaxBox(RectTransform parent, TMP_FontAsset font)
    {
        JellyBoxGraphic box = JellyStyle.Box(parent, "MaxBox", UIRole.Reward);
        box.raycastTarget = false;
        PlaceLeft(box.rectTransform, new Vector2(Inset, ButtonY), ButtonSize);

        TMP_Text label = JellyStyle.CreateText(box.rectTransform, "Label", "MAX", font, UiText.Body, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        MapUi.Stretch(label.rectTransform);
        label.margin = new Vector4(0f, 0f, 0f, box.PressDepth);
        JellyStyle.Label(label, UIRole.Reward);
        return box.gameObject;
    }

    // 구매 성공 때 구매 소리를 낸다(GameDesign 8.10). 버튼 클릭음은 붙이지 않는다.
    // 골드 칩에서 코인이 구매 버튼으로 날아가고, 도착하면 버튼이 출렁인다(GameDesign 8.12).
    // 이 구매로 최대 레벨이 되면 버튼이 MAX 판으로 바뀌어 꺼지므로 출렁임만 건너뛴다(파티클은 버튼이 있던 자리에서 터진다).
    private static void Buy(UpgradeType type, Button button)
    {
        JellyPress press = button.GetComponent<JellyPress>();
        GoldFx.Reserve(GoldFxKind.Spend, (RectTransform)button.transform, wobble =>
        {
            if (press != null && button != null && button.gameObject.activeInHierarchy) press.Bump(wobble);
        });
        if (UpgradeShop.TryBuy(type)) UiAudio.Play(SfxId.UiUpgrade);
    }

    // 표 순서대로, 지금 보이는 항목만 위에서부터 왼쪽, 오른쪽 차례로 늘어놓는다.
    private void Arrange()
    {
        int shown = 0;
        foreach (CardView card in _cards)
        {
            bool visible = UpgradeShop.IsVisible(card.Definition.Type);
            card.Rect.gameObject.SetActive(visible);
            if (!visible) continue;

            card.Rect.anchoredPosition = new Vector2(shown % Columns * (CardSize.x + CardGap), -(shown / Columns) * (CardSize.y + CardGap));
            shown++;
        }

        int lines = (shown + Columns - 1) / Columns;
        float top = lines * (CardSize.y + CardGap) + RefundGap;
        _refundRow.anchoredPosition = new Vector2(0f, -top);
        SetContentHeight(top + RefundHeight + CardGap);
    }

    private void Refresh()
    {
        if (!IsBuilt) return;

        UIPalette palette = GameAssets.UIPalette;
        foreach (CardView card in _cards) RefreshCard(card, palette);
        RefreshRefund();
    }

    private static void RefreshCard(CardView card, UIPalette palette)
    {
        UpgradeDefinition definition = card.Definition;
        UpgradeType type = definition.Type;
        int level = UpgradeShop.Level(type);
        bool maxed = definition.IsMaxed(level);

        // 채운 칸은 보상 색, 남은 칸은 빈 칸 색(지도 노드의 별과 같은 규칙)
        for (int i = 0; i < card.Cells.Length; i++)
        {
            if (i < level) card.Cells[i].Role = UIRole.Reward;
            else card.Cells[i].SetColors(palette.EmptyFill, palette.EmptyEdge);
        }
        card.Value.text = definition.FormatValue(level);

        card.MaxBox.SetActive(maxed);
        card.BuyButton.gameObject.SetActive(!maxed);
        if (maxed) return;

        card.Cost.text = definition.CostAt(level).ToString("N0");
        // 동전과 금액을 한 묶음으로 버튼 가운데에 둔다.
        float costWidth = card.Cost.GetPreferredValues(card.Cost.text).x;
        card.BuyCoin.rectTransform.anchoredPosition = new Vector2(-(costWidth + CoinGap) * 0.5f, 0f);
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
        return LeftText(parent, name, font, size, color, leftPosition, new Vector2(TextWidth, 50f));
    }
}
