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

    private const float EdgeOverlap = 90f;      // 가장자리 그림 위쪽을 몸통이 덮는 높이
    private const float SplitReach = 60f;       // 갈라진 단면의 구름이 가운데를 넘어 튀어나온 길이
    private const float EdgeDrop = 34f;         // 덮개 선 아래로 구름이 늘어지는 길이

    // 가장자리 그림(Map_Common_CloudEdge)의 구름 색과 같아야 이음매가 보이지 않는다.
    private static readonly Color Body = new Color32(0xf7, 0xfb, 0xff, 0xff);
    private static readonly Color Inner = new Color(1f, 1f, 1f, 0.6f);

    // 덮개가 필요 없으면(모든 막 공개) null.
    public static RectTransform Build(RectTransform content, StageMapLayout layout, int revealedActs)
    {
        if (!layout.HasCover(revealedActs)) return null;

        RectTransform root = MapUi.NewRect(ObjectName, content);
        MapUi.Stretch(root);

        Vector2 bottom = new Vector2(0.5f, 0f);
        float cut = layout.CoverY(revealedActs);
        float bodyBottom = cut - EdgeDrop + EdgeOverlap * 0.5f;
        float top = layout.VisibleHeight(revealedActs) + AboveLength;

        // 가장자리: 아래로 몽글몽글한 구름 조각을 옆으로 이어 붙이고, 위쪽은 몸통이 덮는다. 가운데(0)에서 좌우로 갈라질 수 있게 짝수로 놓는다.
        StageMapArtSet art = GameAssets.StageMapArt;
        if (art != null && art.CloudEdge != null)
        {
            Vector2 size = StageMapArtSet.SizeOf(art.CloudEdge);
            float y = cut - EdgeDrop - StageMapArtSet.GroundInset + size.y * 0.5f;
            for (float x = size.x * 0.5f; x - size.x * 0.5f < HalfWidth; x += size.x)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    MapUi.Place(MapUi.NewImage("Edge", root, art.CloudEdge, Color.white), bottom, new Vector2(side * x, y), size + Vector2.right);
                }
            }
        }

        // 갈라지는 단면: 가장자리 그림을 세워 반쪽마다 안쪽에 붙인다. 닫혀 있을 때는 나중에 그리는 반대쪽 몸통 밑에 숨고, 갈라지면 드러난다.
        if (art != null && art.CloudEdge != null)
        {
            Vector2 size = StageMapArtSet.SizeOf(art.CloudEdge);
            for (float y = bodyBottom + size.x * 0.5f; y - size.x * 0.5f < top; y += size.x)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Image split = MapUi.NewImage("Split", root, art.CloudEdge, Color.white);
                    MapUi.Place(split, bottom, new Vector2(side * (size.y * 0.5f - SplitReach), y), size + Vector2.right);
                    split.rectTransform.localEulerAngles = new Vector3(0f, 0f, -side * 90f);
                }
            }
        }

        // 몸통: 탭을 받아 아래 노드가 눌리지 않게 막는다. 공개 연출에서 구름이 좌우로 갈라지도록 왼쪽·오른쪽 반쪽으로 나눈다.
        for (int side = -1; side <= 1; side += 2)
        {
            Image half = MapUi.NewImage(side < 0 ? "BodyL" : "BodyR", root, null, Body, true);
            MapUi.Place(half, bottom, new Vector2(side * HalfWidth * 0.5f, (bodyBottom + top) * 0.5f), new Vector2(HalfWidth + 4f, top - bodyBottom));
        }

        // 구름 속 음영: 옅은 구름 그림을 흩어 납작해 보이지 않게 한다(고정 시드). 좌우 번갈아 놓는다.
        if (art != null && art.Clouds != null && art.Clouds.Length > 0)
        {
            System.Random rng = new System.Random(revealedActs * 97 + 13);
            float bandTop = layout.VisibleHeight(revealedActs) + 300f;
            int index = 0;
            for (float y = cut + 130f; y < bandTop; y += 105f, index++)
            {
                Sprite sprite = art.Clouds[rng.Next(art.Clouds.Length)];
                Vector2 size = StageMapArtSet.SizeOf(sprite) * Range(rng, 0.8f, 1.1f);
                float x = (index % 2 == 0 ? -1f : 1f) * Range(rng, 110f, 440f);
                MapUi.Place(MapUi.NewImage("Inner", root, sprite, Inner), bottom, new Vector2(x, y), size);
            }
        }
        return root;
    }

    private static float Range(System.Random rng, float min, float max) => min + (float)rng.NextDouble() * (max - min);
}
