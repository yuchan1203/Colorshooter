using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 지도의 노드 하나. 배에 번호를 쓴 슬라임과 그 위에 호 모양으로 얹은 별 3개로 이루어진다(GameDesign 7.3).
// 깬 곳은 웃는 초록, 지금 갈 곳은 통통 뛰는 꿀색, 잠긴 곳은 눈 감고 자는 회색이고, 보스는 왕관을 쓴 빨강이다.
// 무엇을 보일지는 StageMapView가 저장된 진행으로 정해 Apply로 넘긴다. 별은 폰트에 ★ 글자가 없어 벡터로 그린다.
public sealed class StageMapNode
{
    // 별 3개를 노드 위 호에 얹는다. 가운데 별이 조금 높고 양옆 별은 바깥으로 기운다. 보스 노드는 별도 크게.
    private const float StarSize = 54f;
    private const float BossStarScale = 1.2f;
    private const float StarArcAngle = 48f;     // 노드 중심에서 본 가운데 별과 양옆 별 사이 각도
    private const float StarLift = 24f;         // 별이 놓이는 호의 반지름 = 노드 반지름 + 이 값
    private const float CrownClearance = 0.24f; // 보스는 왕관 위로 별을 이만큼(노드 크기 비율) 더 올린다
    private const float StarTilt = 15f;
    private const float GlintScale = 1f;        // 십자 반짝이 크기(별 크기 대비)

    // 번호는 몸 가운데보다 몸 높이의 이 비율만큼 아래, 눈은 몸 위 끝에서 이 비율만큼 아래에 둔다.
    private const float NumberDrop = 0.12f;
    private const float EyeDrop = 0.28f;

    // 잠긴 노드를 탭하면 노드가 좌우로 짧게 흔들린다.
    private const float ShakeDuration = 0.35f;
    private const float ShakeDistance = 10f;
    private const float ShakeCycles = 3f;

    private SlimeView _slime;
    private TMP_Text _number;
    private StarGraphic[] _stars;
    private StarTwinkle[] _twinkles;
    private Vector2 _restPosition;  // Root는 바닥 가운데 pivot이라 출렁일 때 그림자가 땅에 붙어 있다
    private float _shakeStart = -1f;

    private StageMapNode(int index, bool isBoss, Vector2 position, float radius, RectTransform root)
    {
        Index = index;
        IsBoss = isBoss;
        Position = position;
        Radius = radius;
        Root = root;
    }

    public int Index { get; }
    public bool IsBoss { get; }
    public Vector2 Position { get; }    // 노드 가운데. Content 아래 끝 가운데 기준
    public float Radius { get; }
    public RectTransform Root { get; }
    public int EarnedStars { get; private set; }

    // 보스 스테이지는 노드를 크게 그린다. 잠긴 노드도 눌러서 카드(여는 조건)를 볼 수 있으므로 버튼은 늘 켜 둔다.
    public static StageMapNode Create(RectTransform content, StageMapLayout layout, int index, bool isBoss, TMP_FontAsset font, Action<int> clicked)
    {
        float size = isBoss ? layout.NodeSize * 1.3f : layout.NodeSize;
        Vector2 position = layout.NodePosition(index);

        RectTransform root = MapUi.NewRect($"Node_{index + 1:00}", content);
        MapUi.Place(root, new Vector2(0.5f, 0f), position, new Vector2(size, size));
        root.pivot = new Vector2(0.5f, 0f);
        root.anchoredPosition = position + Vector2.down * (size * 0.5f);

        StageMapNode node = new StageMapNode(index, isBoss, position, size * 0.5f, root);
        node._restPosition = root.anchoredPosition;
        node.BuildSlime(font);
        node.BuildStars(size);

        // 슬라임 몸(rect에 내접한 타원)이 눌림을 받는다. 출렁임은 별까지 노드 전체가 함께 한다.
        Button button = root.gameObject.AddComponent<Button>();
        button.onClick.AddListener(() => clicked(index));
        JellyStyle.MakeButton(button);
        return node;
    }

    // 슬라임(몸·눈)은 노드 rect를 가득 채우고, 번호는 몸을 따라 움직이는 Content에 얹는다.
    private void BuildSlime(TMP_FontAsset font)
    {
        _slime = SlimeUi.Create(Root, "Slime", UIRole.Reward, Root.sizeDelta, SlimeEyeStyle.Open);
        MapUi.Stretch(_slime.Root);
        _slime.Body.Crown = IsBoss;
        SlimeUi.PlaceEyes(_slime.Body, _slime.Eyes, EyeDrop);

        Rect body = _slime.Body.BodyRect;
        Rect box = _slime.Root.rect;
        Vector2 center = new Vector2((body.center.x - box.xMin) / box.width,
            (body.center.y - body.height * NumberDrop - box.yMin) / box.height);
        _number = NewText("Number", _slime.Content, font, (Index + 1).ToString(), UiText.Title);
        MapUi.Place(_number, center, Vector2.zero, new Vector2(body.width, UiText.Title * 1.2f));
    }

    // 별 3개를 노드 위 호에 얹는다. 별 자리를 눌러도 노드를 누른 것으로 친다.
    // 별은 슬라임 Content에 얹어 뛰고 눌릴 때 머리와 함께 움직인다(땅에 두면 뛰어오른 머리가 별을 덮는다).
    private void BuildStars(float size)
    {
        float starSize = StarSize * (IsBoss ? BossStarScale : 1f);
        float arcRadius = Radius + StarLift + (IsBoss ? size * CrownClearance : 0f);
        Vector2 center = new Vector2(0.5f, 0.5f);

        Image starHit = MapUi.NewImage("StarHit", Root, null, new Color(0f, 0f, 0f, 0f), true);
        MapUi.Place(starHit, center, new Vector2(0f, arcRadius), new Vector2(Radius * 2f, starSize * 1.4f));

        _stars = new StarGraphic[3];
        _twinkles = new StarTwinkle[3];
        for (int s = 0; s < _stars.Length; s++)
        {
            float side = 1 - s; // 왼쪽 별 +1, 가운데 0, 오른쪽 별 -1
            float angle = (90f + side * StarArcAngle) * Mathf.Deg2Rad;
            StarGraphic star = MapUi.New<StarGraphic>("Star" + s, _slime.Content);
            star.raycastTarget = false;
            MapUi.Place(star, center, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * arcRadius, Vector2.one * starSize);
            star.rectTransform.localEulerAngles = new Vector3(0f, 0f, side * StarTilt);

            // 십자 반짝이는 별 오른쪽 위에서 스친다.
            GlintGraphic glint = MapUi.New<GlintGraphic>("Glint", star.transform);
            glint.raycastTarget = false;
            MapUi.Place(glint, center, new Vector2(starSize * 0.22f, starSize * 0.2f), Vector2.one * starSize * GlintScale);

            StarTwinkle twinkle = star.gameObject.AddComponent<StarTwinkle>();
            twinkle.Init(Index * 3 + s + 1, star, glint);
            twinkle.enabled = false;

            _stars[s] = star;
            _twinkles[s] = twinkle;
        }
    }

    // ready: 스테이지 에셋이 있다(없으면 준비 중). stars: 저장된 별 개수(깬 스테이지만 쓴다). focus: 지금 도전할 스테이지.
    public void Apply(bool ready, bool unlocked, bool cleared, int stars, bool focus)
    {
        UIPalette palette = GameAssets.UIPalette;
        SlimeGraphic body = _slime.Body;

        // 잠긴 곳과 준비 중은 회색으로 자고, 보스면 왕관도 회색이다.
        if (!unlocked)
        {
            body.SetColors(palette.LockedFill, palette.LockedEdge);
            _slime.Eyes.Style = SlimeEyeStyle.Closed;
            // 짙은 글자 역할로 밑그림자를 걷은 뒤 회색 노드의 글자색(윤곽색)을 입힌다.
            JellyStyle.Label(_number, UIRole.Paper);
            _number.color = palette.LockedEdge;
        }
        else
        {
            UIRole role = IsBoss ? UIRole.Danger : cleared ? UIRole.Primary : UIRole.Reward;
            body.Role = role;
            _slime.Eyes.Style = cleared ? SlimeEyeStyle.Happy : SlimeEyeStyle.Open;
            JellyStyle.Label(_number, role);
        }
        body.CrownMatchesBody = !unlocked;
        _slime.Idle.Bounce = unlocked && !cleared && focus;

        // 열린 스테이지는 별 3칸을 보인다. 얻은 별만 보상 색으로 반짝이고 나머지는 빈 칸 색이다.
        UIRoleColors reward = palette.Get(UIRole.Reward);
        EarnedStars = cleared ? Mathf.Clamp(stars, 0, _stars.Length) : 0;
        for (int s = 0; s < _stars.Length; s++)
        {
            bool earned = s < EarnedStars;
            StarGraphic star = _stars[s];
            star.gameObject.SetActive(unlocked);
            star.SetColors(earned ? reward.Fill : palette.EmptyFill, earned ? reward.Edge : palette.EmptyEdge);
            star.Highlight = earned;
            if (!earned) _twinkles[s].enabled = false;
        }
    }

    // 얻은 별은 노드가 화면에 보이는 동안만 반짝인다.
    public void SetTwinkling(bool visible)
    {
        for (int s = 0; s < _twinkles.Length; s++)
        {
            bool on = visible && s < EarnedStars;
            if (_twinkles[s].enabled != on) _twinkles[s].enabled = on;
        }
    }

    public void StartShake()
    {
        _shakeStart = Time.unscaledTime;
    }

    // 흔들리는 중이면 true. 다 흔들리면 제자리로 돌아온다.
    public bool UpdateShake()
    {
        if (_shakeStart < 0f) return false;

        float progress = (Time.unscaledTime - _shakeStart) / ShakeDuration;
        if (progress >= 1f)
        {
            StopShake();
            return false;
        }

        float offset = Mathf.Sin(progress * ShakeCycles * Mathf.PI * 2f) * ShakeDistance * (1f - progress);
        Root.anchoredPosition = _restPosition + new Vector2(offset, 0f);
        return true;
    }

    public void StopShake()
    {
        _shakeStart = -1f;
        Root.anchoredPosition = _restPosition;
    }

    private static TMP_Text NewText(string name, Transform parent, TMP_FontAsset font, string content, float size)
    {
        TextMeshProUGUI text = MapUi.New<TextMeshProUGUI>(name, parent);
        if (font != null) text.font = font;
        text.text = content;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.raycastTarget = false;
        text.richText = false;
        return text;
    }
}
