using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 토글 스위치 그림: 둥근 막대와 흰 손잡이. 켜짐은 주 행동 색 막대에 손잡이 오른쪽, 꺼짐은 어두운 판 색 막대에 손잡이 왼쪽이다(GameDesign 7.3).
// 막대와 손잡이는 막대 색의 짙은 톤으로 윤곽을 두른다. 손잡이 위치로도 상태가 보이므로 색만으로 구분하지 않는다.
// 가장자리를 1px 남짓 흐리게 해 계단 현상을 줄인다.
// 상태와 연출 값은 ToggleSwitch가 넣는다. 수치는 막대 높이 72 기준이고 크기에 맞춰 늘어난다.
[RequireComponent(typeof(CanvasRenderer))]
public class SwitchGraphic : MaskableGraphic
{
    private const float DesignHeight = 72f;
    private const float KnobInset = 6f;        // 막대 가장자리와 손잡이 사이
    private const float RimWidth = 5f;         // 막대 윤곽
    private const float KnobRimWidth = 4f;     // 손잡이 윤곽
    private const float PressWiden = 0.14f;    // 누르고 있을 때 손잡이가 넓어지는 비율
    private const float DimAlpha = 0.4f;
    private const int CornerSegments = 8;

    private readonly List<Vector2> _inner = new List<Vector2>();
    private readonly List<Vector2> _outer = new List<Vector2>();

    private float _progress;
    private float _stretch;
    private float _press;
    private bool _dimmed;

    // 0 = 꺼짐(손잡이 왼쪽), 1 = 켜짐(손잡이 오른쪽). 막대 색도 이 값으로 섞는다.
    public float Progress
    {
        get => _progress;
        set => SetDirtyIfChanged(ref _progress, Mathf.Clamp01(value));
    }

    // 양수면 손잡이가 가로로 늘어나고(움직이는 중), 음수면 가로로 눌린다(끝에 닿을 때).
    public float Stretch
    {
        get => _stretch;
        set => SetDirtyIfChanged(ref _stretch, value);
    }

    // 0 ~ 1. 누르고 있는 정도. 손잡이가 조금 넓어진다.
    public float Press
    {
        get => _press;
        set => SetDirtyIfChanged(ref _press, Mathf.Clamp01(value));
    }

    // 누를 수 없을 때 흐리게 그린다.
    public bool Dimmed
    {
        get => _dimmed;
        set
        {
            if (_dimmed == value) return;
            _dimmed = value;
            SetVerticesDirty();
        }
    }

    // 화면에서 약 1.3px. 캔버스 배율이 작으면 캔버스 단위로는 넓어진다.
    private float FeatherWidth
    {
        get
        {
            float scale = canvas != null ? canvas.scaleFactor : 1f;
            return Mathf.Clamp(1.3f / Mathf.Max(0.01f, scale), 0.75f, 3f);
        }
    }

    private void SetDirtyIfChanged(ref float field, float value)
    {
        if (Mathf.Approximately(field, value)) return;
        field = value;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f) return;

        float alpha = color.a * (_dimmed ? DimAlpha : 1f);
        float unit = rect.height / DesignHeight;
        float feather = FeatherWidth;
        Vector2 center = rect.center;

        // 막대: 윤곽 색 알약 위에 안쪽 알약. 꺼짐(어두운 판) ~ 켜짐(주 행동) 색을 진행도로 섞는다.
        UIPalette palette = GameAssets.UIPalette;
        UIRoleColors off = palette.Get(UIRole.Dark);
        UIRoleColors on = palette.Get(UIRole.Primary);
        Color rim = Fade(Color.Lerp(off.Edge, on.Edge, _progress), alpha);
        Color track = Fade(Color.Lerp(off.Fill, on.Fill, _progress), alpha);
        AddPill(vh, center, rect.width, rect.height, rim, Fade(rim, 0f), feather);

        float rimWidth = RimWidth * unit;
        PillOutline(_inner, center, rect.width, rect.height, -rimWidth);
        PillOutline(_outer, center, rect.width, rect.height, -rimWidth + feather);
        VectorShapes.AddPolygonFan(vh, center, _inner, track);
        VectorShapes.AddRing(vh, _inner, _outer, track, rim);

        // 손잡이: 진행도에 따라 왼쪽 끝 ~ 오른쪽 끝. 넓어져도 막대 안쪽 끝에 붙어 있다.
        float inset = KnobInset * unit;
        float diameter = rect.height - inset * 2f;
        float knobWidth = diameter * (1f + _stretch + _press * PressWiden);
        float knobHeight = diameter * (1f - _stretch * 0.35f);
        float left = rect.xMin + inset + knobWidth * 0.5f;
        float right = rect.xMax - inset - knobWidth * 0.5f;
        Vector2 knob = new Vector2(Mathf.Lerp(left, right, _progress), center.y);

        // 흰 손잡이에 막대와 같은 윤곽
        float knobRim = KnobRimWidth * unit;
        AddPill(vh, knob, knobWidth, knobHeight, rim, Fade(rim, 0f), feather);
        PillOutline(_inner, knob, knobWidth, knobHeight, -knobRim);
        PillOutline(_outer, knob, knobWidth, knobHeight, -knobRim + feather);
        Color white = Fade(Color.white, alpha);
        VectorShapes.AddPolygonFan(vh, knob, _inner, white);
        VectorShapes.AddRing(vh, _inner, _outer, white, rim);
    }

    // 속을 채운 알약과 바깥 흐림 띠
    private void AddPill(VertexHelper vh, Vector2 center, float width, float height, Color fill, Color outerColor, float blur)
    {
        PillOutline(_inner, center, width, height, 0f);
        PillOutline(_outer, center, width, height, blur);
        VectorShapes.AddPolygonFan(vh, center, _inner, fill);
        VectorShapes.AddRing(vh, _inner, _outer, fill, outerColor);
    }

    // 짧은 변을 지름으로 하는 둥근 끝 막대(알약)의 외곽선. grow만큼 바깥으로 민다(음수면 안쪽).
    // 점 개수는 크기와 상관없이 같아서 AddRing으로 두 외곽선을 이을 수 있다.
    private static void PillOutline(List<Vector2> into, Vector2 center, float width, float height, float grow)
    {
        into.Clear();
        float radius = Mathf.Min(width, height) * 0.5f;
        float halfX = width * 0.5f - radius;
        float halfY = height * 0.5f - radius;
        float r = Mathf.Max(0.01f, radius + grow);

        // 모서리 호 4개: 오른쪽 위 → 왼쪽 위 → 왼쪽 아래 → 오른쪽 아래
        for (int corner = 0; corner < 4; corner++)
        {
            Vector2 c = center + new Vector2(corner == 0 || corner == 3 ? halfX : -halfX, corner < 2 ? halfY : -halfY);
            for (int i = 0; i <= CornerSegments; i++)
            {
                float angle = (corner + (float)i / CornerSegments) * Mathf.PI * 0.5f;
                into.Add(c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r);
            }
        }
    }

    private static Color Fade(Color c, float alpha)
    {
        c.a *= alpha;
        return c;
    }
}
