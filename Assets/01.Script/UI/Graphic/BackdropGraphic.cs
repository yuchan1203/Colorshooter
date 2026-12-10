using UnityEngine;
using UnityEngine.UI;

// 메인 화면과 팝업 뒤 배경(GameDesign 7.3): 가운데 위에서 바깥으로 BackgroundTop → BackgroundBottom 방사형 그라데이션.
// 퍼짐은 시안(가로 = 너비의 1.2배, 세로 = 높이의 0.8배인 타원, 그 반지름의 70%부터 바깥 색)을 따른다. 누름은 받지 않는다.
// 리니어 색 공간에서는 UI 꼭짓점 색이 8비트 리니어 값으로 잘려 어두운 그라데이션에 계단 무늬가 생긴다.
// 그래서 색은 작은 sRGB 텍스처의 칸마다 계산해 두고 rect 하나에 늘여 그린다(텍스처 필터가 칸 사이를 부드럽게 잇는다).
[RequireComponent(typeof(CanvasRenderer))]
public class BackdropGraphic : MaskableGraphic, ICanvasRaycastFilter
{
    private static readonly Vector2 Center = new Vector2(0.5f, 0.95f); // rect 안 비율 자리
    private const float RadiusX = 1.2f;
    private const float RadiusY = 0.8f;
    private const float SolidFrom = 0.7f;
    private const int TextureWidth = 64;
    private const int TextureHeight = 128;

    // 그라데이션은 rect 비율 좌표로 정해져 화면비와 상관없으므로 텍스처 하나를 모든 배경이 나눠 쓴다.
    private static Texture2D _gradient;
    private static Color _gradientTop;
    private static Color _gradientBottom;

    public override Texture mainTexture => Gradient();

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = rectTransform.rect;
        if (rect.width <= 0f || rect.height <= 0f) return;

        Color32 tint = color;
        vh.AddVert(new Vector3(rect.xMin, rect.yMin), tint, new Vector2(0f, 0f));
        vh.AddVert(new Vector3(rect.xMin, rect.yMax), tint, new Vector2(0f, 1f));
        vh.AddVert(new Vector3(rect.xMax, rect.yMax), tint, new Vector2(1f, 1f));
        vh.AddVert(new Vector3(rect.xMax, rect.yMin), tint, new Vector2(1f, 0f));
        vh.AddTriangle(0, 1, 2);
        vh.AddTriangle(2, 3, 0);
    }

    // 배경이라 뒤의 무엇도 가리지 않게 누름을 받지 않는다.
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera) => false;

    // 팔레트 색이 바뀌면(에디터에서 고칠 때) 같은 텍스처를 다시 칠해 이미 그린 배경도 함께 바뀐다.
    private static Texture2D Gradient()
    {
        UIPalette palette = GameAssets.UIPalette;
        Color top = palette.BackgroundTop;
        Color bottom = palette.BackgroundBottom;
        if (_gradient != null && top == _gradientTop && bottom == _gradientBottom) return _gradient;

        if (_gradient == null)
        {
            _gradient = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false, false)
            {
                name = "BackdropGradient",
                hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
        }

        Color32[] pixels = new Color32[TextureWidth * TextureHeight];
        for (int y = 0; y < TextureHeight; y++)
        {
            for (int x = 0; x < TextureWidth; x++)
            {
                float dx = ((x + 0.5f) / TextureWidth - Center.x) / RadiusX;
                float dy = ((y + 0.5f) / TextureHeight - Center.y) / RadiusY;
                float t = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / SolidFrom);
                pixels[y * TextureWidth + x] = Color.Lerp(top, bottom, t);
            }
        }
        _gradient.SetPixels32(pixels);
        _gradient.Apply(false);
        _gradientTop = top;
        _gradientBottom = bottom;
        return _gradient;
    }
}
