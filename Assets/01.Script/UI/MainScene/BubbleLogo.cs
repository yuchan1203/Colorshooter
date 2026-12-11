using System.Collections.Generic;
using UnityEngine;

// 메인 화면 로고(GameDesign 8.1): 버블 글자 COLOR(글자마다 색, 흰 스티커 테두리)와 SHOOTER(흰 글자)를
// 남색 바깥 테두리로 감싸고 SHOOTER는 위로 둥글게 휜다. 실행 때 코드로 만든다.
// 글자마다 뒤층·앞층 그래픽을 따로 두어(뒤층을 모두 먼저 그림) 이웃 글자의 테두리가 하나로 이어진다.
// 등장 연출(MainSceneIntro)이 글자마다 떨어뜨리고, 색 물들이기(MainSceneUI)가 글자 색을 섞는다.
public class BubbleLogo : MonoBehaviour
{
    private sealed class Line
    {
        public string Text;
        public float Height;
        public float Baseline;     // 로고 가운데에서 잰 글자 아래 끝 높이
        public float Arc;          // 가운데가 양 끝보다 이만큼 높다
        public bool White;
    }

    private const float LetterGap = 0.04f;     // 글자 높이에 대한 글자 사이 간격(테두리끼리는 겹쳐 이어진다)

    private static readonly Line[] Lines =
    {
        new Line { Text = "COLOR", Height = 140f, Baseline = 6f, Arc = 8f, White = false },
        new Line { Text = "SHOOTER", Height = 100f, Baseline = -150f, Arc = 22f, White = true },
    };

    private sealed class Letter
    {
        public BubbleLetterGraphic Back;
        public BubbleLetterGraphic Front;
        public Vector2 Rest;
        public Color Fill;
        public bool White;
    }

    private readonly List<Letter> _letters = new List<Letter>();

    public RectTransform Rect => (RectTransform)transform;
    public int LetterCount => _letters.Count;

    public static BubbleLogo Create(Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform root = MapUi.NewRect("GameTitle", parent);
        MapUi.Place(root, anchor, position, size);
        BubbleLogo logo = root.gameObject.AddComponent<BubbleLogo>();
        logo.Build();
        return logo;
    }

    private void Build()
    {
        UIPalette palette = GameAssets.UIPalette;
        RectTransform back = MapUi.NewRect("Back", transform);
        RectTransform front = MapUi.NewRect("Front", transform);
        MapUi.Stretch(back);
        MapUi.Stretch(front);

        int colorIndex = 0;
        foreach (Line line in Lines)
        {
            float h = line.Height;
            float total = 0f;
            foreach (char ch in line.Text) total += Advance(ch, h);
            total -= LetterGap * h;

            float x = -total * 0.5f;
            float half = total * 0.5f;
            foreach (char ch in line.Text)
            {
                BubbleGlyphs.Glyph glyph = BubbleGlyphs.Get(ch);
                float w = glyph.Width * h;
                float cx = x + w * 0.5f;
                x += Advance(ch, h);

                // 위로 볼록한 포물선을 따라 놓고 그 기울기만큼 돌린다.
                float u = cx / half;
                Vector2 rest = new Vector2(cx, line.Baseline + line.Arc * (1f - u * u) + h * 0.5f);
                float angle = -Mathf.Atan(2f * line.Arc * u / half) * Mathf.Rad2Deg;

                Letter letter = new Letter
                {
                    Rest = rest,
                    White = line.White,
                    Fill = line.White ? Color.white : palette.LogoLetter(colorIndex++)
                };
                letter.Back = NewLetter(back, ch, BubbleLetterGraphic.Layer.Back, !line.White, palette.LogoOutline, rest, angle, w, h);
                letter.Front = NewLetter(front, ch, BubbleLetterGraphic.Layer.Front, !line.White, palette.LogoOutline, rest, angle, w, h);
                _letters.Add(letter);
            }
        }

        SetTint(Color.white, 0f);
    }

    private static float Advance(char ch, float h) => (BubbleGlyphs.Get(ch).Width + LetterGap) * h;

    private static BubbleLetterGraphic NewLetter(Transform parent, char ch, BubbleLetterGraphic.Layer layer, bool sticker, Color outline,
        Vector2 position, float angle, float w, float h)
    {
        BubbleLetterGraphic graphic = MapUi.New<BubbleLetterGraphic>(ch.ToString(), parent);
        MapUi.Place(graphic, new Vector2(0.5f, 0.5f), position, new Vector2(w, h));
        graphic.rectTransform.localEulerAngles = new Vector3(0f, 0f, angle);
        graphic.Setup(ch, layer, sticker, outline);
        return graphic;
    }

    // 글자 i를 제자리보다 offset만큼 위에, alpha 불투명도로 둔다(등장 연출).
    public void SetDrop(int index, float offset, float alpha)
    {
        Letter letter = _letters[index];
        Vector2 position = letter.Rest + Vector2.up * offset;
        letter.Back.rectTransform.anchoredPosition = position;
        letter.Front.rectTransform.anchoredPosition = position;
        letter.Back.canvasRenderer.SetAlpha(alpha);
        letter.Front.canvasRenderer.SetAlpha(alpha);
    }

    // 모든 글자 색을 tint 쪽으로 amount(0~1)만큼 섞는다. 0이면 본래 색이다(GameDesign 8.8 색 물들이기).
    public void SetTint(Color tint, float amount)
    {
        UIPalette palette = GameAssets.UIPalette;
        foreach (Letter letter in _letters)
        {
            Color fill = Color.Lerp(letter.Fill, tint, amount);
            if (letter.White)
            {
                Color tintEdge = UIPalette.ToneEdge(tint);
                letter.Front.SetColors(fill, Color.Lerp(palette.LogoWhiteEdge, tintEdge, amount),
                    Color.Lerp(palette.LogoWhiteShade, Color.Lerp(tint, tintEdge, 0.25f), amount));
            }
            else
            {
                Color edge = UIPalette.ToneEdge(fill);
                letter.Front.SetColors(fill, edge, Color.Lerp(fill, edge, 0.25f));
            }
        }
    }
}
