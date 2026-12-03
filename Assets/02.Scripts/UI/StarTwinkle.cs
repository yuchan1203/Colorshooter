using UnityEngine;
using UnityEngine.UI;

// 스테이지 지도 노드의 얻은 별을 살아 있게 보이게 한다. 별마다 다른 박자로 살짝 커졌다 작아지고 밝기가 흔들리며,
// 몇 초에 한 번 십자 반짝이(GlintGraphic)가 스친다. StageMapView가 화면에 보이는 노드의 얻은 별만 켠다(enabled).
// 꺼지면 원래 크기·밝기로 돌아간다. 박자는 시드로 정해 매번 같다.
public class StarTwinkle : MonoBehaviour
{
    private const float MinPeriod = 0.8f;
    private const float MaxPeriod = 1.2f;
    private const float PulseAmount = 0.08f;      // 가장 클 때 +8%
    private const float ShimmerRatio = 1.37f;     // 밝기는 크기와 다른 박자로 흔들어 단조롭지 않게 한다
    private const float MinBrightness = 0.9f;     // 더 어두우면 금색이 탁한 황토색으로 보인다
    private const float GlintDuration = 0.5f;
    private const float FirstGlintMin = 0.3f;     // 화면에 들어오자마자 모든 별이 한꺼번에 반짝이지 않게 첫 반짝임을 흩어 둔다
    private const float MinGlintInterval = 2f;
    private const float MaxGlintInterval = 5f;
    private const float GlintTurn = 60f;          // 반짝이는 동안 도는 각도

    private Graphic _star;
    private GlintGraphic _glint;
    private System.Random _rng;
    private float _period;
    private float _phase;
    private float _nextGlint;
    private float _glintStart = -1f;

    public void Init(int seed, Graphic star, GlintGraphic glint)
    {
        _rng = new System.Random(seed);
        _star = star;
        _glint = glint;
        _period = Mathf.Lerp(MinPeriod, MaxPeriod, (float)_rng.NextDouble());
        _phase = (float)_rng.NextDouble();
        ScheduleGlint(FirstGlintMin, MaxGlintInterval);
        HideGlint();
    }

    private void OnEnable()
    {
        // 화면 밖에 있는 동안 지난 반짝임은 건너뛴다.
        if (_rng != null && _nextGlint < Time.unscaledTime) ScheduleGlint(FirstGlintMin, MaxGlintInterval);
    }

    private void Update()
    {
        if (_star == null) return;

        float time = Time.unscaledTime;
        float beat = 0.5f + 0.5f * Mathf.Sin((time / _period + _phase) * Mathf.PI * 2f);
        transform.localScale = Vector3.one * (1f + PulseAmount * beat);

        float shimmer = 0.5f + 0.5f * Mathf.Sin((time / (_period * ShimmerRatio) + _phase * 0.6f) * Mathf.PI * 2f);
        float brightness = Mathf.Lerp(MinBrightness, 1f, shimmer);
        _star.canvasRenderer.SetColor(new Color(brightness, brightness, brightness, 1f));

        UpdateGlint(time);
    }

    private void UpdateGlint(float time)
    {
        if (_glint == null) return;

        if (_glintStart < 0f)
        {
            if (time < _nextGlint) return;
            _glintStart = time;
            _glint.gameObject.SetActive(true);
        }

        float progress = (time - _glintStart) / GlintDuration;
        if (progress >= 1f)
        {
            HideGlint();
            ScheduleGlint(MinGlintInterval, MaxGlintInterval);
            return;
        }

        RectTransform rect = _glint.rectTransform;
        rect.localScale = Vector3.one * Mathf.Sin(progress * Mathf.PI);
        rect.localEulerAngles = new Vector3(0f, 0f, -GlintTurn * progress);
    }

    private void ScheduleGlint(float min, float max)
    {
        _nextGlint = Time.unscaledTime + Mathf.Lerp(min, max, (float)_rng.NextDouble());
    }

    private void HideGlint()
    {
        _glintStart = -1f;
        if (_glint != null) _glint.gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        transform.localScale = Vector3.one;
        if (_star != null) _star.canvasRenderer.SetColor(Color.white);
        HideGlint();
    }
}
