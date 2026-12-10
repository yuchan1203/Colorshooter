using System.Collections.Generic;
using UnityEngine;

// 프롤로그(GameDesign 8.9) 배경: 5막(무지개 하늘) 풍경을 1막(흑백) 풍경 위에 겹쳐 게임 배경과 같은 속도로 흘린다.
// 5막 겹을 투명하게 하면 색이 빠진 1막이 드러난다. 빼앗긴 빨강이 돌아오는 물들임 원도 여기서 그린다.
// 그림은 게임 배경과 같은 Resources/Backgrounds를 막마다 불러온다(StageBackground와 같은 예외).
public class PrologueBackground : MonoBehaviour
{
    private const string SortingLayerName = "Background";
    private const float PixelsPerUnit = 195f;
    private const float TileWidth = 1080f / PixelsPerUnit;
    private const float TileHeight = PlayfieldCamera.FieldTop - PlayfieldCamera.FieldBottom;
    private const float EdgeMargin = 0.4f;

    // StageBackground와 같은 겹·속도(속도선 겹은 쓰지 않는다)
    private static readonly string[] LayerNames = { "Far", "Road", "Near" };
    private static readonly float[] LayerSpeeds = { 26f / PixelsPerUnit, 170f / PixelsPerUnit, 320f / PixelsPerUnit };
    private const int GrayAct = 1;
    private const int ColorAct = 5;

    private sealed class Layer
    {
        public Sprite Sprite;
        public bool Wide;
        public float Speed;
        public float Offset;
        public int Order;
        public bool Colored;
        public readonly List<SpriteRenderer> Tiles = new List<SpriteRenderer>();
        public readonly List<int> Rows = new List<int>();
    }

    // Sprite-Unlit-Default(게임 배경과 같다. 조명 재질이면 Background 레이어가 검게 나온다).
    [SerializeField] private Material _material;

    private readonly List<Layer> _layers = new List<Layer>();
    private Camera _camera;
    private SpriteRenderer _stain;
    private int _columns = -1;
    private float _colorAlpha = 1f;

    private void Awake()
    {
        _camera = Camera.main;
        AddAct(GrayAct, false, 0);
        AddAct(ColorAct, true, LayerNames.Length);
        _stain = NewRenderer("Stain", ProcSprites.Disc, LayerNames.Length * 2);
        _stain.enabled = false;
        Layout();
    }

    private void AddAct(int act, bool colored, int firstOrder)
    {
        for (int i = 0; i < LayerNames.Length; i++)
        {
            Sprite sprite = Resources.Load<Sprite>($"Backgrounds/Act{act}_{LayerNames[i]}");
            if (sprite == null) continue;
            _layers.Add(new Layer
            {
                Sprite = sprite,
                Wide = LayerNames[i] != "Road",
                Speed = LayerSpeeds[i],
                Order = firstOrder + i,
                Colored = colored,
            });
        }
    }

    // 5막 겹의 불투명도(1이면 무지개 풍경, 0이면 흑백 풍경).
    public void SetColorAlpha(float alpha)
    {
        _colorAlpha = Mathf.Clamp01(alpha);
        ApplyAlpha();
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
        ApplyAlpha();
    }

    private void Update()
    {
        Layout();
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        foreach (Layer layer in _layers) layer.Offset = Mathf.Repeat(layer.Offset - layer.Speed * dt, TileHeight);
        PlaceTiles();
    }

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

    private void ApplyAlpha()
    {
        foreach (Layer layer in _layers)
        {
            if (!layer.Colored) continue;
            foreach (SpriteRenderer tile in layer.Tiles)
            {
                tile.color = new Color(1f, 1f, 1f, _colorAlpha);
                tile.enabled = _colorAlpha > 0f;
            }
        }
    }
}
