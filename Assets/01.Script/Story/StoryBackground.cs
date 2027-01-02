using System.Collections.Generic;
using UnityEngine;

// 프롤로그(GameDesign 8.9)·엔딩(8.13) 배경: 두 막의 풍경을 겹쳐 게임 배경과 같은 속도로 흘린다.
// 위 겹의 불투명도로 한 막에서 다른 막으로 넘어간다. 빼앗긴 색이 돌아오는 물들임 원도 여기서 그린다.
// 그림은 게임 배경과 같은 Resources/Backgrounds를 막마다 불러오고(StageBackground와 같은 예외), 쓰지 않는 막은 바로 내린다.
public class StoryBackground : MonoBehaviour
{
    private const string SortingLayerName = "Background";
    private const float PixelsPerUnit = 195f;
    private const float TileWidth = 1080f / PixelsPerUnit;
    private const float TileHeight = PlayfieldCamera.FieldTop - PlayfieldCamera.FieldBottom;
    private const float EdgeMargin = 0.4f;

    // StageBackground와 같은 겹·속도(속도선 겹은 쓰지 않는다)
    private static readonly string[] LayerNames = { "Far", "Road", "Near" };
    private static readonly float[] LayerSpeeds = { 26f / PixelsPerUnit, 170f / PixelsPerUnit, 320f / PixelsPerUnit };

    private sealed class Tile
    {
        public SpriteRenderer Renderer;
        public int Layer;
        public int Row;
        public bool Over;
    }

    // Sprite-Unlit-Default(게임 배경과 같다. 조명 재질이면 Background 레이어가 검게 나온다).
    [SerializeField] private Material _material;

    private readonly Dictionary<int, ResourceRequest[]> _loads = new Dictionary<int, ResourceRequest[]>();
    private readonly List<int> _unused = new List<int>();
    private readonly List<Tile> _tiles = new List<Tile>();
    private readonly float[] _offsets = new float[LayerNames.Length];
    private Camera _camera;
    private SpriteRenderer _stain;
    private int _columns = -1;
    private int _baseAct;
    private int _overAct;
    private int _nextAct;
    private float _overAlpha;

    private void Awake()
    {
        _camera = Camera.main;
        _stain = NewRenderer("Stain", ProcSprites.Disc, LayerNames.Length * 2);
        _stain.enabled = false;
        Layout();
    }

    // baseAct 풍경 위에 overAct 풍경을 overAlpha만큼 비친다(막 번호는 1부터).
    public void Set(int baseAct, int overAct, float overAlpha)
    {
        bool changed = baseAct != _baseAct || overAct != _overAct;
        _baseAct = baseAct;
        _overAct = overAct;
        _overAlpha = Mathf.Clamp01(overAlpha);
        if (changed)
        {
            foreach (Tile tile in _tiles) tile.Renderer.sprite = Find(tile.Over ? overAct : baseAct, tile.Layer);
            UnloadUnused();
        }
        ApplyAlpha();
    }

    // 곧 쓸 막의 그림을 미리 읽는다(넘어가는 순간 화면이 끊기지 않게).
    public void Preload(int act)
    {
        _nextAct = act;
        Load(act);
    }

    // 물들임 원: center에서 radius 크기로, alpha만큼 비친다. radius가 0이면 숨긴다.
    public void SetStain(Vector2 center, Color color, float radius, float alpha)
    {
        _stain.enabled = radius > 0f && alpha > 0f;
        if (!_stain.enabled) return;
        _stain.transform.position = new Vector3(center.x, center.y, transform.position.z);
        _stain.transform.localScale = Vector3.one * radius * 2f;
        color.a = alpha;
        _stain.color = color;
    }

    private ResourceRequest[] Load(int act)
    {
        if (_loads.TryGetValue(act, out ResourceRequest[] requests)) return requests;

        requests = new ResourceRequest[LayerNames.Length];
        for (int i = 0; i < requests.Length; i++) requests[i] = Resources.LoadAsync<Sprite>($"Backgrounds/Act{act}_{LayerNames[i]}");
        _loads[act] = requests;
        return requests;
    }

    // 아직 다 읽지 못했으면 asset이 끝까지 기다렸다가 돌려준다.
    private Sprite Find(int act, int layer) => act > 0 ? Load(act)[layer].asset as Sprite : null;

    private void UnloadUnused()
    {
        _unused.Clear();
        foreach (int act in _loads.Keys)
        {
            if (act != _baseAct && act != _overAct && act != _nextAct) _unused.Add(act);
        }
        foreach (int act in _unused)
        {
            foreach (ResourceRequest request in _loads[act])
            {
                if (!(request.asset is Sprite sprite)) continue;
                Texture2D texture = sprite.texture;
                Resources.UnloadAsset(sprite);
                Resources.UnloadAsset(texture);
            }
            _loads.Remove(act);
        }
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

    // 화면 폭에 맞춰 옆으로 잇는다. 길은 가운데 한 줄만 둔다. 이 씬들의 카메라는 게임 영역 높이에 맞춰져 있어 줄 수는 고정이다.
    private void Layout()
    {
        if (_camera == null) return;
        float halfWidth = _camera.orthographicSize * _camera.aspect + EdgeMargin;
        int columns = Mathf.Max(0, Mathf.CeilToInt((halfWidth - TileWidth * 0.5f) / TileWidth));
        if (columns == _columns) return;
        _columns = columns;

        foreach (Tile tile in _tiles) Destroy(tile.Renderer.gameObject);
        _tiles.Clear();
        AddTiles(false);
        AddTiles(true);
        PlaceTiles();
        ApplyAlpha();
    }

    private void AddTiles(bool over)
    {
        for (int layer = 0; layer < LayerNames.Length; layer++)
        {
            int side = LayerNames[layer] != "Road" ? _columns : 0;
            for (int column = -side; column <= side; column++)
            {
                for (int row = -1; row <= 1; row++)
                {
                    SpriteRenderer renderer = NewRenderer($"{(over ? "Over" : "Base")}_{LayerNames[layer]}_{column}_{row}",
                        Find(over ? _overAct : _baseAct, layer), layer + (over ? LayerNames.Length : 0));
                    renderer.transform.localPosition = new Vector3(column * TileWidth, 0f, 0f);
                    _tiles.Add(new Tile { Renderer = renderer, Layer = layer, Row = row, Over = over });
                }
            }
        }
    }

    private void Update()
    {
        Layout();
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        for (int i = 0; i < _offsets.Length; i++) _offsets[i] = Mathf.Repeat(_offsets[i] - LayerSpeeds[i] * dt, TileHeight);
        PlaceTiles();
    }

    private void PlaceTiles()
    {
        foreach (Tile tile in _tiles)
        {
            Transform t = tile.Renderer.transform;
            Vector3 position = t.localPosition;
            position.y = _offsets[tile.Layer] + tile.Row * TileHeight;
            t.localPosition = position;
        }
    }

    private void ApplyAlpha()
    {
        foreach (Tile tile in _tiles)
        {
            if (!tile.Over) continue;
            tile.Renderer.color = new Color(1f, 1f, 1f, _overAlpha);
            tile.Renderer.enabled = _overAlpha > 0f;
        }
    }
}
