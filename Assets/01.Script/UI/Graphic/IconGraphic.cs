using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 벡터로 그리는 단색 아이콘. 결과 화면 버튼(다음, 다시, 스테이지 선택),
// 게임 화면 HUD(하트, 일시정지, 아이템 효과 칩), 메인 화면 메뉴(톱니바퀴, 통계 막대, 트로피, 체크, 위쪽 화살표)와 골드(동전),
// 업그레이드 항목(젤리 방울, 하트, 운동화, 탄, 자석, 모래시계, 방패, 낙하산 상자)에 쓴다.
// 좌표는 RectTransform 짧은 변을 1로 본 단위 좌표(-0.5 ~ 0.5)로 설계했다.
[RequireComponent(typeof(CanvasRenderer))]
public class IconGraphic : MaskableGraphic
{
    // 톱니바퀴(시안의 24칸 격자 기준): 톱니 8개, 몸 반지름 7.6, 톱니 끝 11, 톱니 폭 5.2, 가운데 구멍 3.2
    private const int GearTeeth = 8;
    private const float GearBody = 7.6f / 24f;
    private const float GearTip = 11f / 24f;
    private const float GearHalfWidth = 2.6f / 24f;
    private const float GearCorner = 1.4f / 24f;
    private const float GearHole = 3.2f / 24f;

    // 씬에 숫자로 저장되므로 새 모양은 맨 뒤에만 추가한다.
    public enum Shape
    {
        ArrowRight,
        Retry,
        Home,
        Lock,       // 쓰지 않는다(그리지 않음). 뒤 값들의 숫자를 지키려고 남겨 둔다
        Pause,
        Heart,
        Shield,
        Spread,
        Slow,
        Wild,
        SafeZone,
        Crown,
        Play,       // 쓰지 않는다(그리지 않음). 뒤 값들의 숫자를 지키려고 남겨 둔다
        Check,      // 안내 카드의 맞음
        Cross,      // 안내 카드의 틀림
        Gear,       // 환경설정 메뉴
        Bars,       // 통계 메뉴
        Coin,       // 골드
        ArrowUp,    // 업그레이드 메뉴
        Drop,       // 업그레이드: 아이템 드롭 확률(젤리 방울)
        Wing,       // 쓰지 않는다(그리지 않음). 뒤 값들의 숫자를 지키려고 남겨 둔다
        Magnet,     // 업그레이드: 아이템 끌림 범위
        Crate,      // 업그레이드: 시작 보급(낙하산 상자)
        Trophy,     // 업적 메뉴
        Book,       // 도감 메뉴
        Padlock,    // 잠긴 스테이지(스테이지 정보 카드)
        Shoe,       // 업그레이드: 이동 속도(달리는 운동화)
        Shot        // 업그레이드: 탄 속도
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

            case Shape.Check:
                AddLine(vh, P(-0.36f, 0.02f), P(-0.1f, -0.26f), 0.16f * size, col);
                AddLine(vh, P(-0.16f, -0.2f), P(0.38f, 0.32f), 0.16f * size, col);
                break;

            case Shape.Cross:
                AddLine(vh, P(-0.32f, 0.32f), P(0.32f, -0.32f), 0.17f * size, col);
                AddLine(vh, P(-0.32f, -0.32f), P(0.32f, 0.32f), 0.17f * size, col);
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

            case Shape.Gear:
                AddGear(vh, c, size, col);
                break;

            case Shape.Trophy:
                AddTrophy(vh, c, size, col);
                break;

            case Shape.Book:
            {
                // 펼친 책: 가운데 책등을 사이에 둔 두 쪽. 바깥쪽이 위로 올라가 있다.
                VectorShapes.AddQuad(vh, P(-0.44f, 0.3f), P(-0.035f, 0.2f), P(-0.035f, -0.32f), P(-0.44f, -0.22f), col);
                VectorShapes.AddQuad(vh, P(0.035f, 0.2f), P(0.44f, 0.3f), P(0.44f, -0.22f), P(0.035f, -0.32f), col);
                break;
            }

            case Shape.Bars:
            {
                // 아래가 맞춰진 막대 셋. 높이는 24칸 중 9·14·18(시안).
                float bottom = -0.375f;
                float[] lefts = { -0.375f, -0.104f, 0.167f };
                float[] tops = { 0f, 0.208f, 0.375f };
                for (int i = 0; i < 3; i++)
                {
                    Rect bar = Rect.MinMaxRect(c.x + lefts[i] * size, c.y + bottom * size, c.x + (lefts[i] + 0.208f) * size, c.y + tops[i] * size);
                    VectorShapes.AddPolygonFan(vh, bar.center, VectorShapes.RoundedRectOutline(bar, 0.067f * size, 4), col);
                }
                break;
            }

            case Shape.Coin:
            {
                // 동전 테: 바깥 원과 안쪽 원 사이를 비워 테처럼 보이게 한다. 한 색이라 어느 바탕에서도 같은 모양이다.
                VectorShapes.AddArc(vh, c, 0.385f * size, 0.07f * size, 0f, 360f, 40, col);
                VectorShapes.AddPolygonFan(vh, c, VectorShapes.CircleOutline(c, 0.29f * size, 40), col);
                break;
            }

            case Shape.ArrowUp:
                VectorShapes.AddRect(vh, new Rect(P(-0.1f, -0.4f), new Vector2(0.2f, 0.46f) * size), col);
                VectorShapes.AddTriangle(vh, P(-0.36f, 0.02f), P(0f, 0.42f), P(0.36f, 0.02f), col);
                break;

            case Shape.Drop:
            {
                // 아래가 둥글고 위가 뾰족한 방울. 꼭짓점에서 원에 그은 접선까지 원호를 잇는다.
                Vector2 center = new Vector2(0f, -0.1f);
                float radius = 0.3f;
                Vector2 tip = new Vector2(0f, 0.42f);
                float spread = Mathf.Acos(radius / (tip.y - center.y)) * Mathf.Rad2Deg;
                List<Vector2> outline = new List<Vector2> { c + tip * size };
                for (int i = 0; i <= 24; i++)
                {
                    float a = Mathf.Lerp(90f + spread, 450f - spread, i / 24f) * Mathf.Deg2Rad;
                    outline.Add(c + (center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius) * size);
                }
                VectorShapes.AddPolygonFan(vh, c + center * size, outline, col);
                break;
            }

            case Shape.Shoe:
                AddShoe(vh, c, size, col);
                break;

            case Shape.Shot:
            {
                // 오른쪽 위로 나는 둥근 탄과 뒤로 남는 속도선 셋. 가운데 선이 가장 길다.
                VectorShapes.AddPolygonFan(vh, P(0.18f, 0.18f), VectorShapes.CircleOutline(P(0.18f, 0.18f), 0.24f * size, 32), col);
                AddLine(vh, P(-0.05f, -0.05f), P(-0.41f, -0.41f), 0.1f * size, col);
                AddLine(vh, P(-0.11f, 0.17f), P(-0.33f, -0.05f), 0.1f * size, col);
                AddLine(vh, P(0.17f, -0.11f), P(-0.05f, -0.33f), 0.1f * size, col);
                break;
            }

            case Shape.Magnet:
            {
                // 아래가 둥근 U자. 두 끝은 틈을 두어 극을 나눈다.
                const float radius = 0.24f;
                const float thickness = 0.17f;
                Vector2 bend = new Vector2(0f, -0.08f);
                VectorShapes.AddArc(vh, c + bend * size, radius * size, thickness * size, 180f, 360f, 24, col);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * radius;
                    VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x + (x - thickness * 0.5f) * size, c.y + bend.y * size,
                        c.x + (x + thickness * 0.5f) * size, c.y + 0.16f * size), col);
                    VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x + (x - thickness * 0.5f) * size, c.y + 0.21f * size,
                        c.x + (x + thickness * 0.5f) * size, c.y + 0.4f * size), col);
                }
                break;
            }

            case Shape.Padlock:
            {
                // 아래 몸통(둥근 사각형)과 위 걸쇠(뒤집힌 U)
                Rect body = Rect.MinMaxRect(c.x - 0.3f * size, c.y - 0.4f * size, c.x + 0.3f * size, c.y + 0.06f * size);
                VectorShapes.AddPolygonFan(vh, body.center, VectorShapes.RoundedRectOutline(body, 0.08f * size, 3), col);
                float w = 0.075f * size;
                Vector2 arcCenter = P(0f, 0.08f);
                float r = 0.19f * size;
                AddLine(vh, P(-0.19f, 0.08f), P(-0.19f, 0.06f), w, col);
                Vector2 prev = arcCenter + new Vector2(-r, 0f);
                for (int i = 1; i <= 12; i++)
                {
                    float a = Mathf.Lerp(180f, 0f, i / 12f) * Mathf.Deg2Rad;
                    Vector2 next = arcCenter + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 1.1f);
                    AddLine(vh, prev, next, w, col);
                    prev = next;
                }
                break;
            }

            case Shape.Crate:
            {
                // 반원 낙하산, 줄 둘, 아래 상자
                Vector2 dome = P(0f, 0.08f);
                List<Vector2> canopy = new List<Vector2>();
                for (int i = 0; i <= 20; i++)
                {
                    float a = Mathf.Lerp(0f, 180f, i / 20f) * Mathf.Deg2Rad;
                    canopy.Add(dome + new Vector2(Mathf.Cos(a) * 0.4f, Mathf.Sin(a) * 0.32f) * size);
                }
                VectorShapes.AddPolygonFan(vh, dome, canopy, col);
                AddLine(vh, P(-0.36f, 0.08f), P(-0.12f, -0.16f), 0.05f * size, col);
                AddLine(vh, P(0.36f, 0.08f), P(0.12f, -0.16f), 0.05f * size, col);
                Rect box = Rect.MinMaxRect(c.x - 0.18f * size, c.y - 0.44f * size, c.x + 0.18f * size, c.y - 0.12f * size);
                VectorShapes.AddPolygonFan(vh, box.center, VectorShapes.RoundedRectOutline(box, 0.05f * size, 3), col);
                break;
            }
        }
    }

    // 톱니 8개를 몸과 한 외곽선으로 잇고 가운데를 뚫는다. 겹친 면이 없어 반투명해도 고르게 보인다.
    private static void AddGear(VertexHelper vh, Vector2 center, float size, Color32 color)
    {
        List<Vector2> outer = new List<Vector2>(GearTeeth * 11);
        float baseAlong = Mathf.Sqrt(GearBody * GearBody - GearHalfWidth * GearHalfWidth);
        float baseSpread = Mathf.Asin(GearHalfWidth / GearBody);
        for (int tooth = 0; tooth < GearTeeth; tooth++)
        {
            // 위에서 시작해 반시계 방향으로 돈다. side는 톱니 축의 왼쪽(반시계 쪽) 방향이다.
            float axis = Mathf.PI * 0.5f + tooth * Mathf.PI * 2f / GearTeeth;
            Vector2 dir = new Vector2(Mathf.Cos(axis), Mathf.Sin(axis));
            Vector2 side = new Vector2(-dir.y, dir.x);

            outer.Add(dir * baseAlong - side * GearHalfWidth);
            Vector2 rightCorner = dir * (GearTip - GearCorner) - side * (GearHalfWidth - GearCorner);
            Vector2 leftCorner = dir * (GearTip - GearCorner) + side * (GearHalfWidth - GearCorner);
            for (int i = 0; i <= 2; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                outer.Add(rightCorner + (-side * Mathf.Cos(a) + dir * Mathf.Sin(a)) * GearCorner);
            }
            for (int i = 0; i <= 2; i++)
            {
                float a = i * Mathf.PI * 0.25f;
                outer.Add(leftCorner + (dir * Mathf.Cos(a) + side * Mathf.Sin(a)) * GearCorner);
            }
            outer.Add(dir * baseAlong + side * GearHalfWidth);

            // 다음 톱니까지는 몸의 원호
            float from = axis + baseSpread;
            float to = axis + Mathf.PI * 2f / GearTeeth - baseSpread;
            for (int i = 1; i <= 3; i++)
            {
                float a = Mathf.Lerp(from, to, i / 4f);
                outer.Add(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * GearBody);
            }
        }

        List<Vector2> inner = new List<Vector2>(outer.Count);
        for (int i = 0; i < outer.Count; i++)
        {
            inner.Add(center + outer[i].normalized * (GearHole * size));
            outer[i] = center + outer[i] * size;
        }
        VectorShapes.AddRing(vh, inner, outer, color, color);
    }

    // 우승컵: 둥근 잔, 양옆 손잡이, 기둥, 받침. 높이는 다른 메뉴 아이콘과 같고(±0.4) 손잡이까지 폭은 ±0.38이다.
    private static void AddTrophy(VertexHelper vh, Vector2 c, float size, Color32 col)
    {
        Vector2 P(float x, float y) => c + new Vector2(x, y) * size;

        // 잔: 위는 곧은 테, 아래는 반타원처럼 둥글다.
        const float rim = 0.4f, half = 0.24f, bowlTop = 0.22f, bowlDepth = 0.26f;
        List<Vector2> cup = new List<Vector2> { P(-half, rim), P(half, rim) };
        for (int i = 0; i <= 16; i++)
        {
            float a = Mathf.Lerp(0f, -180f, i / 16f) * Mathf.Deg2Rad;
            cup.Add(P(Mathf.Cos(a) * half, bowlTop + Mathf.Sin(a) * bowlDepth));
        }
        VectorShapes.AddPolygonFan(vh, P(0f, 0.18f), cup, col);

        // 손잡이: 잔 양옆의 반고리
        VectorShapes.AddArc(vh, P(half, 0.25f), 0.1f * size, 0.07f * size, -90f, 90f, 12, col);
        VectorShapes.AddArc(vh, P(-half, 0.25f), 0.1f * size, 0.07f * size, 90f, 270f, 12, col);

        // 기둥과 받침
        VectorShapes.AddRect(vh, Rect.MinMaxRect(c.x - 0.06f * size, c.y - 0.25f * size, c.x + 0.06f * size, c.y + 0.0f * size), col);
        Rect foot = Rect.MinMaxRect(c.x - 0.2f * size, c.y - 0.4f * size, c.x + 0.2f * size, c.y - 0.24f * size);
        VectorShapes.AddPolygonFan(vh, foot.center, VectorShapes.RoundedRectOutline(foot, 0.05f * size, 3), col);
    }

    // 오른쪽으로 달리는 운동화 옆모습(운동화 아이템과 같은 모양): 몸, 틈을 둔 밑창, 뒤꿈치 뒤 속도선 셋
    private static void AddShoe(VertexHelper vh, Vector2 c, float size, Color32 col)
    {
        Vector2 P(float x, float y) => c + new Vector2(x, y) * size;

        // 뒤꿈치에서 시작해 발목, 발등, 앞코로 돈다. 발등이 오목해 부채꼴의 중심을 발목 아래에 둔다.
        List<Vector2> upper = new List<Vector2> { P(-0.2f, -0.12f), P(-0.2f, 0.16f) };
        AddCurve(upper, P(-0.2f, 0.16f), P(-0.2f, 0.27f), P(-0.12f, 0.29f), P(-0.05f, 0.29f));
        upper.Add(P(0.03f, 0.29f));
        AddCurve(upper, P(0.03f, 0.29f), P(0.06f, 0.15f), P(0.14f, 0.1f), P(0.25f, 0.07f));
        AddCurve(upper, P(0.25f, 0.07f), P(0.38f, 0.04f), P(0.45f, -0.02f), P(0.46f, -0.12f));
        VectorShapes.AddPolygonFan(vh, P(-0.04f, -0.06f), upper, col);

        AddBar(vh, c, size, -0.23f, -0.3f, 0.48f, -0.17f, col);
        AddBar(vh, c, size, -0.41f, 0.11f, -0.27f, 0.19f, col);
        AddBar(vh, c, size, -0.49f, -0.03f, -0.27f, 0.05f, col);
        AddBar(vh, c, size, -0.41f, -0.17f, -0.27f, -0.09f, col);
    }

    // 양 끝이 둥근 막대. 좌표는 단위 좌표의 왼쪽·아래·오른쪽·위다.
    private static void AddBar(VertexHelper vh, Vector2 c, float size, float left, float bottom, float right, float top, Color32 color)
    {
        Rect bar = Rect.MinMaxRect(c.x + left * size, c.y + bottom * size, c.x + right * size, c.y + top * size);
        VectorShapes.AddPolygonFan(vh, bar.center, VectorShapes.RoundedRectOutline(bar, Mathf.Min(bar.width, bar.height) * 0.5f, 4), color);
    }

    // 3차 베지어 곡선의 점(시작점 제외)을 더한다.
    private static void AddCurve(List<Vector2> points, Vector2 from, Vector2 control1, Vector2 control2, Vector2 to)
    {
        const int segments = 8;
        for (int i = 1; i <= segments; i++)
        {
            float t = i / (float)segments;
            float u = 1f - t;
            points.Add(from * (u * u * u) + control1 * (3f * u * u * t) + control2 * (3f * u * t * t) + to * (t * t * t));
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
