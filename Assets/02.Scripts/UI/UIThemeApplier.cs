using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// 씬을 수정하지 않고, 씬이 열릴 때 기존 UI 오브젝트에 UITheme 스프라이트를 입힌다.
// 오브젝트 이름으로 역할을 구분한다. (씬의 오브젝트 이름을 바꾸면 스타일이 적용되지 않는다)
public static class UIThemeApplier
{
    private static readonly Color MenuBackground = new Color(0.04f, 0.06f, 0.15f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Apply(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Apply(scene);
    }

    private static void Apply(Scene scene)
    {
        UITheme theme = Resources.Load<UITheme>("UITheme");
        if (theme == null) return;

        switch (scene.name)
        {
            case CampaignProgress.MainSceneName:
                SetMenuBackground();
                StyleMain(theme);
                break;
            case CampaignProgress.StageSelectSceneName:
                SetMenuBackground();
                StyleStageSelect(theme);
                break;
            case CampaignProgress.GameSceneName:
                StyleHud(theme);
                break;
        }
    }

    private static void SetMenuBackground()
    {
        Camera camera = Camera.main;
        if (camera == null) return;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = MenuBackground;
    }

    // ---------- 메인 화면
    private static void StyleMain(UITheme theme)
    {
        Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
        foreach (Button button in buttons)
        {
            SetSliced(button.GetComponent<Image>(), theme.ButtonGreen, Color.white, 1f);
            SetLabelColor(button, Color.white);
        }

        if (buttons.Length == 0) return;

        TMP_Text label = buttons[0].GetComponentInChildren<TMP_Text>();
        Transform canvas = buttons[0].transform.parent;
        if (label == null || canvas == null) return;

        // 제목: COLOR는 색깔 글자, SHOOTER는 흰색
        const string title =
            "<color=#00FFFF>C</color><color=#FF3B3B>O</color><color=#3BFF6B>L</color>" +
            "<color=#3B8CFF>O</color><color=#FFE23B>R</color>\nSHOOTER";
        // 세로 1080 폭에 맞도록 두 줄로 나눈다.
        CreateText(canvas, "GameTitle", title, label.font, 190f, Color.white,
            new Vector2(0.5f, 1f), new Vector2(0f, -420f), new Vector2(1000f, 440f));
        CreateText(canvas, "GameSubtitle", "색을 빼고 더해서 0으로 만들어라", label.font, 46f,
            new Color(0.75f, 0.85f, 1f),
            new Vector2(0.5f, 1f), new Vector2(0f, -740f), new Vector2(1000f, 90f));
    }

    // ---------- 스테이지 선택 화면
    private static void StyleStageSelect(UITheme theme)
    {
        foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsSortMode.None))
        {
            string name = button.name;
            Image image = button.GetComponent<Image>();

            if (name == "BackButton")
            {
                SetSliced(image, theme.ButtonOrange, Color.white, 1f);
                SetLabelColor(button, Color.white);
            }
            else if (name == "ResetButton")
            {
                SetSliced(image, theme.ButtonRed, Color.white, 1f);
                SetLabelColor(button, Color.white);
            }
            else if (name == "DevUnlockButton")
            {
                SetSliced(image, theme.ButtonNavy, Color.white, 1f);
                SetLabelColor(button, Color.white);
            }
            else if (name.StartsWith("Stage"))
            {
                // 색은 StageSelectUI가 상태에 따라 칠하므로 스프라이트만 바꾼다.
                SetSliced(image, theme.BarLight, image != null ? image.color : Color.white, 1.4f);
            }
        }

        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (text.name != "Title") continue;

            text.color = Color.white;
            text.margin = new Vector4(30f, 0f, 30f, 0f);
            AddBacking(text, theme.PillPurple, Color.white, 1f);
        }
    }

    // ---------- 게임 HUD
    private static void StyleHud(UITheme theme)
    {
        Color chip = new Color(1f, 1f, 1f, 0.95f);
        foreach (TMP_Text text in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            switch (text.name)
            {
                case "HPText":
                case "ScoreText":
                case "StageText":
                case "EffectText":
                    text.margin = new Vector4(24f, 0f, 24f, 0f);
                    AddBacking(text, theme.Chip, chip, 2f);
                    break;
                case "HintText":
                    text.margin = new Vector4(30f, 12f, 30f, 12f);
                    AddBacking(text, theme.BarDark, new Color(1f, 1f, 1f, 0.85f), 1.5f);
                    break;
                case "ToastText":
                    text.margin = new Vector4(30f, 0f, 30f, 0f);
                    AddBacking(text, theme.PillPurple, Color.white, 1.5f);
                    break;
                case "CenterText":
                    text.margin = new Vector4(60f, 60f, 60f, 60f);
                    AddBacking(text, theme.PanelLarge, new Color(1f, 1f, 1f, 0.97f), 1f);
                    break;
            }
        }
    }

    // ---------- 공용 도구
    private static void SetSliced(Image image, Sprite sprite, Color color, float pixelsPerUnitMultiplier)
    {
        if (image == null || sprite == null) return;

        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
        image.color = color;
    }

    private static void SetLabelColor(Button button, Color color)
    {
        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.color = color;
    }

    // 텍스트와 같은 영역에 배경 이미지를 텍스트 바로 뒤에 만든다.
    private static void AddBacking(TMP_Text text, Sprite sprite, Color color, float pixelsPerUnitMultiplier)
    {
        if (sprite == null) return;

        RectTransform source = text.rectTransform;
        GameObject obj = new GameObject(text.name + "_Backing", typeof(RectTransform), typeof(Image), typeof(TextBacking));
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(source.parent, false);
        rect.anchorMin = source.anchorMin;
        rect.anchorMax = source.anchorMax;
        rect.pivot = source.pivot;
        rect.anchoredPosition = source.anchoredPosition;
        rect.sizeDelta = source.sizeDelta;
        rect.SetSiblingIndex(source.GetSiblingIndex());

        Image image = obj.GetComponent<Image>();
        image.raycastTarget = false;
        SetSliced(image, sprite, color, pixelsPerUnitMultiplier);

        obj.GetComponent<TextBacking>().Bind(text, image);
    }

    private static void CreateText(Transform parent, string name, string content, TMP_FontAsset font, float size,
        Color color, Vector2 anchor, Vector2 position, Vector2 sizeDelta)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = sizeDelta;

        TextMeshProUGUI text = obj.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.richText = true;
    }
}
