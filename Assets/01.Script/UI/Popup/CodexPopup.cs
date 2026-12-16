using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 도감 팝업(GameDesign 8.11 슬라임, 8.11.1 아이템): 제목 아래 탭 두 개, 한 페이지에 하나씩 [분류 태그] 이름 [받기], 모습, 설명을 보이고 좌우 화살표로 넘긴다.
// 아래 미니 아이콘은 분류마다 묶음(한 줄 6개 × 3줄, CodexSheets)으로 나뉘고 양옆 작은 화살표로 묶음을 넘긴다.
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
    private const float NameWidth = 520f;          // 태그와 받기 버튼 사이(가장 긴 이름 약 480px)
    private const float RowEdgeX = 390f;           // 태그·받기 버튼이 붙는 내용 칸 가장자리
    private static readonly Vector2 TagSize = new Vector2(120f, 58f);
    private static readonly Vector2 ClaimSize = new Vector2(140f, 80f);
    private const float QuestionSize = 240f;       // 모르는 페이지의 큰 ?(GameDesign 7.3 예외)
    private static readonly Vector2 ArrowSize = new Vector2(84f, 98f);
    private const float ArrowX = 348f;
    private const float ArrowIconSize = 40f;
    private const float PictureY = -420f;
    private static readonly Vector2 PictureSize = new Vector2(780f, 440f);
    private const float DescriptionY = -740f;
    private const float SheetCaptionY = -866f;     // 지금 묶음의 분류 이름
    private const float SheetY = -1046f;           // 미니 아이콘 묶음 가운데(3줄의 가운데 줄)
    private const float MiniSize = 84f;
    private const float MiniGap = 96f;             // 가운데끼리의 거리
    private const float SheetArrowX = 336f;        // 6칸 양옆 한 칸씩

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
        public RectTransform Minis;     // 이 탭의 미니 아이콘을 모두 담는 묶음
        public List<CodexSheets.Sheet> Sheets;
        public readonly List<RectTransform> SheetRoots = new List<RectTransform>();
        public readonly List<MiniView> MiniViews = new List<MiniView>();   // 페이지 순서
    }

    private class ArrowView
    {
        public RectTransform Root;
        public GameObject Badge;
    }

    private CodexBook[] _books;   // 탭 목록. 설정 에셋을 읽으므로 BuildList에서 만든다
    private readonly List<TabView> _tabs = new List<TabView>();
    private RectTransform _picture;
    private RectTransform _art;
    private TMP_Text _question;
    private TMP_Text _nameText;
    private JellyBoxGraphic _tagBox;
    private TMP_Text _tagText;
    private TMP_Text _descriptionText;
    private GameObject _claimButton;
    private TMP_Text _rewardText;
    private GameObject _doneBox;
    private TMP_Text _sheetCaption;
    private ArrowView _sheetPrev;
    private ArrowView _sheetNext;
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
            new Vector2(0.5f, 1f), new Vector2(0f, NameY), new Vector2(NameWidth, 80f));
        _nameText.textWrappingMode = TextWrappingModes.NoWrap;
        BuildTag(font);

        _picture = MapUi.NewRect("Picture", _content);
        MapUi.Place(_picture, new Vector2(0.5f, 1f), new Vector2(0f, PictureY), PictureSize);
        _question = JellyStyle.CreateText(_picture, "Question", "?", font, QuestionSize, paper.Text,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 300f));
        _question.textWrappingMode = TextWrappingModes.NoWrap;

        BuildArrow("Prev", -ArrowX, 180f, -1);
        BuildArrow("Next", ArrowX, 0f, 1);

        _descriptionText = JellyStyle.CreateText(_content, "Description", string.Empty, font, UiText.Body, paper.Text,
            new Vector2(0.5f, 1f), new Vector2(0f, DescriptionY), new Vector2(700f, 180f));
        _descriptionText.textWrappingMode = TextWrappingModes.Normal;
        _descriptionText.alignment = TextAlignmentOptions.Center;

        BuildClaimButton(font);
        BuildDoneBox(font);

        _sheetCaption = JellyStyle.CreateText(_content, "SheetCaption", string.Empty, font, UiText.Small, paper.Text,
            new Vector2(0.5f, 1f), new Vector2(0f, SheetCaptionY), new Vector2(400f, 44f));
        _sheetCaption.textWrappingMode = TextWrappingModes.NoWrap;
        for (int i = 0; i < _books.Length; i++) BuildMinis(i);
        _sheetPrev = BuildSheetArrow("SheetPrev", -SheetArrowX, 180f, -1);
        _sheetNext = BuildSheetArrow("SheetNext", SheetArrowX, 0f, 1);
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

    // 분류 태그: 이름 줄 왼쪽 끝의 납작한 판(글을 읽는 작은 판이라 두께가 없다). 색은 탭이 정한다.
    private void BuildTag(TMP_FontAsset font)
    {
        RectTransform rect = MapUi.NewRect("Tag", _content);
        MapUi.Place(rect, new Vector2(0.5f, 1f), new Vector2(-RowEdgeX + TagSize.x * 0.5f, NameY), TagSize);
        _tagBox = rect.gameObject.AddComponent<JellyBoxGraphic>();
        _tagBox.raycastTarget = false;
        _tagBox.Flat = true;
        _tagBox.Highlight = false;
        _tagText = JellyStyle.CreateText(rect, "Label", string.Empty, font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        MapUi.Stretch(_tagText.rectTransform);
        _tagText.textWrappingMode = TextWrappingModes.NoWrap;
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

    // 받기: 이름 줄 오른쪽 끝의 주 행동 색 버튼. 자리가 좁아 동전과 금액만 쓴다(초록 바탕과 빨간 점이 받을 수 있음을 알린다).
    private void BuildClaimButton(TMP_FontAsset font)
    {
        JellyBoxGraphic box = JellyStyle.Box(_content, "ClaimButton", UIRole.Primary);
        MapUi.Place(box.rectTransform, new Vector2(0.5f, 1f), new Vector2(RowEdgeX - ClaimSize.x * 0.5f, NameY), ClaimSize);

        RectTransform body = MapUi.NewRect("Content", box.rectTransform);
        MapUi.Stretch(body);
        body.offsetMin = new Vector2(0f, box.PressDepth);
        UIRoleColors primary = GameAssets.UIPalette.Get(UIRole.Primary);
        IconGraphic coin = MapUi.New<IconGraphic>("Coin", body);
        coin.IconShape = IconGraphic.Shape.Coin;
        coin.color = primary.Text;
        coin.raycastTarget = false;
        MapUi.Place(coin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(-34f, 0f), new Vector2(36f, 36f));
        _rewardText = JellyStyle.CreateText(body, "Reward", string.Empty, font, UiText.Small, primary.Text,
            new Vector2(0.5f, 0.5f), new Vector2(18f, 0f), new Vector2(70f, 44f));
        _rewardText.textWrappingMode = TextWrappingModes.NoWrap;

        Button button = box.gameObject.AddComponent<Button>();
        button.onClick.AddListener(Claim);
        JellyStyle.MakeButton(button, body);
        _claimButton = box.gameObject;
    }

    // 받음: 받기 버튼 자리에 빈 칸 색 판과 흰 글자. 버튼이 아니라 누를 수 없다.
    private void BuildDoneBox(TMP_FontAsset font)
    {
        UIPalette palette = GameAssets.UIPalette;
        RectTransform rect = MapUi.NewRect("DoneBox", _content);
        MapUi.Place(rect, new Vector2(0.5f, 1f), new Vector2(RowEdgeX - ClaimSize.x * 0.5f, NameY), ClaimSize);
        JellyBoxGraphic box = rect.gameObject.AddComponent<JellyBoxGraphic>();
        box.SetColors(palette.EmptyFill, palette.EmptyEdge);
        box.raycastTarget = false;

        TMP_Text label = JellyStyle.CreateText(rect, "Label", "받음", font, UiText.Small, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        MapUi.Stretch(label.rectTransform);
        label.margin = new Vector4(0f, 0f, 0f, box.PressDepth);
        _doneBox = rect.gameObject;
    }

    // 페이지마다 동그란 바로 가기 버튼 하나. 분류마다 묶음(CodexSheets)으로 나눠 묶음 하나씩 보인다.
    private void BuildMinis(int tab)
    {
        UIPalette palette = GameAssets.UIPalette;
        CodexBook book = _books[tab];
        TabView view = _tabs[tab];
        List<int> groups = new List<int>();
        for (int i = 0; i < book.Count; i++) groups.Add(book.Group(i));
        view.Sheets = CodexSheets.Split(groups);

        foreach (CodexSheets.Sheet sheet in view.Sheets)
        {
            RectTransform root = MapUi.NewRect($"Sheet_{view.SheetRoots.Count}", view.Minis);
            MapUi.Place(root, new Vector2(0.5f, 1f), new Vector2(0f, SheetY), Vector2.zero);
            view.SheetRoots.Add(root);

            for (int k = 0; k < sheet.Count; k++)
            {
                int index = sheet.Start + k;
                JellyBoxGraphic box = JellyStyle.Box(root, "Mini_" + index, UIRole.Paper);
                box.Flat = true;
                box.Highlight = false;
                box.SetColors(palette.RowFill, palette.RowEdge);
                MapUi.Place(box.rectTransform, new Vector2(0.5f, 0.5f), CodexSheets.Position(k, sheet.Count, MiniGap), Vector2.one * MiniSize);

                RectTransform body = MapUi.NewRect("Content", box.rectTransform);
                MapUi.Stretch(body);
                RectTransform art = MapUi.NewRect("Art", body);
                MapUi.Stretch(art);

                SlimeView badge = SlimeUi.Create(body, "Badge", UIRole.Danger, new Vector2(30f, 30f), SlimeEyeStyle.Open);
                badge.Body.raycastTarget = false;
                MapUi.Place(badge.Root, new Vector2(1f, 1f), new Vector2(-8f, -8f), new Vector2(30f, 30f));

                Button button = box.gameObject.AddComponent<Button>();
                button.onClick.AddListener(() => GoTo(index));
                JellyStyle.MakeButton(button, body);
                UiAudio.AddClick(button);
                view.MiniViews.Add(new MiniView { Box = box, Art = art, Badge = badge.Root.gameObject });
            }
        }
    }

    // 묶음 화살표: 미니 아이콘과 같은 크기, 가운데 줄 양옆. 그쪽 묶음에 받을 보상이 있으면 빨간 점.
    private ArrowView BuildSheetArrow(string name, float x, float rotation, int direction)
    {
        JellyBoxGraphic box = JellyStyle.Box(_content, name, UIRole.Menu);
        MapUi.Place(box.rectTransform, new Vector2(0.5f, 1f), new Vector2(x, SheetY), Vector2.one * MiniSize);

        RectTransform body = MapUi.NewRect("Content", box.rectTransform);
        MapUi.Stretch(body);
        body.offsetMin = new Vector2(0f, box.PressDepth);
        IconGraphic icon = MapUi.New<IconGraphic>("Icon", body);
        icon.IconShape = IconGraphic.Shape.ArrowRight;
        icon.color = GameAssets.UIPalette.Get(UIRole.Menu).Text;
        icon.raycastTarget = false;
        MapUi.Place(icon.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * ArrowIconSize * 0.85f);
        icon.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation);

        SlimeView badge = SlimeUi.Create(body, "Badge", UIRole.Danger, new Vector2(30f, 30f), SlimeEyeStyle.Open);
        badge.Body.raycastTarget = false;
        MapUi.Place(badge.Root, new Vector2(1f, 1f), new Vector2(-4f, 6f), new Vector2(30f, 30f));

        Button button = box.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => TurnSheet(direction));
        JellyStyle.MakeButton(button, body);
        UiAudio.AddClick(button);
        return new ArrowView { Root = box.rectTransform, Badge = badge.Root.gameObject };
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

    // 묶음을 넘기면 그 묶음의 첫 페이지로 간다. 마지막 다음은 처음으로 이어진다.
    private void TurnSheet(int direction)
    {
        List<CodexSheets.Sheet> sheets = _tabs[_tab].Sheets;
        int count = sheets.Count;
        int next = (CodexSheets.SheetOf(sheets, _page) + direction + count) % count;
        _page = sheets[next].Start;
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

        // 이름이 ???인 동안에는 분류 태그도 숨긴다.
        _tagBox.gameObject.SetActive(known);
        if (known)
        {
            CodexTag tag = book.Tag(_page);
            _tagBox.SetColors(tag.Fill, tag.Edge);
            _tagText.text = tag.Text;
            _tagText.color = tag.TextColor;
        }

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
        RefreshSheets(book);
    }

    // 지금 페이지가 든 묶음만 보이고, 그 분류 이름(여러 묶음이면 몇째인지)을 위에 쓴다.
    private void RefreshSheets(CodexBook book)
    {
        TabView view = _tabs[_tab];
        int current = CodexSheets.SheetOf(view.Sheets, _page);
        for (int i = 0; i < view.SheetRoots.Count; i++) view.SheetRoots[i].gameObject.SetActive(i == current);

        CodexSheets.Sheet sheet = view.Sheets[current];
        string caption = book.GroupName(sheet.Group);
        _sheetCaption.text = sheet.Parts > 1 ? $"{caption} {sheet.Part + 1}/{sheet.Parts}" : caption;

        // 화살표는 아이콘이 있는 줄들의 가운데 높이에 둔다(한 줄뿐이면 그 줄 옆).
        bool many = view.Sheets.Count > 1;
        float arrowY = SheetY + CodexSheets.UsedRowsCenter(sheet.Count, MiniGap);
        foreach (ArrowView arrow in new[] { _sheetPrev, _sheetNext })
        {
            arrow.Root.gameObject.SetActive(many);
            arrow.Root.anchoredPosition = new Vector2(arrow.Root.anchoredPosition.x, arrowY);
        }
        _sheetPrev.Badge.SetActive(many && HasClaimable(book, view.Sheets, 0, current));
        _sheetNext.Badge.SetActive(many && HasClaimable(book, view.Sheets, current + 1, view.Sheets.Count));
    }

    // from 이상 to 미만 묶음에 받을 보상이 있는가
    private static bool HasClaimable(CodexBook book, List<CodexSheets.Sheet> sheets, int from, int to)
    {
        for (int s = from; s < to; s++)
        {
            for (int page = sheets[s].Start; page < sheets[s].Start + sheets[s].Count; page++)
            {
                if (book.State(page) == CodexState.Killed) return true;
            }
        }
        return false;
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

    // 받기와 같은 소리를 낸다. 버튼 클릭음은 붙이지 않는다. 코인이 버튼에서 골드 칩으로 날아간다(GameDesign 8.12).
    private void Claim()
    {
        GoldFx.Reserve(GoldFxKind.Gain, (RectTransform)_claimButton.transform);
        if (Book.Claim(_page)) UiAudio.Play(SfxId.UiClaim);
    }
}
