using TMPro;
using UnityEngine;
using UnityEngine.UI;

// SlimeUi.Create로 만든 슬라임 한 마리의 부품
public sealed class SlimeView
{
    public RectTransform Root;
    public SlimeGraphic Body;
    public SlimeEyes Eyes;
    public SlimeIdle Idle;
    public RectTransform Content; // 몸을 따라 움직이는 묶음. 배의 아이콘·글자를 여기에 넣는다
}

// 코드로 만드는 슬라임 UI(지도 노드, 시작·받기 버튼, 장식 슬라임). MapUi로 만들어 씬에 저장되지 않는다.
public static class SlimeUi
{
    private const float EyeRatio = 0.11f;   // 눈 지름 / 몸 높이
    private const float MaxEyeSize = 40f;
    private const float GapRatio = 1.6f;    // 두 눈 사이 / 눈 지름
    private const float EyeDrop = 0.32f;    // 몸 위 끝에서 눈 가운데까지 / 몸 높이

    // 몸(SlimeGraphic)과 숨쉬기(SlimeIdle)는 Root에, 눈은 몸을 따라 움직이는 Content 아래에 둔다.
    public static SlimeView Create(Transform parent, string name, UIRole role, Vector2 size, SlimeEyeStyle eyes)
    {
        RectTransform root = MapUi.NewRect(name, parent);
        root.sizeDelta = size;
        SlimeGraphic body = root.gameObject.AddComponent<SlimeGraphic>();
        body.Role = role;

        RectTransform content = MapUi.NewRect("Content", root);
        MapUi.Stretch(content);
        body.Content = content;

        SlimeEyes eyeGraphic = MapUi.New<SlimeEyes>("Eyes", content);
        eyeGraphic.raycastTarget = false;
        eyeGraphic.Style = eyes;
        PlaceEyes(body, eyeGraphic);

        SlimeIdle idle = root.gameObject.AddComponent<SlimeIdle>();
        return new SlimeView { Root = root, Body = body, Eyes = eyeGraphic, Idle = idle, Content = content };
    }

    // 주 행동 색 슬라임 버튼(목표 목록의 받기, 지도 정보 카드의 시작). 바닥 가운데 pivot이라 그림자가 땅에 붙은 채 출렁인다.
    // 배에 글자를 얹으려고 눈을 eyeDrop만큼 위로 올리고, 글자 칸은 몸 바닥 음영 위부터 눈 바로 아래까지다.
    // 앵커와 자리는 부르는 쪽이 정한다(pivot은 바꾸지 않는다).
    public static SlimeView CreateButton(Transform parent, string name, Vector2 size, float eyeDrop, string label,
        TMP_FontAsset font, float fontSize, out Button button)
    {
        SlimeView slime = Create(parent, name, UIRole.Primary, size, SlimeEyeStyle.Open);
        RectTransform rect = slime.Root;
        rect.pivot = new Vector2(0.5f, 0f);
        PlaceEyes(slime.Body, slime.Eyes, eyeDrop);

        Rect body = slime.Body.BodyRect;
        Rect box = rect.rect;
        float eyeBottom = body.yMax - body.height * eyeDrop - slime.Eyes.EyeSize * 0.5f;
        TextMeshProUGUI text = MapUi.New<TextMeshProUGUI>("Label", slime.Content);
        if (font != null) text.font = font;
        text.text = label;
        text.fontSize = fontSize;
        text.color = GameAssets.UIPalette.Get(UIRole.Primary).Text;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.richText = false;
        RectTransform labelRect = text.rectTransform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = new Vector2(1f, 0f);
        labelRect.pivot = new Vector2(0.5f, 0f);
        labelRect.offsetMin = new Vector2(16f, body.yMin + body.height * 0.07f - box.yMin);
        labelRect.offsetMax = new Vector2(-16f, eyeBottom - 2f - box.yMin);

        button = rect.gameObject.AddComponent<Button>();
        JellyStyle.MakeButton(button);
        return slime;
    }

    // 눈 크기는 몸 높이로만 정해 넓은 버튼에서도 둥글고, 몸 가로 가운데에 둔다.
    // drop은 몸 위 끝에서 눈 가운데까지 / 몸 높이다. 배에 글자를 두 줄 얹는 넓은 버튼은 눈을 더 위에 둔다.
    public static void PlaceEyes(SlimeGraphic body, SlimeEyes eyes, float drop = EyeDrop)
    {
        Rect rect = body.rectTransform.rect;
        Rect bodyRect = body.BodyRect;
        if (rect.width <= 0f || rect.height <= 0f) return;

        float size = Mathf.Min(bodyRect.height * EyeRatio, MaxEyeSize);
        eyes.EyeSize = size;
        eyes.Gap = size * GapRatio;

        float y = bodyRect.yMax - bodyRect.height * drop;
        Vector2 anchor = new Vector2((bodyRect.center.x - rect.xMin) / rect.width, (y - rect.yMin) / rect.height);
        RectTransform eyeRect = eyes.rectTransform;
        eyeRect.anchorMin = anchor;
        eyeRect.anchorMax = anchor;
        eyeRect.pivot = new Vector2(0.5f, 0.5f);
        eyeRect.anchoredPosition = Vector2.zero;
        eyeRect.sizeDelta = new Vector2(size * 2.6f + eyes.Gap, size * 1.2f);
    }
}
