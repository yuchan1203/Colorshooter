using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 도감 팝업(GameDesign 8.11 슬라임, 8.11.1 아이템): 제목 아래 탭 두 개, 한 페이지에 하나씩 이름·모습·설명·보상 받기 버튼을 보이고 좌우 화살표로 넘긴다.
// 탭마다 내용은 CodexBook(SlimeCodexBook, ItemCodexBook)이 정하고 이 팝업은 틀만 그린다.
// 스크롤 없이 한 쪽씩 보이므로 _scroll은 비워 둔다(ListPopup이 스크롤 도우미를 건너뛴다). 모든 부품은 _content 아래에 코드로 만들고 앵커는 위 가운데다.
public class CodexPopup : ListPopup
{
    public const string UnknownName = "???";
    public const string UnknownText = "아직 만나지 못한 슬라임이에요.";
    public const string MetText = "아직 처치하지 못한 슬라임이에요.";
    public const string ItemUnknownText = "아직 본 적 없는 아이템이에요.";
    public const string ItemMetText = "아직 주워 보지 못한 아이템이에요.";

    private const float ContentHeight = 1240f;
    private static readonly Vector2 TabSize = new Vector2(220f, 80f);
    private const float TabX = 124f;
    private const float TabY = -44f;
    private const float NameY = -146f;
    private static readonly Vector2 GradeSize = new Vector2(100f, 54f);
    private const float GradeGap = 16f;
    private const float QuestionSize = 240f;       // 모르는 페이지의 큰 ?(GameDesign 7.3 예외)
    private static readonly Vector2 ArrowSize = new Vector2(84f, 98f);
    private const float ArrowX = 348f;
    private const float ArrowIconSize = 40f;
    private const float PictureY = -420f;
    private static readonly Vector2 PictureSize = new Vector2(780f, 440f);
    private static readonly Vector2 ClaimSize = new Vector2(400f, 130f);
    private const float ClaimBottomY = -1010f;
    private const float DoneBoxY = -945f;
    private const float MiniSize = 84f;
    private const float MiniGap = 96f;             // 가운데끼리의 거리
    private const float MiniTopY = -1080f;

    private class MiniView
    {
        public JellyBoxGraphic Box;
        public RectTransform Art;       // 그림 또는 ?가 들어가는 칸
        public GameObject Badge;        // 받을 보상이 있다는 빨간 점
    }

    private class TabView
    {
        public JellyBoxGraphic Box;
        public TMP_Text Label;
        public GameObject Badge;
        public RectTransform Minis;     // 이 탭의 미니 아이콘 묶음
        public readonly List<MiniView> MiniViews = new List<MiniView>();
    }

    private CodexBook[] _books;   // 탭 목록. 설정 에셋을 읽으므로 BuildList에서 만든다
    private readonly List<TabView> _tabs = new List<TabView>();
    private RectTransform _picture;
    private RectTransform _art;
    private TMP_Text _question;
    private TMP_Text _nameText;
    private JellyBoxGraphic _gradeBox;
    private TMP_Text _gradeText;
    private TMP_Text _descriptionText;
    private GameObject _claimButton;
    private TMP_Text _rewardText;
    private GameObject _doneBox;
    private int _tab;
    private int _page;

    protected override string TitleText => "도감";

    protected override bool RaisesGold => true;

    private void OnEnable() => CodexTracker.Changed += Refresh;

    private void OnDisable() => CodexTracker.Changed -= Refresh;

    private CodexBook Book => _books[_tab];

    protected override void BuildList()
    {
        SetContentHeight(ContentHeight);
        TMP_FontAsset font = Font;
        UIRoleColors paper = GameAssets.UIPalette.Get(UIRole.Paper);

        _books = new CodexBook[] { new SlimeCodexBook(), new ItemCodexBook() };
        for (int i = 0; i < _books.Length; i++) BuildTab(i, font);

        _nameText = JellyStyle.CreateText(_content, "Name", string.Empty, font, UiText.Title, paper.Text,
            new Vector2(0.5f, 1f), new Vector2(0f, NameY), new Vector2(640f, 80f));
        _nameText.textWrappingMode = TextWrappingModes.NoWrap;
        BuildGradeBox(font);

        _picture = MapUi.NewRect("Picture", _content);
        MapUi.Place(_picture, new Vector2(0.5f, 1f), new Vector2(0f, PictureY), PictureSize);
        _question = JellyStyle.CreateText(_picture, "Question", "?", font, QuestionSize, paper.Text,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 300f));
        _question.textWrappingMode = TextWrappingModes.NoWrap;

        BuildArrow("Prev", -ArrowX, 180f, -1);
        BuildArrow("Next", ArrowX, 0f, 1);

        _descriptionText = JellyStyle.CreateText(_content, "Description", string.Empty, font, UiText.Body, paper.Text,
            new Vector2(0.5f, 1f), new Vector2(0f, -750f), new Vector2(700f, 200f));
        _descriptionText.textWrappingMode = TextWrappingModes.Normal;
        _descriptionText.alignment = TextAlignmentOptions.Center;

        BuildClaimButton(font);
        BuildDoneBox(font);
        for (int i = 0; i < _books.Length; i++) BuildMinis(i);
    }

    // 탭: 고른 탭은 메뉴 색 판, 나머지는 목록 줄 색의 납작한 판. 받을 보상이 있으면 빨간 점.
    private void BuildTab(int index, TMP_FontAsset font)
    {
        float x = (index - (_books.Length - 1) * 0.5f) * TabX * 2f;
        JellyBoxGraphic box = JellyStyle.Box(_content, "Tab_" + index, UIRole.Menu);
        MapUi.Place(box.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, TabY), TabSize);

        RectTransform body = MapUi.NewRect("Content", box.rectTransform);
        MapUi.Stretch(body);
        body.offsetMin = new Vector2(0f, box.PressDepth);
        TMP_Text label = JellyStyle.CreateText(body, "Label", _books[index].TabName, font, UiText.Body, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        MapUi.Stretch(label.rectTransform);
        label.textWrappingMode = TextWrappingModes.NoWrap;

        SlimeView badge = SlimeUi.Create(body, "Badge", UIRole.Danger, new Vector2(30f, 30f), SlimeEyeStyle.Open);
        badge.Body.raycastTarget = false;
        MapUi.Place(badge.Root, new Vector2(1f, 1f), new Vector2(-6f, 4f), new Vector2(30f, 30f));

        Button button = box.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => SelectTab(index));
        JellyStyle.MakeButton(button, body);
        UiAudio.AddClick(button);

        RectTransform minis = MapUi.NewRect("Minis_" + index, _content);
        MapUi.Stretch(minis);
        _tabs.Add(new TabView { Box = box, Label = label, Badge = badge.Root.gameObject, Minis = minis });
    }

    // 등급 판: 등급 색 바탕, 같은 색의 짙은 톤 윤곽과 글자(GameDesign 7.3). 이름 오른쪽에 붙는다.
    private void BuildGradeBox(TMP_FontAsset font)
    {
        RectTransform rect = MapUi.NewRect("Grade", _content);
        MapUi.Place(rect, new Vector2(0.5f, 1f), new Vector2(0f, NameY), GradeSize);
        _gradeBox = rect.gameObject.AddComponent<JellyBoxGraphic>();
        _gradeBox.raycastTarget = false;
        _gradeBox.Flat = true;       // 글을 읽는 작은 판이라 두께 없이 납작하게
        _gradeBox.Highlight = false;
        _gradeText = JellyStyle.CreateText(rect, "Label", string.Empty, font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        MapUi.Stretch(_gradeText.rectTransform);
        _gradeText.textWrappingMode = TextWrappingModes.NoWrap;
    }

    // 판 안 몸 자리(Content) 가운데에 화살표 아이콘을 둔다. 이전 화살표는 아이콘을 180도 돌린다.
    private void BuildArrow(string name, float x, float rotation, int direction)
    {
        JellyBoxGraphic box = JellyStyle.Box(_content, name, UIRole.Menu);
        MapUi.Place(box.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, PictureY), ArrowSize);

        RectTransform body = MapUi.NewRect("Content", box.rectTransform);
        MapUi.Stretch(body);
        body.offsetMin = new Vector2(0f, box.PressDepth);

        IconGraphic icon = MapUi.New<IconGraphic>("Icon", body);
        icon.IconShape = IconGraphic.Shape.ArrowRight;
        icon.color = GameAssets.UIPalette.Get(UIRole.Menu).Text;
        icon.raycastTarget = false;
        MapUi.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * ArrowIconSize);
        icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);

        Button button = box.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => Turn(direction));
        JellyStyle.MakeButton(button, body);
        UiAudio.AddClick(button);
    }

    private void BuildClaimButton(TMP_FontAsset font)
    {
        SlimeView slime = SlimeUi.CreateButton(_content, "ClaimButton", ClaimSize, 0.18f, "보상 받기", font, UiText.Body, out Button button);
        slime.Root.anchorMin = slime.Root.anchorMax = new Vector2(0.5f, 1f);
        slime.Root.anchoredPosition = new Vector2(0f, ClaimBottomY);
        button.onClick.AddListener(Claim);

        // 글자 칸을 왼쪽으로 줄이고 남은 자리에 동전 + 금액(페이지마다 다를 수 있다)
        RectTransform label = (RectTransform)slime.Content.Find("Label");
        label.offsetMax = new Vector2(-146f, label.offsetMax.y);
        UIRoleColors primary = GameAssets.UIPalette.Get(UIRole.Primary);
        IconGraphic coin = MapUi.New<IconGraphic>("Coin", label);
        coin.IconShape = IconGraphic.Shape.Coin;
        coin.color = primary.Text;
        coin.raycastTarget = false;
        MapUi.Place(coin.rectTransform, new Vector2(1f, 0.5f), new Vector2(28f, 0f), new Vector2(40f, 40f));
        _rewardText = JellyStyle.CreateText(label, "Reward", string.Empty, font, UiText.Small, primary.Text,
            new Vector2(1f, 0.5f), new Vector2(88f, 0f), new Vector2(70f, 44f));
        _claimButton = slime.Root.gameObject;
    }

    // 받음: 빈 칸 색 판에 흰 글자. 버튼이 아니라 누를 수 없다.
    private void BuildDoneBox(TMP_FontAsset font)
    {
        UIPalette palette = GameAssets.UIPalette;
        RectTransform rect = MapUi.NewRect("DoneBox", _content);
        MapUi.Place(rect, new Vector2(0.5f, 1f), new Vector2(0f, DoneBoxY), new Vector2(240f, 84f));
        JellyBoxGraphic box = rect.gameObject.AddComponent<JellyBoxGraphic>();
        box.SetColors(palette.EmptyFill, palette.EmptyEdge);
        box.raycastTarget = false;

        TMP_Text label = JellyStyle.CreateText(rect, "Label", "받음", font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        MapUi.Stretch(label.rectTransform);
        label.margin = new Vector4(0f, 0f, 0f, box.PressDepth);
        _doneBox = rect.gameObject;
    }

    // 페이지마다 동그란 바로 가기 버튼 하나. 줄과 자리는 탭(CodexBook)이 정한다.
    private void BuildMinis(int tab)
    {
        UIPalette palette = GameAssets.UIPalette;
        CodexBook book = _books[tab];
        TabView view = _tabs[tab];
        for (int i = 0; i < book.Count; i++)
        {
            int row = book.Row(i);
            float x = (book.Column(i) - (book.RowLength(row) - 1) * 0.5f) * MiniGap;

            JellyBoxGraphic box = JellyStyle.Box(view.Minis, "Mini_" + i, UIRole.Paper);
            box.Flat = true;
            box.Highlight = false;
            box.SetColors(palette.RowFill, palette.RowEdge);
            MapUi.Place(box.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, MiniTopY - row * MiniGap), Vector2.one * MiniSize);

            RectTransform body = MapUi.NewRect("Content", box.rectTransform);
            MapUi.Stretch(body);
            RectTransform art = MapUi.NewRect("Art", body);
            MapUi.Stretch(art);

            SlimeView badge = SlimeUi.Create(body, "Badge", UIRole.Danger, new Vector2(30f, 30f), SlimeEyeStyle.Open);
            badge.Body.raycastTarget = false;
            MapUi.Place(badge.Root, new Vector2(1f, 1f), new Vector2(-8f, -8f), new Vector2(30f, 30f));

            Button button = box.gameObject.AddComponent<Button>();
            int index = i;
            button.onClick.AddListener(() => GoTo(index));
            JellyStyle.MakeButton(button, body);
            UiAudio.AddClick(button);
            view.MiniViews.Add(new MiniView { Box = box, Art = art, Badge = badge.Root.gameObject });
        }
    }

    // 미니 아이콘의 그림은 페이지 상태를 따른다: 모름 ?, 만남 작은 실루엣, 처치(획득) 뒤 작은 그림.
    private void BuildMiniArt()
    {
        TMP_FontAsset font = Font;
        UIRoleColors paper = GameAssets.UIPalette.Get(UIRole.Paper);
        for (int tab = 0; tab < _books.Length; tab++)
        {
            CodexBook book = _books[tab];
            List<MiniView> minis = _tabs[tab].MiniViews;
            for (int i = 0; i < minis.Count; i++)
            {
                RectTransform art = minis[i].Art;
                Clear(art);

                CodexState state = book.State(i);
                if (state == CodexState.Unknown)
                {
                    TMP_Text question = JellyStyle.CreateText(art, "Question", "?", font, UiText.Body, paper.Text,
                        new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MiniSize, MiniSize));
                    question.textWrappingMode = TextWrappingModes.NoWrap;
                    continue;
                }

                RectTransform picture = MapUi.NewRect("Picture", art);
                MapUi.Stretch(picture);
                book.BuildMiniPicture(picture, i, state == CodexState.Met, MiniSize);
            }
        }
    }

    private static void Clear(RectTransform parent)
    {
        for (int c = parent.childCount - 1; c >= 0; c--)
        {
            GameObject old = parent.GetChild(c).gameObject;
            old.SetActive(false);
            Destroy(old);
        }
    }

    // 처음 열면 슬라임 탭이다. 단 아이템 쪽에만 받을 보상이 있으면 아이템 탭으로 연다(8.11.1).
    protected override void RefreshList()
    {
        _tab = 0;
        if (!_books[0].HasClaimable)
        {
            for (int i = 1; i < _books.Length; i++)
            {
                if (!_books[i].HasClaimable) continue;
                _tab = i;
                break;
            }
        }
        _page = FirstPage(Book);
        BuildMiniArt();
        Refresh();
    }

    // 탭을 고르면 그 탭에서 보상을 받을 수 있는 첫 페이지, 없으면 첫 페이지다. 마지막 페이지를 기억하지 않는다.
    private void SelectTab(int index)
    {
        if (index == _tab) return;
        _tab = index;
        _page = FirstPage(Book);
        Refresh();
    }

    private static int FirstPage(CodexBook book) => Mathf.Max(0, book.FirstClaimable);

    private void GoTo(int index)
    {
        _page = index;
        Refresh();
    }

    private void Turn(int direction)
    {
        int count = Book.Count;
        _page = (_page + direction + count) % count;
        Refresh();
    }

    private static string Wrapped(string text)
    {
        // TMP는 이 프로젝트 설정에서 한글을 낱자 단위로 끊는다. 단어마다 묶어 띄어쓰기에서만 줄이 바뀌게 한다.
        return "<nobr>" + text.Replace(" ", "</nobr> <nobr>") + "</nobr>";
    }

    private void Refresh()
    {
        if (!IsBuilt) return;

        UIPalette palette = GameAssets.UIPalette;
        RefreshTabs(palette);

        CodexBook book = Book;
        if (book.Count == 0) return;
        _page = Mathf.Clamp(_page, 0, book.Count - 1);
        CodexState state = book.State(_page);
        bool known = state >= CodexState.Killed;

        _nameText.text = known ? book.Name(_page) : UnknownName;
        _descriptionText.text = Wrapped(known ? book.Description(_page) : state == CodexState.Met ? book.MetText : book.UnknownText);
        RefreshGrade(known ? book.Grade(_page) : null);

        if (_art != null)
        {
            _art.gameObject.SetActive(false);
            Destroy(_art.gameObject);
            _art = null;
        }
        _question.gameObject.SetActive(state == CodexState.Unknown);
        if (state != CodexState.Unknown)
        {
            _art = MapUi.NewRect("Art", _picture);
            MapUi.Stretch(_art);
            book.BuildPicture(_art, _page, silhouette: state == CodexState.Met);
        }

        _claimButton.SetActive(state == CodexState.Killed);
        _rewardText.text = book.Reward(_page).ToString("N0");
        _doneBox.SetActive(state == CodexState.Claimed);

        List<MiniView> minis = _tabs[_tab].MiniViews;
        for (int i = 0; i < minis.Count; i++)
        {
            // 지금 페이지는 윤곽만 메뉴 색으로 강조하고, 받을 보상이 있으면 빨간 점을 켠다.
            minis[i].Box.SetColors(palette.RowFill, i == _page ? palette.Get(UIRole.Menu).Edge : palette.RowEdge);
            minis[i].Badge.SetActive(book.State(i) == CodexState.Killed);
        }
    }

    private void RefreshTabs(UIPalette palette)
    {
        for (int i = 0; i < _tabs.Count; i++)
        {
            TabView tab = _tabs[i];
            bool selected = i == _tab;
            tab.Minis.gameObject.SetActive(selected);
            tab.Badge.SetActive(_books[i].HasClaimable);
            if (selected)
            {
                UIRoleColors menu = palette.Get(UIRole.Menu);
                tab.Box.SetColors(menu.Fill, menu.Edge);
                tab.Label.color = menu.Text;
            }
            else
            {
                tab.Box.SetColors(palette.RowFill, palette.RowEdge);
                tab.Label.color = palette.Get(UIRole.Paper).Text;
            }
        }
    }

    // 이름 오른쪽에 등급 판을 붙이고, 이름과 판을 함께 가운데에 둔다. 등급이 없거나 이름이 ???면 숨긴다.
    private void RefreshGrade(ItemGradeDefinition grade)
    {
        _gradeBox.gameObject.SetActive(grade != null);
        if (grade == null)
        {
            _nameText.rectTransform.anchoredPosition = new Vector2(0f, NameY);
            return;
        }

        Color edge = UIPalette.ToneEdge(grade.Color);
        _gradeBox.SetColors(grade.Color, edge);
        _gradeText.text = grade.Name;
        _gradeText.color = UIPalette.ToneEdge(edge);

        float nameWidth = _nameText.GetPreferredValues(_nameText.text).x;
        float total = nameWidth + GradeGap + GradeSize.x;
        _nameText.rectTransform.anchoredPosition = new Vector2(-total * 0.5f + nameWidth * 0.5f, NameY);
        _gradeBox.rectTransform.anchoredPosition = new Vector2(total * 0.5f - GradeSize.x * 0.5f, NameY);
    }

    // 받기와 같은 소리를 낸다. 버튼 클릭음은 붙이지 않는다. 코인이 버튼에서 골드 칩으로 날아간다(GameDesign 8.12).
    private void Claim()
    {
        GoldFx.Reserve(GoldFxKind.Gain, (RectTransform)_claimButton.transform);
        if (Book.Claim(_page)) UiAudio.Play(SfxId.UiClaim);
    }
}
