using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 판 결과로 새로 달성한 업적·퀘스트를 화면 위쪽에 알림(토스트)으로 하나씩 띄운다.
// 알림은 차례로 나타나 위로 떠오르다 사라지고, 나타날 때마다 업적·퀘스트 소리를 낸다. 결과 팝업보다 위에 그려지도록 별도 Canvas에 둔다.
// 게임오버 때는 timeScale이 0이므로 모든 연출은 unscaled 시간으로 돈다.
public class GoalToastQueue : MonoBehaviour
{
    private const float StartDelay = 0.2f;      // 결과 팝업의 별·골드 연출이 끝난 뒤 시작
    private const float Interval = 0.55f;       // 알림 사이 간격
    private const float Lifetime = 2.2f;
    private const float PopDuration = 0.25f;
    private const float FadeDuration = 0.4f;
    private const float RiseSpeed = 170f;       // 간격 동안 알림 높이만큼 올라가 겹치지 않는다
    private const float ToastHeight = 84f;
    private const float HorizontalPadding = 44f;
    private const float MaxWidth = 960f;

    private const string AchievementTag = "<color=#FFD43B>업적</color>";
    private const string QuestTag = "<color=#8CE99A>퀘스트</color>";
    private static readonly Color ToastColor = new Color(0.04f, 0.08f, 0.22f, 0.92f);

    [SerializeField] private RectTransform _root;
    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private float _startY = -330f;   // 화면 위쪽 기준 첫 위치

    private readonly Queue<(string Message, GoalKind Kind)> _pending = new Queue<(string, GoalKind)>();
    private Coroutine _runner;
    private Func<bool> _waitWhile;

    // 업적을 먼저, 퀘스트를 뒤에 띄운다. waitWhile이 참인 동안은 시작하지 않는다(결과 팝업 소리와 겹치지 않게).
    public void Enqueue(IReadOnlyList<GoalDefinition> goals, Func<bool> waitWhile = null)
    {
        if (goals == null || goals.Count == 0) return;

        foreach (GoalDefinition goal in goals)
        {
            if (goal.Kind == GoalKind.Achievement) _pending.Enqueue(($"{AchievementTag}  {goal.Title} 달성!", goal.Kind));
        }
        foreach (GoalDefinition goal in goals)
        {
            if (goal.Kind == GoalKind.Quest) _pending.Enqueue(($"{QuestTag}  {goal.Title} 완료!", goal.Kind));
        }

        _waitWhile = waitWhile;
        if (_runner == null) _runner = StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        while (_waitWhile != null && _waitWhile()) yield return null;
        yield return Wait(StartDelay);
        while (_pending.Count > 0)
        {
            (string message, GoalKind kind) = _pending.Dequeue();
            StartCoroutine(PlayToast(CreateToast(message)));
            UiAudio.Play(kind == GoalKind.Achievement ? SfxId.UiToastAchievement : SfxId.UiToastQuest);
            yield return Wait(Interval);
        }
        _runner = null;
    }

    private RectTransform CreateToast(string message)
    {
        RectTransform parent = _root != null ? _root : (RectTransform)transform;

        GameObject obj = new GameObject("Toast", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, _startY);

        Image background = obj.GetComponent<Image>();
        background.raycastTarget = false;
        background.color = ToastColor;
        UITheme theme = UIThemeStyle.Theme;
        if (theme != null) UIThemeStyle.SetSliced(background, theme.BarDark, ToastColor, 1f);

        TMP_Text text = UIThemeStyle.CreateText(rect, "Text", message, _font, 44f, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MaxWidth, ToastHeight));
        text.textWrappingMode = TextWrappingModes.NoWrap;
        float width = Mathf.Min(MaxWidth, text.GetPreferredValues(message).x + HorizontalPadding * 2f);
        rect.sizeDelta = new Vector2(width, ToastHeight);
        text.rectTransform.sizeDelta = new Vector2(width - HorizontalPadding, ToastHeight);

        return rect;
    }

    // 작게 시작해 튀어나오고, 위로 떠오르다가 끝에서 흐려지며 사라진다.
    private static IEnumerator PlayToast(RectTransform toast)
    {
        CanvasGroup group = toast.GetComponent<CanvasGroup>();
        Vector2 start = toast.anchoredPosition;

        for (float t = 0f; t < Lifetime; t += Time.unscaledDeltaTime)
        {
            float pop = Mathf.Clamp01(t / PopDuration);
            toast.localScale = Vector3.one * StageResultPanel.StarPopScale(pop);
            toast.anchoredPosition = start + Vector2.up * (RiseSpeed * t);

            float fadeIn = Mathf.Clamp01(t / (PopDuration * 0.5f));
            float fadeOut = Mathf.Clamp01((Lifetime - t) / FadeDuration);
            group.alpha = Mathf.Min(fadeIn, fadeOut);
            yield return null;
        }

        Destroy(toast.gameObject);
    }

    private static IEnumerator Wait(float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime) yield return null;
    }
}
