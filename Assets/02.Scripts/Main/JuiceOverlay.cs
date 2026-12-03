using UnityEngine;
using UnityEngine.UI;

// Juice의 화면 덮개: 화면 전체 번쩍임과 가장자리 비네트. 실제 시간으로 흘러 히트스톱·일시정지 중에도 사라진다.
// 비네트는 피격(빨강)이 먼저고, 피격이 없으면 Juice가 넘겨준 상황 색(룰 반전·안전 구역)을 깐다.
public sealed class JuiceOverlay
{
    // 피격 비네트가 옅어지는 시간. 이보다 길게 띄우면 남은 시간이 이만큼이 될 때까지 진하게 머문다.
    private const float HurtFadeTime = 0.5f;

    private readonly Image _vignette, _flash;
    private Color _flashColor;
    private float _flashRemaining, _flashDuration = 0.01f;
    private float _hurtRemaining;

    public JuiceOverlay(Transform parent)
    {
        Sprite vignetteSprite = ProcSprites.Create(64, (x, y) =>
        {
            float d = Mathf.Sqrt(x * x + y * y);
            return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.3f, d));
        });

        GameObject canvasObj = new GameObject("JuiceOverlay");
        canvasObj.transform.SetParent(parent, false);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;

        _vignette = CreateFullImage("Vignette", canvasObj.transform, vignetteSprite);
        _flash = CreateFullImage("Flash", canvasObj.transform, null);
    }

    // color의 알파에서 시작해 duration초 동안 사라진다.
    public void Flash(Color color, float duration)
    {
        _flashColor = color;
        _flashDuration = duration;
        _flashRemaining = duration;
    }

    // 빨간 피격 비네트를 seconds초 동안 띄운다.
    public void Hurt(float seconds)
    {
        _hurtRemaining = seconds;
    }

    // ambient: 피격 비네트가 없을 때 깔 색(알파 0이면 없음)
    public void Tick(float dt, Color ambient)
    {
        if (_flashRemaining > 0f)
        {
            _flashRemaining -= dt;
            float t = Mathf.Clamp01(_flashRemaining / _flashDuration);
            Color c = _flashColor;
            c.a *= t * t;
            _flash.color = c;
        }
        else if (_flash.color.a > 0f)
        {
            _flash.color = Color.clear;
        }

        if (_hurtRemaining > 0f)
        {
            _hurtRemaining -= dt;
            _vignette.color = new Color(1f, 0.05f, 0.05f, 0.8f * Mathf.Clamp01(_hurtRemaining / HurtFadeTime));
        }
        else if (ambient.a > 0f)
        {
            _vignette.color = ambient;
        }
        else if (_vignette.color.a > 0f)
        {
            _vignette.color = Color.clear;
        }
    }

    private static Image CreateFullImage(string name, Transform parent, Sprite sprite)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        Image image = obj.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        image.color = Color.clear;

        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return image;
    }
}
