using System.Collections.Generic;
using UnityEngine;

// 지도의 길: 테두리 → 바탕 → 깬 구간(금색) 세 겹. 깬 구간은 1번부터 도전할 스테이지까지만 칠한다.
// 스테이지 선택 지도(StageMapView)와 막 공개 연출(ActRevealView)이 함께 쓴다. 공개 연출은 한 구간(minY~maxY)만 그린다.
public sealed class StageMapRoad
{
    private const float OutlineExtra = 28f;
    private const float DoneInset = 22f;

    private readonly StageMapLayout _layout;
    private readonly List<Vector2> _points = new List<Vector2>();
    private readonly float _width;
    private readonly PathGraphic _outline;
    private readonly PathGraphic _base;
    private readonly PathGraphic _done;

    // 깬 길이 안 깬 길로 그라데이션되는 길이(px). 도전할 노드를 가운데로 둔다.
    public float FadeLength { get; set; }

    public StageMapRoad(RectTransform parent, StageMapLayout layout, float width, float fadeLength,
        float minY = float.NegativeInfinity, float maxY = float.PositiveInfinity)
    {
        _layout = layout;
        _width = width;
        FadeLength = fadeLength;
        foreach (Vector2 point in layout.RoadPoints())
        {
            if (point.y >= minY && point.y <= maxY) _points.Add(point);
        }

        UIPalette palette = GameAssets.UIPalette;
        _outline = MapUi.NewPath("PathOutline", parent, _points, width + OutlineExtra, palette.PathOutline);
        _base = MapUi.NewPath("PathBase", parent, _points, width, palette.PathBase);
        _done = MapUi.NewPath("PathDone", parent, _points, width - DoneInset, palette.PathDone);
    }

    // 팔레트가 바뀌었을 때 다시 칠하고 깬 구간도 새로 그린다.
    public void ApplyColors()
    {
        UIPalette palette = GameAssets.UIPalette;
        _outline.color = palette.PathOutline;
        _base.color = palette.PathBase;
        UpdateDone();
    }

    public void UpdateDone()
    {
        // 깬 길은 도전할 노드까지 이어지고, 그 노드를 가운데로 한 구간에서 안 깬 길 색으로 그라데이션된다.
        int reached = Mathf.Min(CampaignProgress.ClearedCount, _layout.StageCount - 1);
        float limit = _layout.NodeY(reached);
        float half = FadeLength * 0.5f;
        List<Vector2> done = new List<Vector2>();
        float length = 0f, fadeFrom = 0f;
        for (int i = 0; i < _points.Count; i++)
        {
            Vector2 point = _points[i];
            if (point.y > limit + half) break;
            if (i > 0) length += Vector2.Distance(_points[i - 1], point);
            if (point.y < limit - half) fadeFrom = length;
            done.Add(point);
        }

        _done.SetPath(done, _width - DoneInset, GameAssets.UIPalette.PathDone);
        _done.SetFade(fadeFrom, length);
    }
}
