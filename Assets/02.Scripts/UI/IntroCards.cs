using System;
using System.Collections.Generic;
using UnityEngine;

// 새 요소 안내 카드 목록(GameDesign 7). Resources/IntroCards에 요소마다 한 줄: 키(스테이지 시트의 '소개 요소' 이름이나 보스 이름),
// 보일 이름, 그림 공식. 공식은 코드 없이 인스펙터에서 고친다. 문법은 IntroCardView 위쪽 주석.
[CreateAssetMenu(menuName = "ColorShooter/Intro Cards", fileName = "IntroCards")]
public class IntroCards : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        public string Key;
        public string Name;
        [TextArea(1, 4)] public string Formula;
    }

    [SerializeField] private Entry[] _entries;

    // 원색을 소개하는 스테이지에서는 조작 안내 그림(ControlGuide)을 함께 보인다.
    public const string Primary = "원색";

    private static IntroCards _cached;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _cached = null;

    public static IntroCards Load()
    {
        if (_cached == null) _cached = Resources.Load<IntroCards>("IntroCards");
        return _cached;
    }

    public static Entry Find(string key)
    {
        IntroCards cards = Load();
        if (cards == null || cards._entries == null || string.IsNullOrEmpty(key)) return null;
        foreach (Entry entry in cards._entries)
        {
            if (entry != null && entry.Key == key) return entry;
        }
        return null;
    }

    // 스테이지가 보일 카드 키: 새 기믹 스테이지는 소개 요소, 보스 스테이지는 그 보스.
    public static List<string> KeysFor(StageConfig stage)
    {
        List<string> keys = new List<string>();
        if (stage == null) return keys;
        if (stage.Kind == StageKind.Boss && !string.IsNullOrEmpty(stage.BossName)) keys.Add(stage.BossName);
        else if (stage.IntroElements != null) keys.AddRange(stage.IntroElements);
        keys.RemoveAll(k => Find(k) == null);
        return keys;
    }
}
