using System.Collections.Generic;
using TMPro;
using UnityEngine;

// 메인 화면 등장 연출(GameDesign 8.1): 로고 글자가 차례로 떨어져 튀고, 부제가 나타나고, 메뉴 버튼과 스테이지 선택 버튼이 차례로 튀어 오른다.
// 앱을 켜고 처음 들어올 때는 길게, 다른 화면에서 돌아올 때는 짧게 한다. 메뉴 화면이라 실제 시간으로 돈다.
public class MainSceneIntro : MonoBehaviour
{
    private const float DropHeight = 260f;

    private sealed class Timing
    {
        public float LetterStart;
        public float LetterGap;
        public float LetterDrop;
        public float SubtitleAt;
        public float ButtonStart;
        public float ButtonGap;
    }

    private static readonly Timing Long = new Timing
    {
        LetterStart = 0.15f, LetterGap = 0.07f, LetterDrop = 0.55f, SubtitleAt = 1.1f, ButtonStart = 0.7f, ButtonGap = 0.09f,
    };

    private static readonly Timing Short = new Timing
    {
        LetterStart = 0f, LetterGap = 0.025f, LetterDrop = 0.35f, SubtitleAt = 0.3f, ButtonStart = 0.1f, ButtonGap = 0.04f,
    };

    private static bool _playedOnce;

    // 앱을 켠 뒤 메인 화면 등장 연출이 한 번이라도 나왔는가(다음부터는 짧은 버전). 프롤로그를 띄울 때를 정하는 데 쓴다.
    public static bool HasPlayedOnce => _playedOnce;

    private TMP_Text _title;
    private TMP_Text _subtitle;
    private readonly List<RectTransform> _buttons = new List<RectTransform>();
    private readonly List<CanvasGroup> _groups = new List<CanvasGroup>();
    private Timing _timing;
    private float _time;
    private bool _running;
    private bool _lettersDone;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _playedOnce = false;

    public void Play(TMP_Text title, TMP_Text subtitle, IEnumerable<Component> buttons)
    {
        _timing = _playedOnce ? Short : Long;
        _playedOnce = true;
        _title = title;
        _subtitle = subtitle;
        foreach (Component button in buttons)
        {
            if (button == null) continue;
            RectTransform rect = (RectTransform)button.transform;
            CanvasGroup group = rect.GetComponent<CanvasGroup>();
            if (group == null) group = rect.gameObject.AddComponent<CanvasGroup>();
            _buttons.Add(rect);
            _groups.Add(group);
        }

        _time = 0f;
        _running = true;
        _lettersDone = _title == null;
        Apply();
    }

    private void Update()
    {
        if (!_running) return;

        _time += Time.unscaledDeltaTime;
        Apply();
    }

    private void Apply()
    {
        bool busy = false;
        if (!_lettersDone) busy |= ApplyLetters();

        if (_subtitle != null)
        {
            float p = Mathf.Clamp01((_time - _timing.SubtitleAt) / 0.3f);
            _subtitle.alpha = p;
            busy |= p < 1f;
        }

        for (int i = 0; i < _buttons.Count; i++)
        {
            float p = Mathf.Clamp01((_time - (_timing.ButtonStart + i * _timing.ButtonGap)) / 0.38f);
            Vector2 scale = JellyMotion.Open(p);
            _buttons[i].localScale = new Vector3(scale.x, scale.y, 1f);
            _groups[i].alpha = Mathf.Clamp01(p / 0.3f);
            busy |= p < 1f;
        }

        if (!busy) _running = false;
    }

    // 글자마다 위에서 떨어져 바닥에 튀며 자리를 잡는다. 아직 움직이는 글자가 있으면 true.
    private bool ApplyLetters()
    {
        _title.ForceMeshUpdate();
        TMP_TextInfo info = _title.textInfo;
        bool moving = false;
        int order = 0;
        for (int i = 0; i < info.characterCount; i++)
        {
            TMP_CharacterInfo ch = info.characterInfo[i];
            if (!ch.isVisible) continue;

            float p = Mathf.Clamp01((_time - (_timing.LetterStart + order * _timing.LetterGap)) / _timing.LetterDrop);
            order++;
            moving |= p < 1f;
            float offset = (1f - BounceOut(p)) * DropHeight;
            byte alpha = (byte)(255f * Mathf.Clamp01(p * 4f));
            int vi = ch.vertexIndex;
            Vector3[] vertices = info.meshInfo[ch.materialReferenceIndex].vertices;
            Color32[] colors = info.meshInfo[ch.materialReferenceIndex].colors32;
            for (int k = 0; k < 4; k++)
            {
                vertices[vi + k].y += offset;
                colors[vi + k].a = (byte)(colors[vi + k].a * alpha / 255);
            }
        }
        _title.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);

        if (!moving)
        {
            _lettersDone = true;
            _title.ForceMeshUpdate();
        }
        return moving;
    }

    private static float BounceOut(float p)
    {
        const float n = 7.5625f;
        const float d = 2.75f;
        if (p < 1f / d) return n * p * p;
        if (p < 2f / d)
        {
            p -= 1.5f / d;
            return n * p * p + 0.75f;
        }
        if (p < 2.5f / d)
        {
            p -= 2.25f / d;
            return n * p * p + 0.9375f;
        }
        p -= 2.625f / d;
        return n * p * p + 0.984375f;
    }
}
