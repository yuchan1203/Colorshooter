using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;

// 메인 화면: 로고, 양옆 서브 메뉴(MenuEntries), 가운데 슬라임 영역, 하단 게임 시작 버튼.
// 배경 도형 놀이(MainSceneAmbient)에서 같은 색 3연속이 나오면 로고 글자를 잠깐 그 색으로 물들인다.
public class MainSceneUI : MonoBehaviour
{
    private const float TintDuration = 1f;      // 물들었다가 돌아오기까지 전체 시간
    private const float TintInTime = 0.12f;
    private const float TintOutTime = 0.3f;
    private const float TintPunchTime = 0.35f;
    private const float TintPunchScale = 0.06f;
    private const float TitleScale = 0.8f;          // 로고를 원래 크기에서 줄이는 비율
    private const float TitleCenterY = -440f;       // 안전 영역 위 끝에서 잰 로고 가운데 높이(메뉴 3줄일 때)

    [FormerlySerializedAs("_startButton")]
    [SerializeField] private Button _stageSelectButton;
    [SerializeField] private RectTransform _titleRoot;

    [Header("서브 메뉴")]
    [Tooltip("메뉴 버튼을 코드로 만들어 넣는 양옆 열(안전 영역 위 끝 기준, pivot이 위 끝)")]
    [SerializeField] private RectTransform _leftMenu;
    [SerializeField] private RectTransform _rightMenu;
    [Tooltip("메뉴 열이 길어지면 위 여백을 그만큼 늘리는 슬라임 놀이 영역")]
    [SerializeField] private RectTransform _interactiveArea;

    [Header("팝업")]
    [SerializeField] private PopupManager _popupManager;
    [SerializeField] private GoldDisplay _goldDisplay;   // 골드 연출 층(GoldFxLayer)의 숫자·도착 자리
    [FormerlySerializedAs("_codexPopup")]
    [SerializeField] private CodexPopup _slimeCodexPopup;
    [SerializeField] private CodexPopup _itemCodexPopup;
    [SerializeField] private SettingsPopup _settingsPopup;
    [SerializeField] private StatsPopup _statsPopup;
    [SerializeField] private GoalListPopup _questPopup;
    [SerializeField] private GoalListPopup _achievementPopup;
    [SerializeField] private UpgradePopup _upgradePopup;

    [Header("배경")]
    [SerializeField] private MainSceneAmbient _ambient;

    private BubbleLogo _gameTitle;
    private Coroutine _tint;
    private readonly List<MenuEntry> _menu = new List<MenuEntry>();
    private int _menuRows;

    private enum MenuSide { Left, Right }

    private sealed class MenuEntry
    {
        public string Label;
        public IconGraphic.Shape Icon;
        public PopupBase Popup;
        public MenuSide Side;
        public Func<bool> HasBadge;     // 받을 보상이 있을 때 빨간 점. 없으면 점을 두지 않는다
        public MainMenuButton View;
        public int Row;
    }

    private static MenuEntry Menu(string label, IconGraphic.Shape icon, PopupBase popup, MenuSide side, Func<bool> hasBadge = null)
    {
        return new MenuEntry { Label = label, Icon = icon, Popup = popup, Side = side, HasBadge = hasBadge };
    }

    // 양옆 메뉴 버튼(GameDesign 8.1). 새 메뉴는 여기에 한 줄 더한다. 열 안에서는 위에서부터 이 순서로 쌓이고,
    // 열이 길어지거나 줄어드는 것은 MainMenuLayout이 맞춘다. 업그레이드에는 빨간 점이 없다(8.10).
    private IEnumerable<MenuEntry> MenuEntries()
    {
        yield return Menu("슬라임 도감", IconGraphic.Shape.Book, _slimeCodexPopup, MenuSide.Left, () => CodexTracker.HasClaimableSlimes);
        yield return Menu("아이템 도감", IconGraphic.Shape.Crate, _itemCodexPopup, MenuSide.Left, () => CodexTracker.HasClaimableItems);
        yield return Menu("업적", IconGraphic.Shape.Trophy, _achievementPopup, MenuSide.Left, () => GoalTracker.HasClaimable(GoalKind.Achievement));
        yield return Menu("퀘스트", IconGraphic.Shape.Check, _questPopup, MenuSide.Left, () => GoalTracker.HasClaimable(GoalKind.Quest));
        yield return Menu("환경설정", IconGraphic.Shape.Gear, _settingsPopup, MenuSide.Right);
        yield return Menu("통계", IconGraphic.Shape.Bars, _statsPopup, MenuSide.Right);
        yield return Menu("업그레이드", IconGraphic.Shape.ArrowUp, _upgradePopup, MenuSide.Right);
    }

    // 메뉴 버튼을 만들어 양옆 열에 쌓는다. 두 열은 긴 쪽의 줄 수에 맞춰 같은 배율을 쓴다.
    private void BuildMenu()
    {
        TMP_FontAsset font = _stageSelectButton != null ? _stageSelectButton.GetComponentInChildren<TMP_Text>(true).font : null;
        int left = 0;
        int right = 0;
        foreach (MenuEntry entry in MenuEntries())
        {
            RectTransform column = entry.Side == MenuSide.Left ? _leftMenu : _rightMenu;
            if (column == null) continue;
            entry.Row = entry.Side == MenuSide.Left ? left++ : right++;
            entry.View = MainMenuButton.Create(column, entry.Label + "Button", entry.Label, entry.Icon, font);
            MapUi.Place(entry.View.Root, new Vector2(0.5f, 1f), new Vector2(0f, MainMenuLayout.RowY(entry.Row)), MainMenuLayout.ButtonSize);
            PopupBase popup = entry.Popup;
            entry.View.Button.onClick.AddListener(() => OpenPopup(popup));
            _menu.Add(entry);
        }

        int rows = Mathf.Max(left, right);
        _menuRows = rows;
        foreach (RectTransform column in new[] { _leftMenu, _rightMenu })
        {
            if (column == null) continue;
            column.sizeDelta = new Vector2(MainMenuLayout.ButtonSize.x, MainMenuLayout.NaturalHeight(rows));
            column.localScale = Vector3.one * MainMenuLayout.Scale(rows);
        }

        // 씬의 놀이 영역 위 여백은 기본 줄 수에 맞춰져 있다. 열이 길어진 만큼 더 비운다.
        if (_interactiveArea != null)
        {
            Vector2 offset = _interactiveArea.offsetMax;
            _interactiveArea.offsetMax = new Vector2(offset.x, offset.y - MainMenuLayout.ExtraHeight(rows));
        }

        // 등장 연출은 위 줄부터, 같은 줄은 왼쪽 다음 오른쪽이다.
        _menu.Sort((a, b) => a.Row != b.Row ? a.Row.CompareTo(b.Row) : a.Side.CompareTo(b.Side));
    }

    // 앱을 켜고 메인 화면에 처음 들어올 때 프롤로그를 아직 안 봤으면 먼저 보여 준다(GameDesign 8.9).
    // 등장 연출을 시작하지 않으므로 프롤로그 뒤 메인 화면에서 긴 등장 연출이 나온다. 씬이 바뀌기 전 한 프레임은 화면을 비워 둔다.
    private bool OpenPrologueIfNeeded()
    {
        if (CampaignProgress.PrologueSeen || MainSceneIntro.HasPlayedOnce) return false;

        foreach (Canvas canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            // 클릭 이펙트 캔버스는 씬이 바뀌어도 남는 전역 객체라 끄지 않는다.
            if (canvas.GetComponent<PointerFx>() == null) canvas.enabled = false;
        }
        foreach (Camera camera in FindObjectsByType<Camera>(FindObjectsSortMode.None)) camera.cullingMask = 0;
        SceneManager.LoadScene(CampaignProgress.PrologueSceneName);
        return true;
    }

    private void Start()
    {
        if (OpenPrologueIfNeeded()) return;

        UiAudio.AddClick(_stageSelectButton);
        if (_stageSelectButton != null) _stageSelectButton.onClick.AddListener(OnStageSelectClicked);
        BuildMenu();
        if (_settingsPopup != null) _settingsPopup.ProgressChanged += RefreshStageSelectLabel;
        if (_ambient != null) _ambient.StreakCompleted += OnStreakCompleted;
        GoalTracker.Changed += RefreshBadges;
        CodexTracker.Changed += RefreshBadges;

        // 골드 연출(GameDesign 8.12)의 그림 층. 메인 캔버스 위에 별도 정렬 순서로 코드로 만든다.
        if (_goldDisplay != null) GoldFxLayer.Create(_goldDisplay.GetComponentInParent<Canvas>().rootCanvas.transform, _goldDisplay);

        // 이전 버전 저장이나 메인 화면 밖에서 바뀐 진행으로 이미 조건을 넘긴 목표를 맞춘다.
        GoalTracker.Evaluate();

        ApplyTheme();
        RefreshStageSelectLabel();
        RefreshBadges();
        MenuMusic.Play();
        PlayEntrance();
    }

    // 로고 글자 → 메뉴 버튼 → 스테이지 선택 버튼 순으로 등장한다(GameDesign 8.1).
    private void PlayEntrance()
    {
        List<Component> buttons = new List<Component>();
        foreach (MenuEntry entry in _menu) buttons.Add(entry.View.Root);
        buttons.Add(_stageSelectButton);

        MainSceneIntro intro = gameObject.AddComponent<MainSceneIntro>();
        intro.Play(_gameTitle, buttons);
    }

    // 판·슬라임 모양은 씬에 저장돼 있다. 여기서는 실행 중에만 만들 수 있는 것(글자 밑그림자 재질, 로고)을 입힌다.
    private void ApplyTheme()
    {
        JellyStyle.SetMenuBackground(Camera.main);

        if (_stageSelectButton == null) return;
        TMP_Text label = _stageSelectButton.GetComponentInChildren<TMP_Text>(true);
        Transform root = _titleRoot != null ? _titleRoot : _stageSelectButton.transform.parent;
        if (label == null || root == null) return;
        JellyStyle.Label(label, UIRole.Primary);

        // 양옆 메뉴 열(각 약 180px) 사이 가운데에 둔다. 메뉴 열 높이의 가운데 높이라 열이 길어지면 그 절반만큼 내려간다. 크기는 TitleScale로 줄인다.
        float titleY = TitleCenterY - MainMenuLayout.ExtraHeight(_menuRows) * 0.5f;
        _gameTitle = BubbleLogo.Create(root, new Vector2(0.5f, 1f), new Vector2(0f, titleY), new Vector2(700f, 320f));
        _gameTitle.Rect.localScale = Vector3.one * TitleScale;
    }

    private void RefreshStageSelectLabel()
    {
        if (_stageSelectButton == null) return;

        TMP_Text label = _stageSelectButton.GetComponentInChildren<TMP_Text>(true);
        if (label == null) return;

        // 버튼 글자 크기(제목)는 씬에 정해 두고, 둘째 줄만 작은 글 크기로 줄인다.
        int cleared = Mathf.Min(CampaignProgress.ClearedCount, CampaignProgress.TotalStages);
        label.richText = true;
        label.text = $"스테이지 선택\n<size={UiText.Small:0}>{cleared} / {CampaignProgress.TotalStages} 클리어</size>";
    }

    private void OnDestroy()
    {
        GoalTracker.Changed -= RefreshBadges;
        CodexTracker.Changed -= RefreshBadges;
        if (_ambient != null) _ambient.StreakCompleted -= OnStreakCompleted;
    }

    // 같은 색 3연속: 로고 글자가 1초 동안 그 색으로 물들었다가 돌아온다(GameDesign 8.8).
    private void OnStreakCompleted(ColorType color)
    {
        if (_gameTitle == null) return;
        if (_tint != null) StopCoroutine(_tint);
        _tint = StartCoroutine(TintTitle(MainSceneAmbient.DisplayColor(color)));
    }

    private IEnumerator TintTitle(Color tint)
    {
        RectTransform rect = _gameTitle.Rect;
        for (float t = 0f; t < TintDuration; t += Time.unscaledDeltaTime)
        {
            float amount = Mathf.Min(Mathf.Clamp01(t / TintInTime), Mathf.Clamp01((TintDuration - t) / TintOutTime));
            _gameTitle.SetTint(tint, amount);

            // 물드는 순간 한 번 살짝 튄다.
            float punch = Mathf.Sin(Mathf.Clamp01(t / TintPunchTime) * Mathf.PI);
            rect.localScale = Vector3.one * (TitleScale * (1f + TintPunchScale * punch));
            yield return null;
        }

        _gameTitle.SetTint(Color.white, 0f);
        rect.localScale = Vector3.one * TitleScale;
        _tint = null;
    }

    // 받을 보상이 있을 때 빨간 점을 켠다.
    private void RefreshBadges()
    {
        foreach (MenuEntry entry in _menu) entry.View.Badge.SetActive(entry.HasBadge != null && entry.HasBadge());
    }

    private void OpenPopup(PopupBase popup)
    {
        if (_popupManager != null) _popupManager.Open(popup);
    }

    private void OnStageSelectClicked()
    {
        // File > Build Settings에 StageSelectScene이 등록되어 있어야 한다.
        SceneManager.LoadScene(CampaignProgress.StageSelectSceneName);
    }
}
