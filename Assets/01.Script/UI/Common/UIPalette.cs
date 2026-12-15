using System;
using UnityEngine;

// 색 역할 하나의 바탕·윤곽(아래 두께도 이 색, 어두운 판만 UIPalette.DepthColor)·글자.
[Serializable]
public struct UIRoleColors
{
    public Color Fill;
    public Color Edge;
    public Color Text;

    public UIRoleColors(Color fill, Color edge, Color text)
    {
        Fill = fill;
        Edge = edge;
        Text = text;
    }
}

// UI 색 역할과 크기 시작값(GameDesign 7.3). UI 색은 코드에 상수로 쓰지 않고 GameAssets.UIPalette에서 꺼낸다.
// 필드 초깃값이 곧 7.3 값이라 에셋 연결이 빠져도 같은 색으로 그린다. 값을 바꾸면 초깃값·에셋·7.3 표를 함께 고친다.
[CreateAssetMenu(menuName = "ColorShooter/UI Palette", fileName = "UIPalette")]
public class UIPalette : ScriptableObject
{
    private const float NoteFade = 0.35f;

    [Header("색 역할 (바탕 · 윤곽 · 글자)")]
    [SerializeField] private UIRoleColors _primary = new UIRoleColors(Rgb(0x5FE08A), Rgb(0x24A052), Rgb(0x0E4F28));
    [SerializeField] private UIRoleColors _menu = new UIRoleColors(Rgb(0x9B7BFF), Rgb(0x5636C4), Color.white);
    [SerializeField] private UIRoleColors _back = new UIRoleColors(Rgb(0xFFA94D), Rgb(0xC96A10), Rgb(0x5A2C00));
    [SerializeField] private UIRoleColors _reward = new UIRoleColors(Rgb(0xFFD24D), Rgb(0xD08A00), Rgb(0x6A3D00));
    [SerializeField] private UIRoleColors _danger = new UIRoleColors(Rgb(0xFF6B7A), Rgb(0xC43A4A), Color.white);
    [SerializeField] private UIRoleColors _paper = new UIRoleColors(Rgb(0xFFF4E3), Rgb(0xDCAE74), Rgb(0x5A3A1A));
    [SerializeField] private UIRoleColors _dark = new UIRoleColors(Rgb(0x2C2656), Rgb(0x463D80), Color.white);

    [Header("어두운 판의 아래 두께 (윤곽이 바탕보다 밝아 두께만 따로 짙게)")]
    [SerializeField] private Color _darkDepth = Rgb(0x0D0B1D);

    [Header("글 판 안의 목록 줄")]
    [SerializeField] private Color _rowFill = Color.white;
    [SerializeField] private Color _rowEdge = Rgb(0xEED6B4);

    [Header("도감에서 아직 처치하지 못한 적의 실루엣")]
    [SerializeField] private Color _silhouette = Rgb(0x0D0B1D);

    [Header("빈 칸 (얻지 못한 별, 잃은 하트)")]
    [SerializeField] private Color _emptyFill = Rgb(0x3B3566);
    [SerializeField] private Color _emptyEdge = Rgb(0x2A2450);

    [Header("잠긴 지도 노드")]
    [SerializeField] private Color _lockedFill = Rgb(0xB9B4CC);
    [SerializeField] private Color _lockedEdge = Rgb(0x7C7795);

    [Header("메인 화면·팝업 뒤 배경 (가운데 위 → 바깥)")]
    [SerializeField] private Color _backgroundTop = Rgb(0x2A2455);
    [SerializeField] private Color _backgroundBottom = Rgb(0x15122B);

    [Header("슬라임 눈")]
    [SerializeField] private Color _eye = Rgb(0x1E1B3A);

    [Header("팝업 뒤를 가리는 막 (메인 화면 팝업과 같은 색)")]
    [SerializeField] private Color _dim = new Color(8f / 255f, 6f / 255f, 20f / 255f, 0.6f);

    [Header("게임 HUD")]
    [Tooltip("방패 아이콘, 시간 효과 칩 고리(하늘색)")]
    [SerializeField] private Color _shield = new Color(0.72f, 0.9f, 1f);
    [Tooltip("효과 칩 아이콘")]
    [SerializeField] private Color _chipIcon = new Color(0.95f, 0.97f, 1f);
    [Tooltip("보스 껍질 칩의 고리와 왕관")]
    [SerializeField] private Color _bossChip = new Color(1f, 0.85f, 0.45f);

    [Header("인트로·안내 카드")]
    [Tooltip("READY·GO! 글자 테두리, 카드 그림의 짙은 윤곽")]
    [SerializeField] private Color _ink = Rgb(0x151C30);
    [SerializeField] private Color _go = new Color(1f, 0.88f, 0.3f);
    [Tooltip("첫 만남 표시 고리")]
    [SerializeField] private Color _newRing = new Color(1f, 0.95f, 0.55f);
    [Tooltip("안내 카드 공식: 별탄, ok, no(빔도 같은 색), 터짐, 빔 가운데")]
    [SerializeField] private Color _formulaStar = new Color(1f, 0.95f, 0.6f);
    [SerializeField] private Color _formulaOk = new Color(0.35f, 0.85f, 0.4f);
    [SerializeField] private Color _formulaNo = new Color(1f, 0.35f, 0.35f);
    [SerializeField] private Color _formulaBurst = new Color(1f, 0.85f, 0.3f);
    [SerializeField] private Color _formulaBeamCore = new Color(1f, 0.9f, 0.9f);

    [Header("메인 화면의 밝은 게임 색 (로고 글자, 배경 슬라임)")]
    [SerializeField] private Color _brightRed = Rgb(0xFF3B3B);
    [SerializeField] private Color _brightGreen = Rgb(0x3BFF6B);
    [SerializeField] private Color _brightBlue = Rgb(0x3B8CFF);
    [SerializeField] private Color _brightYellow = Rgb(0xFFE23B);
    [SerializeField] private Color _brightMagenta = Rgb(0xFF4DF5);
    [SerializeField] private Color _brightCyan = Rgb(0x00FFFF);

    [Header("메인 로고 버블 글자 (COLOR 다섯 글자, 남색 바깥 테두리, 흰 SHOOTER의 윤곽과 아래쪽 색)")]
    [SerializeField] private Color[] _logoLetters =
    {
        Rgb(0x3FB4FF), Rgb(0xFF4D5E), Rgb(0x4BD865), Rgb(0xFFC83D), Rgb(0x4B7BFF)
    };
    [SerializeField] private Color _logoOutline = Rgb(0x1E1B4B);
    [SerializeField] private Color _logoWhiteEdge = Rgb(0x6C73B8);
    [SerializeField] private Color _logoWhiteShade = Rgb(0xC8CEF0);

    [Header("스테이지 지도 길 (윤곽, 아직 안 깬 길, 깬 길). 플레이 중에 바꾸면 지도에 바로 보인다")]
    [SerializeField] private Color _pathOutline = Rgb(0x6B4A2E);
    [SerializeField] private Color _pathBase = Rgb(0xF5E8CC);
    [SerializeField] private Color _pathDone = Rgb(0x86E3C3);

    [Header("크기 (1080×1920 기준 px)")]
    [SerializeField] private float _outline = 10f;
    [SerializeField] private float _depthSmall = 14f;
    [SerializeField] private float _depthLarge = 20f;
    [SerializeField] private float _radiusSmall = 44f;
    [SerializeField] private float _radiusLarge = 72f;

    public Color RowFill => _rowFill;
    public Color RowEdge => _rowEdge;
    public Color Silhouette => _silhouette;
    public Color EmptyFill => _emptyFill;
    public Color EmptyEdge => _emptyEdge;
    public Color LockedFill => _lockedFill;
    public Color LockedEdge => _lockedEdge;
    public Color BackgroundTop => _backgroundTop;
    public Color BackgroundBottom => _backgroundBottom;
    public Color Eye => _eye;
    public Color Dim => _dim;
    public Color Shield => _shield;
    public Color ChipIcon => _chipIcon;
    public Color BossChip => _bossChip;
    public Color Ink => _ink;
    public Color Go => _go;
    public Color NewRing => _newRing;
    public Color FormulaStar => _formulaStar;
    public Color FormulaOk => _formulaOk;
    public Color FormulaNo => _formulaNo;
    public Color FormulaBurst => _formulaBurst;
    public Color FormulaBeamCore => _formulaBeamCore;
    public Color LogoLetter(int index) =>
        _logoLetters != null && _logoLetters.Length > 0 ? _logoLetters[index % _logoLetters.Length] : Color.white;
    public Color LogoOutline => _logoOutline;
    public Color LogoWhiteEdge => _logoWhiteEdge;
    public Color LogoWhiteShade => _logoWhiteShade;

    public Color PathOutline => _pathOutline;
    public Color PathBase => _pathBase;
    public Color PathDone => _pathDone;

    // 인스펙터에서 값을 바꾸면 알린다. 화면을 다시 만들지 않고 색만 고쳐 보이려는 곳(지도 길)이 듣는다.
    public static event Action Changed;

    private void OnValidate() => Changed?.Invoke();

    // 설명·진행도·버전처럼 덜 중요한 글: 글 판 글자색을 바탕 쪽으로 35% 섞는다(7.3).
    public Color NoteText => Color.Lerp(_paper.Text, _paper.Fill, NoteFade);

    public float Outline => _outline;
    public float DepthSmall => _depthSmall;
    public float DepthLarge => _depthLarge;
    public float RadiusSmall => _radiusSmall;
    public float RadiusLarge => _radiusLarge;

    public UIRoleColors Get(UIRole role) => role switch
    {
        UIRole.Primary => _primary,
        UIRole.Menu => _menu,
        UIRole.Back => _back,
        UIRole.Reward => _reward,
        UIRole.Danger => _danger,
        UIRole.Paper => _paper,
        UIRole.Dark => _dark,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, null)
    };

    // 메인 화면의 밝은 게임 색. 표에 없는 색(흰색 등)은 흰색이다.
    public Color Bright(ColorType color) => color switch
    {
        ColorType.Red => _brightRed,
        ColorType.Green => _brightGreen,
        ColorType.Blue => _brightBlue,
        ColorType.Yellow => _brightYellow,
        ColorType.Magenta => _brightMagenta,
        ColorType.Cyan => _brightCyan,
        _ => Color.white
    };

    // 판 아래 두께 띠의 색. 다른 역할은 윤곽과 같고, 어두운 판만 바탕보다 짙은 색을 따로 쓴다.
    public Color DepthColor(UIRole role) => role == UIRole.Dark ? _darkDepth : Get(role).Edge;

    // 게임 색처럼 표에 없는 바탕의 윤곽. 색상은 그대로 두고 어둡게, 채도는 조금 올려 같은 색의 짙은 톤으로 만든다.
    public static Color ToneEdge(Color fill)
    {
        Color.RGBToHSV(fill, out float hue, out float saturation, out float value);
        Color edge = Color.HSVToRGB(hue, Mathf.Min(1f, saturation * 1.1f), value * 0.65f);
        edge.a = fill.a;
        return edge;
    }

    // 필드 초깃값에서 부르므로 유니티 API 없이 계산한다.
    private static Color Rgb(int hex) =>
        new Color32((byte)((hex >> 16) & 0xFF), (byte)((hex >> 8) & 0xFF), (byte)(hex & 0xFF), 255);
}
