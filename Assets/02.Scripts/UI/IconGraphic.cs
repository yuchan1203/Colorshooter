using UnityEngine;
using UnityEngine.UI;

// 벡터로 그리는 단색 아이콘. 결과 화면 버튼(다음, 다시, 스테이지 선택)에 쓴다.
// 좌표는 RectTransform 짧은 변을 1로 본 단위 좌표(-0.5 ~ 0.5)로 설계했다.
[RequireComponent(typeof(CanvasRenderer))]
public class IconGraphic : MaskableGraphic
{
    public enum Shape
    {
        ArrowRight,
        Retry,
        Home
    }

    [SerializeField] private Shape _shape = Shape.ArrowRight;

    public Shape IconShape
    {
        get => _shape;
        set
        {
            _shape = value;
            SetVerticesDirty();
        }
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();

        Rect rect = rectTransform.rect;
        float size = Mathf.Min(rect.width, rect.height);
        if (size <= 0f) return;

        Vector2 c = rect.center;
        Color32 col = color;
        Vector2 P(float x, float y) => c + new Vector2(x, y) * size;

        switch (_shape)
        {
            case Shape.ArrowRight:
                // 몸통 + 머리
                VectorShapes.AddRect(vh, new Rect(P(-0.4f, -0.09f), new Vector2(0.48f, 0.18f) * size), col);
                VectorShapes.AddTriangle(vh, P(0.04f, 0.32f), P(0.42f, 0f), P(0.04f, -0.32f), col);
                break;

            case Shape.Retry:
            {
                // 시계 방향으로 도는 원 화살표. 위쪽에 틈을 두고 끝에 화살촉을 단다.
                float radius = 0.3f;
                float thickness = 0.13f;
                VectorShapes.AddArc(vh, c, radius * size, thickness * size, 115f, 395f, 40, col);

                float endRad = 115f * Mathf.Deg2Rad;
                Vector2 tip = new Vector2(Mathf.Cos(endRad), Mathf.Sin(endRad)) * radius;
                Vector2 tangent = new Vector2(Mathf.Sin(endRad), -Mathf.Cos(endRad)); // 시계 방향 진행
                Vector2 normal = new Vector2(Mathf.Cos(endRad), Mathf.Sin(endRad));
                Vector2 headBase = tip - tangent * 0.02f;
                VectorShapes.AddTriangle(vh,
                    c + (headBase + normal * 0.17f) * size,
                    c + (headBase + tangent * 0.22f) * size,
                    c + (headBase - normal * 0.17f) * size, col);
                break;
            }

            case Shape.Home:
            {
                // 지붕 + 문이 뚫린 몸통
                VectorShapes.AddTriangle(vh, P(-0.44f, 0.02f), P(0f, 0.42f), P(0.44f, 0.02f), col);
                float bodyL = -0.3f, bodyR = 0.3f, bodyB = -0.4f, bodyT = 0.04f;
                float doorL = -0.09f, doorR = 0.09f, doorT = -0.14f;
                VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x + bodyL * size, c.y + bodyB * size, c.x + doorL * size, c.y + bodyT * size), col);
                VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x + doorR * size, c.y + bodyB * size, c.x + bodyR * size, c.y + bodyT * size), col);
                VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x + doorL * size, c.y + doorT * size, c.x + doorR * size, c.y + bodyT * size), col);
                break;
            }
        }
    }
}
