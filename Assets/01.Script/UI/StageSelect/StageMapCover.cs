using UnityEngine;
using UnityEngine.UI;

// 공개되지 않은 막을 가리는 구름 덮개(GameDesign 5.2). 지도 Content의 자식으로, 노드 위·정보 카드 아래에 그린다.
// 덮개 선(StageMapLayout.CoverY) 위쪽을 구름으로 꽉 채우고, 선을 따라 몽글몽글한 구름 가장자리를 만든다.
// 길은 덮개 밑으로 이어져 공개된 막 끝에서 구름 속으로 들어가는 것처럼 보인다.
public static class StageMapCover
{
    public const string ObjectName = "ActCover";

    private const float HalfWidth = 1400f;      // 어떤 화면비에서도 옆이 비지 않는 넉넉한 폭
    private const float AboveLength = 2400f;    // 지도 위 끝 너머로도 덮어 탄성 스크롤에서 가려진 막이 드러나지 않게 한다

    private static readonly Color Body = new Color(0.97f, 0.985f, 1f, 1f);
    private static readonly Color Shade = new Color(0.88f, 0.94f, 1f, 0.85f);

    // 덮개가 필요 없으면(모든 막 공개) null.
    public static RectTransform Build(RectTransform content, StageMapLayout layout, int revealedActs)
    {
        if (!layout.HasCover(revealedActs)) return null;

        RectTransform root = MapUi.NewRect(ObjectName, content);
        MapUi.Stretch(root);

        Vector2 bottom = new Vector2(0.5f, 0f);
        float cut = layout.CoverY(revealedActs);
        float top = layout.VisibleHeight(revealedActs) + AboveLength;

        // 몸통: 탭을 받아 아래 노드가 눌리지 않게 막는다. 공개 연출에서 구름이 좌우로 갈라지도록 왼쪽·오른쪽 반쪽으로 나눈다.
        for (int side = -1; side <= 1; side += 2)
        {
            Image half = MapUi.NewImage(side < 0 ? "BodyL" : "BodyR", root, null, Body, true);
            MapUi.Place(half, bottom, new Vector2(side * HalfWidth * 0.5f, (cut + top) * 0.5f), new Vector2(HalfWidth + 4f, top - cut));
        }

        System.Random rng = new System.Random(revealedActs * 97 + 13);

        // 가장자리 뭉게구름: 선 위에 겹쳐 놓아 아래로 불룩하게 튀어나온다.
        for (float x = -HalfWidth; x < HalfWidth; x += 150f)
        {
            float w = Range(rng, 230f, 330f);
            float h = Range(rng, 150f, 210f);
            PlacePuff(root, "Edge", Body, new Vector2(x + Range(rng, -30f, 30f), cut + h * 0.5f - 34f - Range(rng, 0f, 22f)), w, h);
        }
        for (float x = -HalfWidth + 70f; x < HalfWidth; x += 190f)
        {
            float w = Range(rng, 200f, 280f);
            float h = Range(rng, 130f, 180f);
            PlacePuff(root, "EdgeBack", Body, new Vector2(x + Range(rng, -30f, 30f), cut + h * 0.5f + 20f), w, h);
        }

        // 구름 속 음영: 같은 흰색에 옅은 푸른 덩이를 흩어 납작해 보이지 않게 한다(고정 시드).
        float bandTop = layout.VisibleHeight(revealedActs) + 300f;
        for (int i = 0; i < 34; i++)
        {
            float w = Range(rng, 200f, 420f);
            PlacePuff(root, "Shade", Shade, new Vector2(Range(rng, -HalfWidth * 0.6f, HalfWidth * 0.6f), Range(rng, cut + 90f, bandTop)), w, w * 0.6f);
        }
        return root;
    }

    private static void PlacePuff(RectTransform parent, string name, Color color, Vector2 position, float width, float height)
    {
        MapUi.Place(MapUi.NewImage(name, parent, MapArt.Circle, color), new Vector2(0.5f, 0f), position, new Vector2(width, height));
    }

    private static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
}
