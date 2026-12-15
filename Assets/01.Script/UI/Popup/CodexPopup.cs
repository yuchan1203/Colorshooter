using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 도감 팝업(GameDesign 8.11): 한 페이지에 슬라임 한 종류. 이름, 모습, 설명, 보상 받기 버튼을 보이고 좌우 화살표로 넘긴다.
// 스크롤 없이 한 쪽씩 보이므로 _scroll은 비워 둔다(ListPopup이 스크롤 도우미를 건너뛴다).
// 모든 부품은 _content 아래에 코드로 만들고 앵커는 위 가운데다. 그림은 CodexPicture가 UI Image로 겹쳐 그린다.
public class CodexPopup : ListPopup
{
    public const string UnknownName = "???";
    public const string UnknownText = "아직 만나지 못한 슬라임이에요.";
    public const string MetText = "아직 처치하지 못한 슬라임이에요.";

    private const float ContentHeight = 1240f;
    private const float PictureUnit = 280f;        // 1유닛의 화면 크기(px)
    private const float QuestionSize = 240f;       // 모르는 페이지의 큰 ?(GameDesign 7.3 예외)
    private static readonly Vector2 ArrowSize = new Vector2(84f, 98f);
    private const float ArrowX = 348f;
    private const float ArrowIconSize = 40f;
    private const float PictureY = -380f;
    private static readonly Vector2 ClaimSize = new Vector2(400f, 130f);
    private const float ClaimBottomY = -1010f;
    private const float DoneBoxY = -945f;

    private RectTransform _picture;
    private RectTransform _art;
    private TMP_Text _question;
    private TMP_Text _nameText;
    private TMP_Text _descriptionText;
    private GameObject _claimButton;
    private GameObject _doneBox;
    private int _page;

    protected override string TitleText => "도감";

    private void OnEnable() => CodexTracker.Changed += Refresh;

    private void OnDisable() => CodexTracker.Changed -= Refresh;

    private static IReadOnlyList<CodexPage> Pages => CodexConfig.Instance.Pages;

    protected override void BuildList()
    {
        SetContentHeight(ContentHeight);
        TMP_FontAsset font = Font;
        UIRoleColors paper = GameAssets.UIPalette.Get(UIRole.Paper);

        _nameText = JellyStyle.CreateText(_content, "Name", string.Empty, font, UiText.Title, paper.Text,
            new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(640f, 80f));
        _nameText.textWrappingMode = TextWrappingModes.NoWrap;

        _picture = MapUi.NewRect("Picture", _content);
        MapUi.Place(_picture, new Vector2(0.5f, 1f), new Vector2(0f, PictureY), new Vector2(780f, 520f));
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

        // 글자 칸을 왼쪽으로 줄이고 남은 자리에 동전 + 금액
        RectTransform label = (RectTransform)slime.Content.Find("Label");
        label.offsetMax = new Vector2(-146f, label.offsetMax.y);
        UIRoleColors primary = GameAssets.UIPalette.Get(UIRole.Primary);
        IconGraphic coin = MapUi.New<IconGraphic>("Coin", label);
        coin.IconShape = IconGraphic.Shape.Coin;
        coin.color = primary.Text;
        coin.raycastTarget = false;
        MapUi.Place(coin.rectTransform, new Vector2(1f, 0.5f), new Vector2(28f, 0f), new Vector2(40f, 40f));
        JellyStyle.CreateText(label, "Reward", GoldRewardConfig.Instance.CodexReward.ToString("N0"), font, UiText.Small, primary.Text,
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

    // 도감을 열면 보상을 받을 수 있는 첫 페이지부터 보인다. 없으면 첫 페이지다.
    protected override void RefreshList()
    {
        _page = 0;
        for (int i = 0; i < Pages.Count; i++)
        {
            if (CodexTracker.State(Pages[i].Id) != CodexState.Killed) continue;
            _page = i;
            break;
        }
        Refresh();
    }

    private void Turn(int direction)
    {
        int count = Pages.Count;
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

        CodexPage page = Pages[_page];
        CodexState state = CodexTracker.State(page.Id);
        bool known = state >= CodexState.Killed;

        _nameText.text = known ? page.Name : UnknownName;
        _descriptionText.text = Wrapped(known ? page.Description : state == CodexState.Met ? MetText : UnknownText);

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
            CodexPicture.Build(_art, page, PictureUnit * page.Scale, silhouette: state == CodexState.Met);
        }

        _claimButton.SetActive(state == CodexState.Killed);
        _doneBox.SetActive(state == CodexState.Claimed);
    }

    // 받기와 같은 소리를 낸다. 버튼 클릭음은 붙이지 않는다.
    private void Claim()
    {
        if (CodexTracker.Claim(Pages[_page].Id)) UiAudio.Play(SfxId.UiClaim);
    }
}
