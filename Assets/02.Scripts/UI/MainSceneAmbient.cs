using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

// 메인 화면 인터랙티브 배경(GameDesign 8.8). 버튼 아래 레이어인 InteractiveArea에 붙는다.
// 색 도형이 떠다니다가 누르면 터지고, 잠시 뒤 다른 자리에 새 도형이 나타난다.
// 같은 색을 3번 연속 터뜨리면 StreakCompleted를 알린다(로고 물들이기는 MainSceneUI가 한다).
// 터뜨린 수는 누적 통계(ShapesPopped)로 세어 메인 화면에서 바로 저장하고, 숨김 업적 A12를 판정한다.
// InteractiveArea 자체에는 그래픽을 두지 않아 빈 곳은 터치를 받지 않는다.
public class MainSceneAmbient : MonoBehaviour
{
    private const int ShapeCount = 8;
    private const float MinSize = 160f;              // 도형 RectTransform 한 변. 몸통 지름은 약 0.72배
    private const float MaxSize = 230f;
    private const float MinSpeed = 24f;
    private const float MaxSpeed = 52f;
    private const float ShapeAlpha = 0.9f;
    private const float IntroInterval = 0.12f;       // 처음 나타날 때 도형 사이 간격
    private const float RespawnDelayMin = 0.9f;
    private const float RespawnDelayMax = 1.6f;
    private const float TouchClearance = 160f;       // 새 도형은 방금 터진 자리에서 이만큼 떨어져 나타난다
    private const int SpawnAttempts = 16;
    private const int StreakLength = 3;
    private const float StreakColorBias = 0.3f;      // 새 도형이 방금 터뜨린 색으로 나올 확률. 연속 맞추기를 돕는다
    private const float SaveDelay = 1f;              // 연타할 때마다 쓰지 않도록 잠시 모았다가 저장한다

    // 색상환 순서(빨강 → 노랑 → 초록 → 청록 → 파랑 → 자홍). 터지는 소리는 색마다 G 장조 5음계의 다른 음을 낸다.
    private static readonly ColorType[] Palette =
    {
        ColorType.Red, ColorType.Yellow, ColorType.Green, ColorType.Cyan, ColorType.Blue, ColorType.Magenta
    };
    private static readonly int[] NoteSemitones = { -5, -3, -1, 2, 4, 7 };

    [SerializeField] private PopupManager _popupManager;
    [SerializeField] private GoalToastQueue _goalToasts;

    private readonly List<AmbientShape> _shapes = new List<AmbientShape>();
    private RectTransform _area;
    private AmbientBurst _burst;
    private JuiceAudio _audio;
    private ColorType _lastPopped = ColorType.None;
    private ColorType _streakColor = ColorType.None;
    private int _streakCount;
    private float _saveAt = -1f;

    // 같은 색을 StreakLength번 연속으로 터뜨렸을 때 그 색을 알린다.
    public event Action<ColorType> StreakCompleted;

    public Vector2 HalfSize => _area.rect.size * 0.5f;

    // 메인 화면에서 쓰는 밝은 색. 로고 글자 색에 맞췄다.
    public static Color DisplayColor(ColorType color)
    {
        return color switch
        {
            ColorType.Red => new Color32(0xFF, 0x3B, 0x3B, 0xFF),
            ColorType.Green => new Color32(0x3B, 0xFF, 0x6B, 0xFF),
            ColorType.Blue => new Color32(0x3B, 0x8C, 0xFF, 0xFF),
            ColorType.Yellow => new Color32(0xFF, 0xE2, 0x3B, 0xFF),
            ColorType.Magenta => new Color32(0xFF, 0x4D, 0xF5, 0xFF),
            ColorType.Cyan => new Color32(0x00, 0xFF, 0xFF, 0xFF),
            _ => new Color32(0xFF, 0xFF, 0xFF, 0xFF)
        };
    }

    private void Awake()
    {
        _area = (RectTransform)transform;
    }

    private void Start()
    {
        GameObject audioHost = new GameObject("AmbientAudio");
        audioHost.transform.SetParent(transform, false);
        _audio = new JuiceAudio(audioHost);

        CreateShapes();
        _burst = CreateBurstLayer();
    }

    private void Update()
    {
        if (_saveAt > 0f && Time.unscaledTime >= _saveAt) FlushSave();
    }

    private void OnDisable()
    {
        FlushSave();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) FlushSave();
    }

    // 도형이 눌렸다. 팝업이 열려 있으면 터뜨리지 않는다(보통은 팝업의 Dim이 입력을 먼저 막는다).
    public void OnShapePressed(AmbientShape shape)
    {
        if (_popupManager != null && _popupManager.HasOpenPopup) return;
        if (shape == null || !shape.IsPoppable) return;

        shape.Pop();
        if (_burst != null) _burst.Burst(shape.Position, DisplayColor(shape.ColorType), shape.IsDiamond, shape.BodyRadius);
        _audio?.Play(SfxId.ShapePop, NotePitch(shape.ColorType), 1f);

        CountPop();
        AdvanceStreak(shape.ColorType);
    }

    // 터진 도형을 잠시 뒤 다른 자리에 새 색으로 다시 내보낸다.
    public void OnShapeHidden(AmbientShape shape)
    {
        ColorType next = _lastPopped != ColorType.None && Random.value < StreakColorBias ? _lastPopped : RandomColor();
        float size = Random.Range(MinSize, MaxSize);
        Vector2 position = FindSpawnPosition(size, shape.Position);
        shape.Spawn(next, ShapeColor(next), position, size, RandomVelocity(), Random.Range(RespawnDelayMin, RespawnDelayMax));
    }

    private void CreateShapes()
    {
        // 6색이 모두 한 번씩 나오고 나머지는 무작위로 채운다.
        List<ColorType> colors = new List<ColorType>(Palette);
        while (colors.Count < ShapeCount) colors.Add(RandomColor());
        Shuffle(colors);

        for (int i = 0; i < ShapeCount; i++)
        {
            GameObject obj = new GameObject("AmbientShape", typeof(RectTransform), typeof(ShapeGraphic), typeof(AmbientShape));
            RectTransform rect = (RectTransform)obj.transform;
            rect.SetParent(_area, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);

            AmbientShape shape = obj.GetComponent<AmbientShape>();
            shape.Init(this);
            _shapes.Add(shape);

            float size = Random.Range(MinSize, MaxSize);
            shape.Spawn(colors[i], ShapeColor(colors[i]), FindSpawnPosition(size, null), size, RandomVelocity(),
                IntroInterval * (i + 1));
        }
    }

    // 조각 레이어는 도형보다 위에 그리고, 입력은 받지 않는다.
    private AmbientBurst CreateBurstLayer()
    {
        GameObject obj = new GameObject("AmbientBurst", typeof(RectTransform), typeof(AmbientBurst));
        RectTransform rect = (RectTransform)obj.transform;
        rect.SetParent(_area, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.SetAsLastSibling();

        AmbientBurst burst = obj.GetComponent<AmbientBurst>();
        burst.raycastTarget = false;
        return burst;
    }

    // 누적 통계를 올리고 숨김 업적(A12)을 판정한다. 새로 달성하면 Evaluate가 바로 저장하고 알림을 띄운다.
    private void CountPop()
    {
        PlayerStats.Data.ShapesPopped++;

        List<GoalDefinition> achieved = GoalTracker.Evaluate();
        if (achieved.Count > 0)
        {
            _saveAt = -1f;
            if (_goalToasts != null) _goalToasts.Enqueue(achieved);
            return;
        }

        _saveAt = Time.unscaledTime + SaveDelay;
    }

    private void AdvanceStreak(ColorType color)
    {
        _lastPopped = color;
        if (color == _streakColor)
        {
            _streakCount++;
        }
        else
        {
            _streakColor = color;
            _streakCount = 1;
        }

        if (_streakCount < StreakLength) return;

        _streakColor = ColorType.None;
        _streakCount = 0;
        _audio?.Play(SfxId.ShapeStreak, 1f, 1f);
        StreakCompleted?.Invoke(color);
    }

    private void FlushSave()
    {
        if (_saveAt < 0f) return;
        _saveAt = -1f;
        MetaProfile.Save();
    }

    // 다른 도형과 겹치지 않는 자리를 몇 번 뽑아 보고 가장 넓게 떨어진 곳을 고른다.
    private Vector2 FindSpawnPosition(float size, Vector2? avoid)
    {
        Vector2 half = HalfSize;
        float margin = size * 0.5f;
        Vector2 best = Vector2.zero;
        float bestScore = float.MinValue;

        for (int attempt = 0; attempt < SpawnAttempts; attempt++)
        {
            Vector2 candidate = new Vector2(
                Random.Range(-half.x + margin, half.x - margin),
                Random.Range(-half.y + margin, half.y - margin));

            float score = float.MaxValue;
            foreach (AmbientShape other in _shapes)
            {
                if (other.IsVisible) score = Mathf.Min(score, Vector2.Distance(candidate, other.Position) - other.VisualRadius);
            }
            if (avoid.HasValue) score = Mathf.Min(score, Vector2.Distance(candidate, avoid.Value) - TouchClearance);

            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
            if (score >= size) break;
        }
        return best;
    }

    private static Color ShapeColor(ColorType color)
    {
        Color c = DisplayColor(color);
        c.a = ShapeAlpha;
        return c;
    }

    private static float NotePitch(ColorType color)
    {
        int index = Array.IndexOf(Palette, color);
        return Mathf.Pow(2f, (index >= 0 ? NoteSemitones[index] : 0) / 12f);
    }

    private static ColorType RandomColor() => Palette[Random.Range(0, Palette.Length)];

    private static Vector2 RandomVelocity()
    {
        float angle = Random.value * Mathf.PI * 2f;
        return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(MinSpeed, MaxSpeed);
    }

    private static void Shuffle<T>(IList<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
