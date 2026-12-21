using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace mumu
{
    /// <summary>
    /// おにわ（パグが遊ぶ箱庭）のブロック表示。配置は GardenLayout（日付で決まる）
    /// </summary>
    public class GardenMap : IMapCameraTarget
    {
        /// <summary>おにわのテーマ</summary>
        public const int ThemeId = 1;
        /// <summary>1マスの大きさ（px）。本マップと同じ（MapLayout）</summary>
        public const float CellSize = MapLayout.CellSize;

        private readonly List<Vector2Int> walkableCells = new List<Vector2Int>();
        private GardenLayout layout = null;
        private GameObject mapRoot = null;
        private int width = 0;
        private int height = 0;
        private bool[,] isWalkable = null;
        private Block[,] blockArray = null;

        /// <summary>テーマ画像</summary>
        public ThemeSprites Sprites { get; private set; }
        /// <summary>草のマス</summary>
        public IReadOnlyList<Vector2Int> WalkableCells => walkableCells;

        /// <summary>
        /// 読み込みとブロック生成（今日の配置）
        /// </summary>
        /// <param name="_mapRoot"></param>
        /// <param name="_token"></param>
        public async UniTask<bool> InitAsync(GameObject _mapRoot, CancellationToken _token)
        {
            mapRoot = _mapRoot;
            Block prefab = await ResourceManager.Instance.LoadAsync<Block>(ResourceManager.GetInGamePrefabPath("block"), _token);
            Sprites = await ThemeSprites.LoadAsync(ThemeId, _token);
            if (prefab == null || Sprites == null)
            {
                return false;
            }

            layout = new GardenLayout(GardenLayout.TodaySeed());
            height = layout.Height;
            width = layout.Width;
            isWalkable = new bool[width, height];
            blockArray = new Block[width, height];

            var blocks = new List<Block>(width * height);
            var noSubTypes = new List<eBlockSubType>();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    eBlockType type = layout.TypeAt(x, y);
                    Block block = Object.Instantiate(prefab, mapRoot.transform);
                    var rect = (RectTransform)block.transform;
                    rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
                    rect.sizeDelta = new Vector2(CellSize, CellSize * MapLayout.TileHeightRate);
                    rect.anchoredPosition = getBlockPosition(x, y) + MapLayout.RectOffset(CellSize);
                    block.SetOrder(x, y, width, height);
                    block.Setup(type, noSubTypes, Sprites);
                    block.SetGardenGround();
                    blocks.Add(block);
                    blockArray[x, y] = block;

                    if (BlockTypeUtility.IsWalkable(type))
                    {
                        isWalkable[x, y] = true;
                        walkableCells.Add(new Vector2Int(x, y));
                    }
                }
            }

            // 奥から手前の順に並べる
            blocks.Sort((_a, _b) => _a.SortIndex.CompareTo(_b.SortIndex));
            for (int i = 0; i < blocks.Count; i++)
            {
                blocks[i].transform.SetSiblingIndex(i);
            }
            return true;
        }

        /// <summary>
        /// 草のマスか
        /// </summary>
        /// <param name="_cell"></param>
        public bool IsWalkable(Vector2Int _cell)
        {
            return MapGrid.IsInRange(_cell.x, _cell.y, width, height) && isWalkable[_cell.x, _cell.y];
        }

        /// <summary>
        /// マスのブロック（範囲外は null）
        /// </summary>
        /// <param name="_cell"></param>
        public Block GetBlock(Vector2Int _cell)
        {
            return MapGrid.IsInRange(_cell.x, _cell.y, width, height) ? blockArray[_cell.x, _cell.y] : null;
        }

        /// <summary>
        /// 表示位置（GetTopFacePosition と同じ座標系）から、そのマス（盤面の外でも返す）
        /// </summary>
        /// <param name="_position"></param>
        public Vector2Int CellAt(Vector2 _position)
        {
            int x = Mathf.RoundToInt(_position.x / MapLayout.Pitch + (width - 1) * 0.5f);
            int y = Mathf.RoundToInt((height - 1) * 0.5f - _position.y / MapLayout.Pitch);
            return new Vector2Int(x, y);
        }

        /// <summary>
        /// 草のマスだけを通る最短の道（_from を除き _to まで、行けなければ空）
        /// </summary>
        /// <param name="_from"></param>
        /// <param name="_to"></param>
        /// <param name="_maxSteps"></param>
        public List<Vector2Int> FindPath(Vector2Int _from, Vector2Int _to, int _maxSteps)
        {
            var previous = new Dictionary<Vector2Int, Vector2Int> { { _from, _from } };
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(_from);
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                if (current == _to)
                {
                    var path = new List<Vector2Int>();
                    for (Vector2Int p = current; p != _from; p = previous[p])
                    {
                        path.Add(p);
                    }
                    path.Reverse();
                    return path.Count <= _maxSteps ? path : path.GetRange(0, _maxSteps);
                }
                foreach (Vector2Int d in GridUtility.Directions4)
                {
                    Vector2Int next = current + d;
                    if (IsWalkable(next) && !previous.ContainsKey(next))
                    {
                        previous[next] = current;
                        queue.Enqueue(next);
                    }
                }
            }
            return new List<Vector2Int>();
        }

        /// <summary>
        /// マスの上面の中心（mapRoot の座標系）
        /// </summary>
        /// <param name="_cell"></param>
        public Vector2 GetTopFacePosition(Vector2Int _cell)
        {
            return getBlockPosition(_cell.x, _cell.y);
        }

        /// <summary>
        /// 経路の下地の画像を作る（本マップと同じ作り方。マスのある所の外に経路を出す）
        /// </summary>
        /// <param name="_bounds"></param>
        public Texture2D BuildBasePath(out Rect _bounds)
        {
            return BasePathBuilder.Build(ThemeId, layout.Width, layout.Height, cell => layout.TypeAt(cell.x, cell.y) != eBlockType.Empty, System.Array.Empty<Vector2Int>(), GetTopFacePosition, out _bounds);
        }

        /// <summary>
        /// 地形のある範囲（空きマスは含めない。mapRoot の座標系）
        /// </summary>
        public Rect GetContentBounds()
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            // ブロックの画像の矩形（上面と土台の両方）で囲む
            Vector2 half = new Vector2(CellSize * 0.5f, CellSize * MapLayout.TileHeightRate * 0.5f);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    if (layout.TypeAt(x, y) == eBlockType.Empty)
                    {
                        continue;
                    }
                    Vector2 center = getBlockPosition(x, y) + MapLayout.RectOffset(CellSize);
                    min = Vector2.Min(min, center - half);
                    max = Vector2.Max(max, center + half);
                }
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// カメラを合わせる位置（地形の中心）
        /// </summary>
        public Vector2 GetFocusPosition()
        {
            return GetContentBounds().center;
        }

        /// <summary>
        /// マスの表示位置（フラットな正方形。盤面の中心が原点、y=0 が画面の上。InGameMap と同じ並び）
        /// </summary>
        /// <param name="_x"></param>
        /// <param name="_y"></param>
        private Vector2 getBlockPosition(int _x, int _y)
        {
            return MapLayout.CenterPosition(_x, _y, width, height);
        }
    }
}
