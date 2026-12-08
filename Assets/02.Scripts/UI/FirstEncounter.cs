using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 첫 만남 표시(GameDesign 7): 이번 스테이지가 소개하는 적이 처음 게임 영역에 들어오면 빛 고리와 이름표(`NEW 분열`)를 1초 붙인다.
// 레이저도 처음 예고할 때 같은 표시를 한다. 안내 카드에서 본 그림과 실제 적을 이어 준다. GameHUD의 Overlay에 만든다.
public class FirstEncounter : MonoBehaviour
{
    private const float ShowTime = 1.1f;
    private const float EnterMargin = 2.2f;     // 위 HUD에 가리지 않게 조금 내려온 뒤 표시한다

    // 소개 요소 → 적 종류
    private static readonly Dictionary<string, EnemyKind> ElementEnemies = new Dictionary<string, EnemyKind>
    {
        { "흰색 엘리트", EnemyKind.Elite }, { "지그재그", EnemyKind.ZigZag }, { "사격 적", EnemyKind.Shooter },
        { "흡수형", EnemyKind.Absorber }, { "분열형", EnemyKind.Splitter }, { "카멜레온", EnemyKind.Chameleon },
        { "돌진형", EnemyKind.Diver }, { "쌍둥이", EnemyKind.Twin }, { "힐러", EnemyKind.Medic }
    };

    private class Tag
    {
        public RectTransform Root;
        public RingGraphic Ring;
        public CanvasGroup Group;
        public Transform Target;
        public Vector3 Fixed;
        public float Age;
    }

    private readonly Dictionary<EnemyKind, string> _watch = new Dictionary<EnemyKind, string>();
    private readonly List<Tag> _tags = new List<Tag>();
    private string _laserName;
    private TMP_FontAsset _font;
    private Camera _camera;
    private RectTransform _root;

    public void Build(TMP_FontAsset font, Camera camera)
    {
        _font = font;
        _camera = camera;
        _root = (RectTransform)transform;
        MapUi.Stretch(_root);
    }

    private void OnEnable() => LaserLane.Warned += OnLaserWarned;

    private void OnDisable() => LaserLane.Warned -= OnLaserWarned;

    // 플레이를 시작할 때 이번 스테이지의 카드 키로 지켜볼 대상을 정한다.
    public void Watch(IReadOnlyList<string> keys, StageConfig stage)
    {
        _watch.Clear();
        _laserName = null;
        if (keys == null) return;
        foreach (string key in keys)
        {
            if (ElementEnemies.TryGetValue(key, out EnemyKind kind)) _watch[kind] = key;
            else if (key == "레이저") _laserName = "레이저";
        }
        if (stage != null && stage.Kind == StageKind.Boss && !string.IsNullOrEmpty(stage.BossName)) _watch[EnemyKind.Boss] = stage.BossName;
    }

    public void Clear()
    {
        _watch.Clear();
        _laserName = null;
        foreach (Tag tag in _tags) Destroy(tag.Root.gameObject);
        _tags.Clear();
    }

    private void OnLaserWarned(float x)
    {
        if (_laserName == null) return;
        AddTag(null, new Vector3(x, 1.5f, 0f), _laserName);
        _laserName = null;
    }

    private void Update()
    {
        if (_watch.Count > 0)
        {
            float top = PlayfieldCamera.FieldTop - EnterMargin;
            foreach (Enemy enemy in Enemy.All)
            {
                if (enemy == null || enemy.transform.position.y > top) continue;
                if (!_watch.TryGetValue(enemy.Kind, out string name)) continue;
                _watch.Remove(enemy.Kind);
                AddTag(enemy.transform, enemy.transform.position, name);
                break;
            }
        }

        for (int i = _tags.Count - 1; i >= 0; i--)
        {
            Tag tag = _tags[i];
            tag.Age += Time.deltaTime;
            if (tag.Age >= ShowTime || (tag.Target == null && tag.Fixed == Vector3.zero))
            {
                Destroy(tag.Root.gameObject);
                _tags.RemoveAt(i);
                continue;
            }
            if (tag.Target != null) tag.Fixed = tag.Target.position;
            Place(tag);
        }
    }

    private void AddTag(Transform target, Vector3 world, string name)
    {
        RectTransform root = MapUi.NewRect("NewTag", _root);
        root.sizeDelta = new Vector2(10f, 10f);
        Tag tag = new Tag { Root = root, Target = target, Fixed = world, Group = root.gameObject.AddComponent<CanvasGroup>() };

        tag.Ring = MapUi.New<RingGraphic>("Ring", root);
        tag.Ring.raycastTarget = false;
        tag.Ring.Thickness = 10f;
        tag.Ring.color = new Color(1f, 0.95f, 0.55f);
        MapUi.Place(tag.Ring.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(170f, 170f));

        UITheme theme = UIThemeStyle.Theme;
        UnityEngine.UI.Image pill = MapUi.NewImage("Pill", root, theme != null ? theme.PillPurple : null, Color.white);
        pill.type = UnityEngine.UI.Image.Type.Sliced;
        MapUi.Place(pill, new Vector2(0.5f, 0.5f), new Vector2(0f, -125f), new Vector2(Mathf.Max(200f, 46f * (name.Length + 4)), 66f));
        TMP_Text text = UIThemeStyle.CreateText(pill.rectTransform, "Text", "NEW " + name, _font, 36f, Color.white,
            new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), pill.rectTransform.sizeDelta);
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;

        _tags.Add(tag);
        Place(tag);
        UiAudio.Play(SfxId.NewElement);
    }

    // 고리는 튀어나와 넓어지며 흐려지고, 이름표는 적 아래에서 잠깐 튄 뒤 사라진다.
    private void Place(Tag tag)
    {
        Vector2 screen = RectTransformUtility.WorldToScreenPoint(_camera, tag.Fixed);
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screen, _camera, out Vector2 local))
        {
            tag.Root.anchorMin = tag.Root.anchorMax = new Vector2(0.5f, 0.5f);
            tag.Root.anchoredPosition = local;
        }
        float t = tag.Age / ShowTime;
        float pop = t < 0.15f ? PopupBase.OpenScale(t / 0.15f).x : 1f;
        tag.Root.localScale = Vector3.one * pop;
        tag.Ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.8f, 1.25f, t);
        tag.Group.alpha = t < 0.75f ? 1f : 1f - (t - 0.75f) / 0.25f;
    }
}
