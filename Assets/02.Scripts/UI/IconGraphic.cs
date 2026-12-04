using UnityEngine;
using UnityEngine.UI;

// 벡터로 그리는 단색 아이콘. 결과 화면 버튼(다음, 다시, 스테이지 선택), 스테이지 지도의 잠긴 노드(자물쇠),
// 게임 화면 HUD(하트, 일시정지, 아이템 효과 칩)에 쓴다.
// 좌표는 RectTransform 짧은 변을 1로 본 단위 좌표(-0.5 ~ 0.5)로 설계했다.
[RequireComponent(typeof(CanvasRenderer))]
public class IconGraphic : MaskableGraphic
{
    // 씬에 숫자로 저장되므로 새 모양은 맨 뒤에만 추가한다.
    public enum Shape
    {
        ArrowRight,
        Retry,
        Home,
        Lock,
        Pause,
        Heart,
        Shield,
        Pierce,
        Spread,
        Slow,
        Wild,
        SafeZone,
        Flip,
        Crown,
        Play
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

            case Shape.Lock:
            {
                // 반원 고리 + 둥근 몸통. 열쇠 구멍은 같은 색을 어둡게 칠해 뚫린 것처럼 보이게 한다.
                float shackleY = 0.13f, shackleRadius = 0.18f, shackleWidth = 0.09f;
                VectorShapes.AddArc(vh, P(0f, shackleY), shackleRadius * size, shackleWidth * size, 0f, 180f, 24, col);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * shackleRadius;
                    VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x + (x - shackleWidth * 0.5f) * size, c.y + 0.05f * size,
                        c.x + (x + shackleWidth * 0.5f) * size, c.y + shackleY * size), col);
                }

                Rect body = Rect.MinMaxRect(c.x - 0.32f * size, c.y - 0.36f * size, c.x + 0.32f * size, c.y + 0.1f * size);
                VectorShapes.AddPolygonFan(vh, body.center, VectorShapes.RoundedRectOutline(body, 0.07f * size, 4), col);

                Color hole = Color.Lerp(color, Color.black, 0.5f);
                hole.a = color.a;
                VectorShapes.AddPolygonFan(vh, P(0f, -0.08f), VectorShapes.CircleOutline(P(0f, -0.08f), 0.065f * size, 16), hole);
                VectorShapes.AddQuad(vh, P(-0.03f, -0.09f), P(-0.05f, -0.25f), P(0.05f, -0.25f), P(0.03f, -0.09f), hole);
                break;
            }

            case Shape.Pause:
                for (int side = -1; side <= 1; side += 2)
                {
                    Rect bar = Rect.MinMaxRect(c.x + (side < 0 ? -0.24f : 0.08f) * size, c.y - 0.3f * size,
                        c.x + (side < 0 ? -0.08f : 0.24f) * size, c.y + 0.3f * size);
                    VectorShapes.AddPolygonFan(vh, bar.center, VectorShapes.RoundedRectOutline(bar, 0.04f * size, 3), col);
                }
                break;

            case Shape.Heart:
                VectorShapes.AddPolygonFan(vh, P(0f, -0.02f), HeartOutline(c, size), col);
                break;

            case Shape.Shield:
            {
                Vector2[] outline =
                {
                    P(-0.34f, 0.3f), P(-0.17f, 0.36f), P(0f, 0.42f), P(0.17f, 0.36f), P(0.34f, 0.3f),
                    P(0.32f, 0.02f), P(0.22f, -0.22f), P(0f, -0.42f), P(-0.22f, -0.22f), P(-0.32f, 0.02f)
                };
                VectorShapes.AddPolygonFan(vh, P(0f, 0.02f), outline, col);
                break;
            }

            case Shape.Pierce:
                // 과녁을 뚫고 올라가는 화살
                VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x - 0.06f * size, c.y - 0.42f * size, c.x + 0.06f * size, c.y + 0.14f * size), col);
                VectorShapes.AddTriangle(vh, P(-0.2f, 0.12f), P(0f, 0.42f), P(0.2f, 0.12f), col);
                VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x - 0.4f * size, c.y - 0.1f * size, c.x - 0.13f * size, c.y + 0.0f * size), col);
                VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x + 0.13f * size, c.y - 0.1f * size, c.x + 0.4f * size, c.y + 0.0f * size), col);
                break;

            case Shape.Spread:
                // 한 점에서 부채꼴로 퍼지는 세 갈래
                for (int i = -1; i <= 1; i++)
                {
                    float rad = (90f - i * 28f) * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                    Vector2 normal = new Vector2(-dir.y, dir.x) * 0.055f;
                    Vector2 from = new Vector2(0f, -0.38f);
                    Vector2 to = from + dir * 0.52f;
                    VectorShapes.AddQuad(vh, c + (from - normal) * size, c + (to - normal) * size,
                        c + (to + normal) * size, c + (from + normal) * size, col);
                    Vector2 headNormal = normal * 2.6f;
                    VectorShapes.AddTriangle(vh, c + (to - headNormal) * size, c + (to + dir * 0.2f) * size,
                        c + (to + headNormal) * size, col);
                }
                break;

            case Shape.Slow:
                // 모래시계
                VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x - 0.32f * size, c.y + 0.34f * size, c.x + 0.32f * size, c.y + 0.42f * size), col);
                VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x - 0.32f * size, c.y - 0.42f * size, c.x + 0.32f * size, c.y - 0.34f * size), col);
                VectorShapes.AddTriangle(vh, P(-0.25f, 0.34f), P(0.25f, 0.34f), P(0f, 0.02f), col);
                VectorShapes.AddTriangle(vh, P(0f, -0.02f), P(0.25f, -0.34f), P(-0.25f, -0.34f), col);
                break;

            case Shape.Wild:
                VectorShapes.AddPolygonFan(vh, c, VectorShapes.StarOutline(c, 0.44f * size, 0.45f, 5), col);
                break;

            case Shape.SafeZone:
            {
                // 동그라미 안의 체크 표시
                VectorShapes.AddArc(vh, c, 0.36f * size, 0.1f * size, 0f, 360f, 40, col);
                AddLine(vh, P(-0.19f, 0.01f), P(-0.06f, -0.13f), 0.1f * size, col);
                AddLine(vh, P(-0.09f, -0.1f), P(0.2f, 0.17f), 0.1f * size, col);
                break;
            }

            case Shape.Flip:
                // 서로 반대로 도는 두 화살표
                for (int side = -1; side <= 1; side += 2)
                {
                    float y = side * 0.17f;
                    float dirX = -side;
                    VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x - 0.3f * size, c.y + (y - 0.055f) * size, c.x + 0.3f * size, c.y + (y + 0.055f) * size), col);
                    VectorShapes.AddTriangle(vh, P(dirX * 0.24f, y + 0.16f), P(dirX * 0.44f, y), P(dirX * 0.24f, y - 0.16f), col);
                }
                break;

            case Shape.Crown:
            {
                Vector2[] outline =
                {
                    P(-0.38f, -0.3f), P(0.38f, -0.3f), P(0.42f, 0.26f), P(0.2f, 0.04f),
                    P(0f, 0.36f), P(-0.2f, 0.04f), P(-0.42f, 0.26f)
                };
                VectorShapes.AddPolygonFan(vh, P(0f, -0.12f), outline, col);
                break;
            }

            case Shape.Play:
                VectorShapes.AddTriangle(vh, P(-0.22f, 0.34f), P(0.34f, 0f), P(-0.22f, -0.34f), col);
                break;
        }
    }

    private static void AddLine(VertexHelper vh, Vector2 from, Vector2 to, float thickness, Color32 color)
    {
        Vector2 normal = new Vector2(from.y - to.y, to.x - from.x).normalized * (thickness * 0.5f);
        VectorShapes.AddQuad(vh, from - normal, to - normal, to + normal, from + normal, color);
    }

    // 하트 곡선(x = 16sin³t, y = 13cos t − 5cos 2t − 2cos 3t − cos 4t)을 아이콘 크기에 맞춘다.
    private static Vector2[] HeartOutline(Vector2 center, float size)
    {
        const int segments = 48;
        const float scale = 0.44f / 16f;
        Vector2[] outline = new Vector2[segments];
        for (int i = 0; i < segments; i++)
        {
            float t = i * Mathf.PI * 2f / segments;
            float s = Mathf.Sin(t);
            float x = 16f * s * s * s;
            float y = 13f * Mathf.Cos(t) - 5f * Mathf.Cos(2f * t) - 2f * Mathf.Cos(3f * t) - Mathf.Cos(4f * t);
            outline[i] = center + new Vector2(x, y + 2.5f) * (scale * size);
        }
        return outline;
    }
}
