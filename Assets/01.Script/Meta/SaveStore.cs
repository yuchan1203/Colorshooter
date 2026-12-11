using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

// 저장 창구(GameDesign 8.7). 게임 코드는 PlayerPrefs를 직접 쓰지 않고 이것만 쓴다.
// 에디터·데스크톱은 PlayerPrefs 그대로다. 웹 빌드는 브라우저 localStorage에 문자열로 쓴다.
// itch.io는 업로드마다 게임 경로가 바뀌어 경로별로 나뉘는 PlayerPrefs(IndexedDB) 저장이 이어지지 않지만,
// localStorage는 같은 출처(도메인)면 경로가 달라도 이어진다. 키는 모두 "ColorShooter." 접두사라 같은 도메인의 다른 게임과 섞이지 않는다.
public static class SaveStore
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern string SaveStore_Get(string key);
    [DllImport("__Internal")] private static extern int SaveStore_Set(string key, string value);
    [DllImport("__Internal")] private static extern void SaveStore_Delete(string key);

    // 저장소가 막힌 환경(시크릿 창, 서드파티 저장 차단)에서도 판이 이어지도록 이번 실행의 값은 메모리에 먼저 둔다.
    private static readonly Dictionary<string, string> _memory = new Dictionary<string, string>();
    private static readonly HashSet<string> _deleted = new HashSet<string>();
    private static bool _warned;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _memory.Clear();
        _deleted.Clear();
        _warned = false;
    }

    // 없으면 null. localStorage에 없고 이 경로의 옛 PlayerPrefs에 있으면 그 값을 읽는다(같은 주소로 다시 연 예전 저장).
    private static string Read(string key)
    {
        if (_memory.TryGetValue(key, out string cached)) return cached;
        if (_deleted.Contains(key)) return null;
        string value = SaveStore_Get(key);
        if (value == null && PlayerPrefs.HasKey(key)) value = ReadLegacy(key);
        if (value != null) _memory[key] = value;
        return value;
    }

    // PlayerPrefs는 형을 알아야 읽을 수 있어 문자열·실수·정수 순으로 기본값과 다르게 나오는 것을 쓴다.
    private static string ReadLegacy(string key)
    {
        string s = PlayerPrefs.GetString(key, "\u0001");
        if (s != "\u0001") return s;
        float f = PlayerPrefs.GetFloat(key, float.NaN);
        if (!float.IsNaN(f)) return f.ToString("R", CultureInfo.InvariantCulture);
        return PlayerPrefs.GetInt(key, 0).ToString(CultureInfo.InvariantCulture);
    }

    private static void Write(string key, string value)
    {
        _memory[key] = value;
        _deleted.Remove(key);
        if (SaveStore_Set(key, value) == 0 && !_warned)
        {
            _warned = true;
            Debug.LogWarning("[SaveStore] 브라우저 저장소에 쓰지 못했습니다. 이번 실행 동안만 기억합니다.");
        }
    }

    public static bool HasKey(string key) => Read(key) != null;

    public static void DeleteKey(string key)
    {
        _memory.Remove(key);
        _deleted.Add(key);
        SaveStore_Delete(key);
        PlayerPrefs.DeleteKey(key);
    }

    public static int GetInt(string key, int fallback = 0)
    {
        string s = Read(key);
        return s != null && int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : fallback;
    }

    public static float GetFloat(string key, float fallback = 0f)
    {
        string s = Read(key);
        return s != null && float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float v) ? v : fallback;
    }

    public static string GetString(string key, string fallback = "") => Read(key) ?? fallback;

    public static void SetInt(string key, int value) => Write(key, value.ToString(CultureInfo.InvariantCulture));
    public static void SetFloat(string key, float value) => Write(key, value.ToString("R", CultureInfo.InvariantCulture));
    public static void SetString(string key, string value) => Write(key, value ?? string.Empty);

    // localStorage는 쓰는 즉시 남는다.
    public static void Save() { }
#else
    public static bool HasKey(string key) => PlayerPrefs.HasKey(key);
    public static void DeleteKey(string key) => PlayerPrefs.DeleteKey(key);
    public static int GetInt(string key, int fallback = 0) => PlayerPrefs.GetInt(key, fallback);
    public static float GetFloat(string key, float fallback = 0f) => PlayerPrefs.GetFloat(key, fallback);
    public static string GetString(string key, string fallback = "") => PlayerPrefs.GetString(key, fallback);
    public static void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
    public static void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
    public static void SetString(string key, string value) => PlayerPrefs.SetString(key, value);
    public static void Save() => PlayerPrefs.Save();
#endif
}
