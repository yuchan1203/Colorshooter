using System.Collections.Generic;
using UnityEngine;

// 게임 화면 배경(GameDesign 7.2): 막마다 먼 땅·길·옆 장식·속도선 4겹이 서로 다른 속도로 아래로 흘러 앞으로 달리는 느낌을 준다.
// 그림은 04.Image/Resources/Backgrounds/Act{막}_{층}.png다. 막마다 4장만 메모리에 올리려고 배경만 Resources로 불러온다. 한 장이 게임 영역 한 화면이고 위아래로 이어지는 타일이다.
// 길은 가운데 한 줄만 두고, 나머지는 화면 폭만큼 옆으로도 잇는다(넓은 화면에서 옆이 비지 않게).
// 꾸밈이라 실제 시간으로 흐른다. 감속 효과·진행 속도 보정을 따르지 않고, 일시정지 때 멈춘다.
public class StageBackground : MonoBehaviour
{
    private const string SortingLayerName = "Background";
    private const float PixelsPerUnit = 195f;
    public const float RoadSpeed = 170f / PixelsPerUnit;   // 길 층의 정속(아이템도 이 속도로 흐른다)
    private const float TileWidth = 1080f / PixelsPerUnit;
    private const float TileHeight = PlayfieldCamera.FieldTop - PlayfieldCamera.FieldBottom;
    private const float EdgeMargin = 0.4f;      // 카메라 흔들림에도 가장자리가 비지 않게

    // 흐름 속도 배수: 보스가 나오면 천천히 멈춰 대치하고, 클리어하면 빨라지고, 게임오버면 멈춘다.
    private const float ClearSpeed = 2.6f;
    private const float SpeedUpRate = 2.2f;
    private const float SlowDownRate = 1.1f;
    private const float StopRate = 3f;

    // 마지막 보스를 깨면 배경이 한 번 환하게 물든다.
    private const float FloodTime = 1.4f;
    private const float FloodAlpha = 0.35f;
    private static readonly Color FloodColor = new Color32(0xff, 0xe9, 0xb8, 0xff);

    // 배경 그림이 있는 막의 수(Act1~Act5). 막이 더 많으면 처음 막 그림부터 되풀이한다(새 막의 그림을 만들기 전까지의 대체).
    public const int ArtActCount = 5;

    // 막 번호(0부터)에 쓸 배경 그림의 막 번호(1부터)
    public static int ArtActFor(int actIndex) => Mathf.Max(0, actIndex) % ArtActCount + 1;

    private static readonly string[] LayerNames = { "Far", "Road", "Near", "Fast" };
    private static readonly float[] LayerSpeeds = { 26f / PixelsPerUnit, RoadSpeed, 320f / PixelsPerUnit, 900f / PixelsPerUnit };

    private sealed class Layer
    {
        public Sprite Sprite;
        public bool Wide;
        public float Speed;
        public float Offset;
        public int Order;
        public readonly List<SpriteRenderer> Tiles = new List<SpriteRenderer>();
        public readonly List<int> Rows = new List<int>();
    }

    // Sprite-Unlit-Default. 2D 조명은 Default 레이어만 비추므로 배경은 조명을 받지 않는 재질로 그린다(조명 재질이면 검게 나온다).
    [SerializeField] private Material _material;

    private readonly List<Layer> _layers = new List<Layer>();
    private StageManager _stage;
    private Camera _camera;
    private SpriteRenderer _flood;
    private int _columns = -1;
    private float _speed;
    private float _floodAge = FloodTime;
    private GameState _lastState;

    public float Speed => _speed;

    private void Start()
    {
        _stage = FindAnyObjectByType<StageManager>();
        _camera = Camera.main;
        int stageIndex = Mathf.Clamp(CampaignProgress.SelectedStageIndex, 0, CampaignProgress.TotalStages - 1);
        int act = ArtActFor(CampaignProgress.ActOfStage(stageIndex));

        // 같은 막이라도 스테이지마다 흐름 시작 위치를 다르게 한다(같은 스테이지는 늘 같다).
        System.Random random = new System.Random(stageIndex * 31 + 7);
        for (int i = 0; i < LayerNames.Length; i++)
        {
            Sprite sprite = Resources.Load<Sprite>($"Backgrounds/Act{act}_{LayerNames[i]}");
            if (sprite == null) continue;
            _layers.Add(new Layer
            {
                Sprite = sprite,
                Wide = LayerNames[i] != "Road",
                Speed = LayerSpeeds[i],
                Offset = (float)random.NextDouble() * TileHeight,
                Order = i,
            });
        }

        _flood = NewRenderer("Flood", ProcSprites.Square, LayerNames.Length);
        _flood.color = Color.clear;
        _flood.enabled = false;
        if (_stage != null) _lastState = _stage.State;
        Layout();
    }

    private SpriteRenderer NewRenderer(string name, Sprite sprite, int order)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);
        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        if (_material != null) renderer.sharedMaterial = _material;
        renderer.sortingLayerName = SortingLayerName;
        renderer.sortingOrder = order;
        return renderer;
    }

    // 화면 폭에 맞춰 옆으로 이을 타일 수를 정한다. 위아래는 세 줄이면 게임 영역을 늘 덮는다.
    private void Layout()
    {
        if (_camera == null) return;
        float halfWidth = _camera.orthographicSize * _camera.aspect + EdgeMargin;
        int columns = Mathf.Max(0, Mathf.CeilToInt((halfWidth - TileWidth * 0.5f) / TileWidth));
        if (columns == _columns) return;
        _columns = columns;

        foreach (Layer layer in _layers)
        {
            foreach (SpriteRenderer tile in layer.Tiles) Destroy(tile.gameObject);
            layer.Tiles.Clear();
            layer.Rows.Clear();
            int side = layer.Wide ? columns : 0;
            for (int column = -side; column <= side; column++)
            {
                for (int row = -1; row <= 1; row++)
                {
                    SpriteRenderer tile = NewRenderer($"{layer.Sprite.name}_{column}_{row}", layer.Sprite, layer.Order);
                    tile.transform.localPosition = new Vector3(column * TileWidth, 0f, 0f);
                    layer.Tiles.Add(tile);
                    layer.Rows.Add(row);
                }
            }
        }
        PlaceTiles();
    }

    private void Update()
    {
        Layout();
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        UpdateSpeed(dt);
        foreach (Layer layer in _layers) layer.Offset = Mathf.Repeat(layer.Offset - layer.Speed * _speed * dt, TileHeight);
        PlaceTiles();
        UpdateFlood(dt);
    }

    private void UpdateSpeed(float dt)
    {
        GameState state = _stage != null ? _stage.State : GameState.Playing;
        if (state != _lastState)
        {
            if (state == GameState.CampaignClear) _floodAge = 0f;
            _lastState = state;
        }

        float target;
        float rate;
        switch (state)
        {
            case GameState.GameOver:
                target = 0f;
                rate = StopRate;
                break;
            case GameState.StageClear:
            case GameState.CampaignClear:
                target = ClearSpeed;
                rate = SpeedUpRate;
                break;
            default:
                target = BossPresent() ? 0f : 1f;
                rate = target > _speed ? SpeedUpRate : SlowDownRate;
                break;
        }

        _speed += (target - _speed) * Mathf.Min(1f, rate * dt);
        if (Mathf.Abs(target - _speed) < 0.002f) _speed = target;
    }

    private static bool BossPresent()
    {
        IReadOnlyList<Enemy> enemies = Enemy.All;
        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i] != null && enemies[i].IsBoss) return true;
        }
        return false;
    }

    // 줄마다 타일 높이만큼 떨어뜨려 놓는다. Offset이 줄면 아래로 흐르고, 한 장만큼 내려가면 처음 자리로 돌아간다.
    // 가운데 줄이 [Offset-5, Offset+5]를 덮으므로(Offset은 0~10) 세 줄이 게임 영역 위아래를 늘 덮는다.
    private void PlaceTiles()
    {
        foreach (Layer layer in _layers)
        {
            for (int i = 0; i < layer.Tiles.Count; i++)
            {
                Transform tile = layer.Tiles[i].transform;
                Vector3 position = tile.localPosition;
                position.y = layer.Offset + layer.Rows[i] * TileHeight;
                tile.localPosition = position;
            }
        }
    }

    private void UpdateFlood(float dt)
    {
        if (_floodAge >= FloodTime)
        {
            _flood.enabled = false;
            return;
        }

        _floodAge += dt;
        float p = Mathf.Clamp01(_floodAge / FloodTime);
        Color color = FloodColor;
        color.a = Mathf.Sin(p * Mathf.PI) * FloodAlpha;
        _flood.color = color;
        _flood.enabled = p < 1f;

        Vector3 center = _camera != null ? _camera.transform.position : Vector3.zero;
        float height = _camera != null ? _camera.orthographicSize * 2f : TileHeight;
        float width = _camera != null ? height * _camera.aspect : TileWidth;
        _flood.transform.position = new Vector3(center.x, center.y, transform.position.z);
        _flood.transform.localScale = new Vector3(width + 1f, height + 1f, 1f);
    }
}
