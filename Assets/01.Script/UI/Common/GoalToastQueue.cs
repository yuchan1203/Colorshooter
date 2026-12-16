using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 판 결과로 새로 달성한 업적·퀘스트를 화면 위쪽에 알림(토스트)으로 하나씩 띄운다.
// 알림은 차례로 나타나 위로 떠오르다 사라지고, 나타날 때마다 업적·퀘스트 소리를 낸다. 결과 팝업보다 위에 그려지도록 별도 Canvas에 둔다.
// 게임오버 때는 timeScale이 0이므로 모든 연출은 unscaled 시간으로 돈다.
public class GoalToastQueue : MonoBehaviour
{
    private const float StartDelay = 0.2f;      // 알림을 받은 뒤(필요하면 waitWhile이 끝난 뒤) 시작까지 기다리는 시간
    private const float Interval = 0.55f;       // 알림 사이 간격
    private const float Lifetime = 2.2f;
    private const float PopDuration = 0.25f;
    private const float FadeDuration = 0.4f;
    private const float RiseSpeed = 170f;       // 간격 동안 알림 높이만큼 올라가 겹치지 않는다
    private const float ToastHeight = 84f;
    private const float HorizontalPadding = 44f;
    private const float MaxWidth = 960f;
    public const int MergeCount = 5;            // 업적과 퀘스트 단계를 합해 이 수 이상이면 알림 하나로 합친다

    [SerializeField] private RectTransform _root;
    [SerializeField] private TMP_FontAsset _font;
    [SerializeField] private float _startY = -330f;   // 화면 위쪽 기준 첫 위치

    private readonly Queue<(string Message, GoalKind Kind)> _pending = new Queue<(string, GoalKind)>();
    private Coroutine _runner;
    private Func<bool> _waitWhile;

    // 업적을 먼저, 퀘스트를 뒤에 띄운다. 합해 MergeCount개 이상이면 한 줄로 합친다.
    // waitWhile이 참인 동안은 시작하지 않는다(결과 팝업 소리와 겹치지 않게).
    public void Enqueue(IReadOnlyList<GoalAchievement> goals, Func<bool> waitWhile = null)
    {
        if (goals == null || goals.Count == 0) return;

        // 머리말 색: 업적은 보상(꿀색), 퀘스트는 주 행동(초록) 바탕색
        UIPalette palette = GameAssets.UIPalette;
        string achievementTag = Tag("업적", palette.Get(UIRole.Reward).Fill);
        string questTag = Tag("퀘스트", palette.Get(UIRole.Primary).Fill);
        foreach ((string message, GoalKind kind) in BuildMessages(goals, achievementTag, questTag)) _pending.Enqueue((message, kind));

        _waitWhile = waitWhile;
        if (_runner == null) _runner = StartCoroutine(Run());
    }

    // 알림 문구 목록. 화면 없이 시험할 수 있게 따로 뒀다. 태그는 머리말(업적·퀘스트)을 감싸는 문자열이다.
    // 합친 알림의 소리는 업적이 하나라도 있으면 업적 소리, 아니면 퀘스트 소리다.
    public static List<(string Message, GoalKind Kind)> BuildMessages(IReadOnlyList<GoalAchievement> goals,
        string achievementTag = "업적", string questTag = "퀘스트")
    {
        List<(string, GoalKind)> messages = new List<(string, GoalKind)>();
        if (goals == null || goals.Count == 0) return messages;

        int achievements = 0, quests = 0;
        foreach (GoalAchievement goal in goals)
        {
            if (goal.Goal.Kind == GoalKind.Achievement) achievements++;
            else quests++;
        }

        if (goals.Count >= MergeCount)
        {
            // 가운뎃점은 UI 글꼴에 없어 쓰지 않는다.
            string text = achievements > 0 && quests > 0
                ? $"{achievementTag} {achievements}개, {questTag} {quests}개 달성!"
                : achievements > 0 ? $"{achievementTag} {achievements}개 달성!" : $"{questTag} {quests}개 달성!";
            messages.Add((text, achievements > 0 ? GoalKind.Achievement : GoalKind.Quest));
            return messages;
        }

        foreach (GoalAchievement goal in goals)
        {
            if (goal.Goal.Kind == GoalKind.Achievement) messages.Add(($"{achievementTag}  {goal.Title} 달성!", GoalKind.Achievement));
        }
        foreach (GoalAchievement goal in goals)
        {
            if (goal.Goal.Kind == GoalKind.Quest) messages.Add(($"{questTag}  {goal.Title} 완료!", GoalKind.Quest));
        }
        return messages;
    }

    private static string Tag(string label, Color color) => $"<color=#{ColorUtility.ToHtmlStringRGB(color)}>{label}</color>";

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

        // 어두운 판 알약에 흰 글자(윤곽색 밑그림자). 글자는 두께를 뺀 몸 가운데에 둔다.
        JellyBoxGraphic background = JellyStyle.Box(parent, "Toast", UIRole.Dark);
        background.Radius = 999f;
        background.raycastTarget = false;
        background.gameObject.AddComponent<CanvasGroup>();
        RectTransform rect = background.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, _startY);
        rect.sizeDelta = new Vector2(MaxWidth, ToastHeight);
        float depth = background.PressDepth;

        TMP_Text text = JellyStyle.CreateText(rect, "Text", message, _font, UiText.Body, Color.white,
            new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MaxWidth, ToastHeight));
        text.textWrappingMode = TextWrappingModes.NoWrap;
        JellyStyle.Label(text, UIRole.Dark);
        float width = Mathf.Min(MaxWidth, text.GetPreferredValues(message).x + HorizontalPadding * 2f);
        rect.sizeDelta = new Vector2(width, ToastHeight);
        text.rectTransform.sizeDelta = new Vector2(width - HorizontalPadding, ToastHeight - depth);
        text.rectTransform.anchoredPosition = new Vector2(0f, depth * 0.5f);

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
            toast.localScale = Vector3.one * JellyMotion.Pop(pop);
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
