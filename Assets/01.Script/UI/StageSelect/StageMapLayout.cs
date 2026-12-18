using System.Collections.Generic;
using UnityEngine;

// 스테이지 지도의 좌표. 모든 좌표는 지도 Content의 아래 끝 가운데가 원점이고 y는 위로 커진다.
// 노드는 사인 곡선 길 위에 일정한 간격으로 놓이고, 길은 1번 노드 아래에서 곧게 내려가 부두에 닿는다.
public sealed class StageMapLayout
{
    // 길이 허공에서 끊기지 않게, 아래는 모래사장의 나무 부두(StageMapScenery)에서 시작하고 위는 지도 위 하늘의 구름 속으로 들어간다.
    public const float PierTop = -200f;            // 부두 위 끝. 부두는 여기서 물가 너머 바다로 나간다
    public const float PathStartY = PierTop - 15f; // 길의 아래 끝은 부두 밑에 숨긴다
    public const float PathTopOverhang = 260f;     // 지도 위 끝 너머로 이어지는 길이
    private const float PathStep = 14f;

    private readonly float _nodeSpacing;
    private readonly float _curveAmplitude;
    private readonly float _bottomMargin;

    // 지도 틀의 기본 수치. StageMapView의 직렬화 기본값과 막 공개 연출(ActRevealView)이 같이 쓰므로 지도 틀을 바꾸면 여기를 고친다.
    public const float DefaultNodeSpacing = 312f;   // 씬의 StageMapView에 저장된 값과 같다
    public const float DefaultCurveAmplitude = 300f;
    public const float DefaultBottomMargin = 300f;
    public const float DefaultTopMargin = 420f;
    public const float DefaultNodeSize = 150f;
    public const float DefaultPathWidth = 100f;
    public const float DefaultPathFadeLength = 312f;

    public static StageMapLayout Default(int stageCount)
    {
        return new StageMapLayout(stageCount, DefaultNodeSpacing, DefaultCurveAmplitude, DefaultBottomMargin, DefaultTopMargin, DefaultNodeSize);
    }

    public StageMapLayout(int stageCount, float nodeSpacing, float curveAmplitude, float bottomMargin, float topMargin, float nodeSize)
    {
        _nodeSpacing = nodeSpacing;
        _curveAmplitude = curveAmplitude;
        _bottomMargin = bottomMargin;
        StageCount = stageCount;
        NodeSize = nodeSize;
        ContentHeight = bottomMargin + (stageCount - 1) * nodeSpacing + topMargin;
    }

    // 막 공개(GameDesign 5.2): 공개되지 않은 막은 구름 덮개가 가린다. 덮개 아래 선은 공개된 마지막 막의 막 보스 노드 위쪽이고,
    // 지도는 그 위로 구름 띠(CloudBand)만큼만 스크롤된다.
    public const float CoverRise = 0.7f;     // 덮개 선: 막 보스 노드 가운데에서 노드 간격의 이만큼 위(다음 막 첫 노드는 1.0배 위라 가려진다)
    public const float CloudBand = 360f;     // 덮개 선 위로 보이는 구름 띠 높이

    // 모든 막이 공개되면 덮개가 없다.
    public bool HasCover(int revealedActs) => revealedActs * CampaignProgress.StagesPerAct < StageCount;

    public float CoverY(int revealedActs)
    {
        int lastIndex = Mathf.Clamp(revealedActs * CampaignProgress.StagesPerAct - 1, 0, StageCount - 1);
        return NodeY(lastIndex) + _nodeSpacing * CoverRise;
    }

    // 스크롤되는 지도의 높이. 덮개가 있으면 구름 띠 위에서 끝난다.
    public float VisibleHeight(int revealedActs) => HasCover(revealedActs) ? Mathf.Min(ContentHeight, CoverY(revealedActs) + CloudBand) : ContentHeight;

    public int StageCount { get; }
    public float NodeSize { get; }
    public float ContentHeight { get; }

    // 1번 노드 아래에서 곡선이 가장 왼쪽(세로 방향)에 닿는 높이. 길은 여기서부터 곧게 내려가 부두에 닿는다.
    public float RoadBendY => _bottomMargin - _nodeSpacing;

    public float NodeY(int index) => _bottomMargin + index * _nodeSpacing;

    public Vector2 NodePosition(int index)
    {
        float y = NodeY(index);
        return new Vector2(PathX(y), y);
    }

    // 노드를 잇는 곡선. 노드 네 개마다 한 번 좌우로 오간다.
    public float PathX(float y)
    {
        float period = _nodeSpacing * 4f;
        return _curveAmplitude * Mathf.Sin((y - _bottomMargin) * Mathf.PI * 2f / period);
    }

    // 실제 길의 x. 곡선에 부두로 내려가는 곧은 부분을 더했다.
    public float RoadX(float y) => PathX(Mathf.Max(y, RoadBendY));

    // 부두 밑에서 지도 위 끝 너머까지 이어지는 길의 중심선
    public List<Vector2> RoadPoints()
    {
        List<Vector2> points = new List<Vector2>();
        float endY = ContentHeight + PathTopOverhang;
        for (float y = PathStartY; y <= endY; y += PathStep) points.Add(new Vector2(RoadX(y), y));
        return points;
    }
}
