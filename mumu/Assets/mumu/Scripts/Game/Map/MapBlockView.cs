using System.Collections.Generic;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// マスのブロックの生成と、マップ・経路の見た目の反映
    /// </summary>
    public class MapBlockView
    {
        private readonly MapLayout layout;
        private readonly GimmickSync gimmickSync = new GimmickSync();
        private Block[,] blocks = null;
        /// <summary>マップの外の枠（軽いブロック。作り直さず、足りない分だけ増やして使い回す）</summary>
        private readonly List<RingBlock> ring = new List<RingBlock>();
        /// <summary>枠のマス（マップの外。長押し・タップで一番近いブロックを探す時に使う）</summary>
        private readonly List<Vector2Int> ringCells = new List<Vector2Int>();
        /// <summary>枠の高いデコ（外側の層・使い回す）</summary>
        private readonly List<RingDeco> tallDecos = new List<RingDeco>();
        /// <summary>枠の小さいデコ（内側の層・使い回す）</summary>
        private readonly List<RingDeco> smallDecos = new List<RingDeco>();
        /// <summary>枠のマスに置いたデコ（マスから引く。デコを薄くする時に使う）</summary>
        private readonly Dictionary<Vector2Int, RingDeco> ringDecoByCell = new Dictionary<Vector2Int, RingDeco>();
        /// <summary>枠の層の数（マップに近い方から 1, 2）</summary>
        private const int RingThickness = 2;
        /// <summary>デコの番号がこの数より小さければ高いデコ（0〜3）。4 以上は小さいデコ</summary>
        private const int TallDecoCount = 4;
        /// <summary>表示順の親（行ごとに2つ。行 y の枠とブロックは 2 × (y + 枠の層数)、デコはその次）</summary>
        private List<Transform> orders = new List<Transform>();
        /// <summary>ブロックを生成する時の生成役</summary>
        private MapGenerateManager generator = null;

        /// <summary>枠の1マス（配置と並び順）</summary>
        private struct RingCell
        {
            /// <summary>マスの x</summary>
            public int X;
            /// <summary>マスの y</summary>
            public int Y;
            /// <summary>デコの番号</summary>
            public int Pick;
            /// <summary>並び順の鍵</summary>
            public int Key;
        }

        /// <summary>
        /// 表示位置の計算を受け取る
        /// </summary>
        /// <param name="_layout"></param>
        public MapBlockView(MapLayout _layout)
        {
            layout = _layout;
        }

        /// <summary>枠のマス（マップの外）</summary>
        public IReadOnlyList<Vector2Int> RingCells => ringCells;

        /// <summary>
        /// マスのデコを薄くする（盤面の中も枠も対象）
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_isFaded"></param>
        public void SetDecoFaded(Vector2Int _cell, bool _isFaded)
        {
            if (ringDecoByCell.TryGetValue(_cell, out RingDeco ringDeco))
            {
                ringDeco.SetFaded(_isFaded);
                return;
            }
            if (blocks == null || _cell.x < 0 || _cell.y < 0 || _cell.x >= blocks.GetLength(0) || _cell.y >= blocks.GetLength(1))
            {
                return;
            }
            Block block = blocks[_cell.x, _cell.y];
            if (block != null)
            {
                block.SetDecoFaded(_isFaded);
            }
        }

        /// <summary>
        /// 進めない時の枠の見た目（枠を薄くし、デコを隠す）
        /// </summary>
        /// <param name="_isStuck"></param>
        public void ApplyRingStuckLook(bool _isStuck)
        {
            foreach (RingBlock b in ring)
            {
                b.SetDimmed(_isStuck);
            }
            foreach (RingDeco d in tallDecos)
            {
                d.SetHiddenByStuck(_isStuck);
            }
            foreach (RingDeco d in smallDecos)
            {
                d.SetHiddenByStuck(_isStuck);
            }
        }

        /// <summary>
        /// マスのブロック
        /// </summary>
        /// <param name="_cell"></param>
        public Block Get(Vector2Int _cell)
        {
            return blocks[_cell.x, _cell.y];
        }

        /// <summary>
        /// ブロックを生成して並べる（枠の層の上、ブロックの層に入れる）
        /// </summary>
        /// <param name="_prefab"></param>
        /// <param name="_generator"></param>
        /// <param name="_mapData"></param>
        public void Create(Block _prefab, MapGenerateManager _generator, MapData _mapData)
        {
            int xCount = _mapData.width;
            int yCount = _mapData.height;

            blocks = new Block[xCount, yCount];
            generator = _generator;

            // 行ごとの親（上の枠の行から、マスの一番下の行まで）
            orders = generator.CreateOrders(2 * (yCount + RingThickness));

            var center = new Vector2(0.5f, 0.5f);
            var size = new Vector2(MapLayout.CellSize, MapLayout.CellSize * MapLayout.TileHeightRate);
            // 画面の上の行から作る（後から作った下の行が上の行の土台の上に重なる）
            for (int y = 0; y < yCount; y++)
            {
                for (int x = 0; x < xCount; x++)
                {
                    Block newBlock = generator.CreateBlock(_prefab, orders[rowOrder(y)]);
                    RectTransform rect = (RectTransform)newBlock.transform;

                    rect.anchorMin = center;
                    rect.anchorMax = center;
                    rect.pivot = center;
                    rect.localScale = Vector3.one;
                    rect.localRotation = Quaternion.identity;
                    rect.sizeDelta = size;
                    rect.anchoredPosition = layout.BlockRectPosition(x, y);

                    newBlock.SetOrder(x, y, xCount, yCount);
                    blocks[x, y] = newBlock;
                }
            }
        }

        /// <summary>
        /// マップデータ（地形・ギミック・テーマ・チェックポイント）をブロックに反映
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_sprites"></param>
        /// <param name="_checkpoints"></param>
        /// <param name="_checkpointPugIds"></param>
        public void ApplyMap(MapData _mapData, ThemeSprites _sprites, IReadOnlyList<Vector2Int> _checkpoints, IReadOnlyList<int> _checkpointPugIds)
        {
            buildRing(_mapData, _sprites);
            applyObstructPaths(_mapData);

            for (int x = 0; x < _mapData.width; x++)
            {
                for (int y = 0; y < _mapData.height; y++)
                {
                    Block block = blocks[x, y];
                    eBlockType type = _mapData.GetBlockType(x, y);
                    // 通れないブロックには短いデコ（小さいデコ 4〜7）を置く。Setup より前に決める
                    block.SetDecoChoice(_mapData.themeId, BlockTypeUtility.IsObstruct(type) ? TallDecoCount + hashCell(x, y, _mapData.themeId) % 4 : -1);
                    block.Setup(type, _mapData.GetBlockSubTypes(x, y), _sprites);
                    block.SetDecoVisible(!_mapData.IsNearStartOrGoal(x, y));
                }
            }

            for (int i = 0; i < _checkpoints.Count; i++)
            {
                Get(_checkpoints[i]).SetCheckpoint(i + 1, _checkpointPugIds[i]);
            }
        }

        /// <summary>
        /// マップの上・左・右の外側に、1マス分の枠を並べる（下は並べない）。
        /// 枠は軽いブロック（土台とデコ）で、作り直さず使い回す。デコは位置とテーマで決まる（毎回同じ）
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_sprites"></param>
        private void buildRing(MapData _mapData, ThemeSprites _sprites)
        {
            if (_sprites == null || generator == null)
            {
                return;
            }

            int w = _mapData.width;
            int h = _mapData.height;

            // 枠は2マス分。マスに近い層は小さいデコか空き（20%）、外側の層は高いデコ
            var cells = new List<RingCell>();
            foreach (KeyValuePair<Vector2Int, int> pair in ringShapeCells(_mapData))
            {
                Vector2Int cell = pair.Key;
                bool isOuter = pair.Value == RingThickness;
                int hash = hashCell(cell.x, cell.y, _mapData.themeId);
                int pick = isOuter ? hash % TallDecoCount : pickInner(hash);
                // 並び順（奥の行ほど小さい鍵）
                int flippedY = h - 1 - cell.y;
                int key = w * h - (flippedY * (w + 2 * RingThickness) + cell.x);
                cells.Add(new RingCell { X = cell.x, Y = cell.y, Pick = pick, Key = key });
            }
            cells.Sort((_a, _b) => _a.Key.CompareTo(_b.Key));

            ringCells.Clear();
            foreach (RingCell cell in cells)
            {
                ringCells.Add(new Vector2Int(cell.X, cell.Y));
            }

            // 土台を全部並べてから、デコを並べる（デコが土台に隠れないように）
            for (int i = 0; i < cells.Count; i++)
            {
                if (i >= ring.Count && !addRingBlock())
                {
                    break;
                }
                RingBlock b = ring[i];
                b.transform.SetParent(orders[rowOrder(cells[i].Y)], false);
                setupRingRect((RectTransform)b.transform, cells[i]);
                b.transform.SetAsLastSibling();
                b.Show(_sprites.Untouched);
            }

            int tallUsed = 0;
            int smallUsed = 0;
            ringDecoByCell.Clear();
            for (int i = 0; i < cells.Count; i++)
            {
                if (i >= ring.Count || cells[i].Pick < 0)
                {
                    continue;
                }
                bool isTall = cells[i].Pick < TallDecoCount;
                RingDeco d = getRingDeco(isTall, isTall ? tallUsed++ : smallUsed++);
                if (d == null)
                {
                    continue;
                }
                d.transform.SetParent(orders[decoOrder(cells[i].Y)], false);
                setupRingRect((RectTransform)d.transform, cells[i]);
                d.transform.SetAsLastSibling();
                d.Show(_sprites.GetDeco(cells[i].Pick), _mapData.themeId, cells[i].Pick);
                ringDecoByCell[new Vector2Int(cells[i].X, cells[i].Y)] = d;
            }

            for (int i = cells.Count; i < ring.Count; i++)
            {
                ring[i].Hide();
            }
            for (int i = tallUsed; i < tallDecos.Count; i++)
            {
                tallDecos[i].Hide();
            }
            for (int i = smallUsed; i < smallDecos.Count; i++)
            {
                smallDecos[i].Hide();
            }
        }

        /// <summary>
        /// マスが地形の中か（盤面の中で、空きでない）
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_x"></param>
        /// <param name="_y"></param>
        private static bool isMapCell(MapData _mapData, int _x, int _y)
        {
            return _mapData.IsInside(_x, _y) && _mapData.GetBlockType(_x, _y) != eBlockType.Empty;
        }

        /// <summary>
        /// 地形の形に沿った枠のマス（地形の上・左・右から、RingThickness マス分）。戻り値は マス → 層（1 = 地形に近い）
        /// </summary>
        /// <param name="_mapData"></param>
        private static Dictionary<Vector2Int, int> ringShapeCells(MapData _mapData)
        {
            var layers = new Dictionary<Vector2Int, int>();
            var queue = new Queue<Vector2Int>();

            // 1層目：地形の上・左・右に接する空きマス（地形の下は除く）
            for (int x = 0; x < _mapData.width; x++)
            {
                for (int y = 0; y < _mapData.height; y++)
                {
                    if (!isMapCell(_mapData, x, y))
                    {
                        continue;
                    }
                    foreach (Vector2Int next in new[] { new Vector2Int(x, y - 1), new Vector2Int(x - 1, y), new Vector2Int(x + 1, y) })
                    {
                        if (isRingCandidate(_mapData, next) && !layers.ContainsKey(next))
                        {
                            layers[next] = 1;
                            queue.Enqueue(next);
                        }
                    }
                }
            }

            // 2層目以降：外へ広げる（RingThickness まで）
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                int layer = layers[cell];
                if (layer >= RingThickness)
                {
                    continue;
                }
                foreach (Vector2Int next in new[] { cell + Vector2Int.up, cell + Vector2Int.down, cell + Vector2Int.left, cell + Vector2Int.right })
                {
                    if (isRingCandidate(_mapData, next) && !layers.ContainsKey(next))
                    {
                        layers[next] = layer + 1;
                        queue.Enqueue(next);
                    }
                }
            }
            return layers;
        }

        /// <summary>
        /// 枠に使えるマスか（地形の外、マップの範囲の上と左右の外側、地形の下側ではない）
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_cell"></param>
        private static bool isRingCandidate(MapData _mapData, Vector2Int _cell)
        {
            if (_cell.y < -RingThickness || _cell.y >= _mapData.height)
            {
                return false;
            }
            if (_cell.x < -RingThickness || _cell.x >= _mapData.width + RingThickness)
            {
                return false;
            }
            if (isMapCell(_mapData, _cell.x, _cell.y))
            {
                return false;
            }
            return !isMapCell(_mapData, _cell.x, _cell.y - 1);
        }

        /// <summary>
        /// 内側の枠のデコ（80%: 小さいデコ 4〜7、20%: なし -1）
        /// </summary>
        /// <param name="_hash"></param>
        private static int pickInner(int _hash)
        {
            if (_hash % 100 < 80)
            {
                return TallDecoCount + (_hash / 100) % TallDecoCount;
            }
            return -1;
        }

        /// <summary>
        /// 枠のブロックを1つ増やす（プレハブがなければ false）
        /// </summary>
        private bool addRingBlock()
        {
            RingBlock b = generator.CreateRingBlock(orders[0]);
            if (b == null)
            {
                return false;
            }
            ring.Add(b);
            return true;
        }

        /// <summary>
        /// 枠のデコを、使い回す所から取る（足りなければ作る）。プレハブがなければ null
        /// </summary>
        /// <param name="_isTall"></param>
        /// <param name="_index"></param>
        private RingDeco getRingDeco(bool _isTall, int _index)
        {
            List<RingDeco> pool = _isTall ? tallDecos : smallDecos;
            if (_index >= pool.Count)
            {
                pool.Add(generator.CreateRingDeco(_isTall, orders[1]));
            }
            return pool[_index];
        }

        /// <summary>
        /// 枠の部品をマスの位置に合わせる（土台とデコは同じ位置）
        /// </summary>
        /// <param name="_rect"></param>
        /// <param name="_cell"></param>
        private void setupRingRect(RectTransform _rect, RingCell _cell)
        {
            var center = new Vector2(0.5f, 0.5f);
            _rect.anchorMin = center;
            _rect.anchorMax = center;
            _rect.pivot = center;
            _rect.localScale = Vector3.one;
            _rect.localRotation = Quaternion.identity;
            _rect.sizeDelta = new Vector2(MapLayout.CellSize, MapLayout.CellSize * MapLayout.TileHeightRate);
            _rect.anchoredPosition = layout.BlockRectPosition(_cell.X, _cell.Y);
        }

        /// <summary>
        /// 行 y の枠とブロックの親の番号（上の枠の行 y = -RingThickness が 0）
        /// </summary>
        /// <param name="_y"></param>
        private static int rowOrder(int _y)
        {
            return 2 * (_y + RingThickness);
        }

        /// <summary>
        /// 行 y のデコの親の番号（枠とブロックの親の次）
        /// </summary>
        /// <param name="_y"></param>
        private static int decoOrder(int _y)
        {
            return rowOrder(_y) + 1;
        }

        /// <summary>
        /// マスの位置とテーマから決まる、毎回同じ値（0 以上）
        /// </summary>
        /// <param name="_x"></param>
        /// <param name="_y"></param>
        /// <param name="_themeId"></param>
        private static int hashCell(int _x, int _y, int _themeId)
        {
            unchecked
            {
                uint v = (uint)(_x * 73856093) ^ (uint)(_y * 19349663) ^ (uint)(_themeId * 83492791);
                v ^= v >> 13;
                v *= 0x5bd1e995;
                v ^= v >> 15;
                return (int)(v & 0x7fffffff);
            }
        }

        /// <summary>
        /// 1マスだけ経路の表示に戻す（Long Press の線を消す時）
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_path"></param>
        /// <param name="_mapData"></param>
        /// <param name="_hint"></param>
        public void ApplyCell(Vector2Int _cell, PuzzlePath _path, MapData _mapData, HintPlan _hint)
        {
            applyCell(_cell, _path, _mapData, _hint, _path.LockedIndex);
        }

        /// <summary>
        /// 通れないブロックと枠の経路を出す（同じ仲間とつながるマスだけ）
        /// </summary>
        /// <param name="_mapData"></param>
        private void applyObstructPaths(MapData _mapData)
        {
            var members = new HashSet<Vector2Int>(ringCells);
            for (int x = 0; x < _mapData.width; x++)
            {
                for (int y = 0; y < _mapData.height; y++)
                {
                    if (BlockTypeUtility.IsObstruct(_mapData.GetBlockType(x, y)))
                    {
                        members.Add(new Vector2Int(x, y));
                    }
                }
            }

            bool isMember(Vector2Int _cell) => members.Contains(_cell);
            for (int x = 0; x < _mapData.width; x++)
            {
                for (int y = 0; y < _mapData.height; y++)
                {
                    if (BlockTypeUtility.IsObstruct(_mapData.GetBlockType(x, y)))
                    {
                        Get(new Vector2Int(x, y)).SetObstructPath(new Vector2Int(x, y), _mapData.themeId, isMember);
                    }
                }
            }
            for (int i = 0; i < ringCells.Count; i++)
            {
                ring[i].SetObstructPath(ringCells[i], _mapData.themeId, isMember);
            }
        }

        /// <summary>
        /// 経路の下地を作って表示（マップの形と枠に沿う。ApplyMap の後に呼ぶ）
        /// </summary>
        /// <param name="_mapData"></param>
        public void ApplyBasePath(MapData _mapData)
        {
            Texture2D texture = BasePathBuilder.Build(_mapData.themeId, _mapData.width, _mapData.height, cell => _mapData.GetBlockType(cell.x, cell.y) != eBlockType.Empty, ringCells, cell => layout.BlockPosition(cell.x, cell.y), out Rect bounds);
            generator.ShowBasePath(texture, bounds);
        }

        /// <summary>
        /// 経路を全ブロックに反映（1ブロック1回ずつ。経路に残るブロックのアニメーションを再生し直さない）
        /// </summary>
        /// <param name="_path"></param>
        /// <param name="_mapData"></param>
        public void ApplyPath(PuzzlePath _path, MapData _mapData, HintPlan _hint)
        {
            // 経路は反映中に変わらないので、こわれた橋の位置は 1 回だけ求める
            int lockedIndex = _path.LockedIndex;
            for (int x = 0; x < _mapData.width; x++)
            {
                for (int y = 0; y < _mapData.height; y++)
                {
                    applyCell(new Vector2Int(x, y), _path, _mapData, _hint, lockedIndex);
                }
            }

            // 通ったマスの経路画像は周りの通ったマスで決まるので、経路の反映後に全ブロックで決める
            for (int x = 0; x < _mapData.width; x++)
            {
                for (int y = 0; y < _mapData.height; y++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    Get(cell).SetWalkedPath(cell, _mapData.themeId, isWalkedCell);
                }
            }

            bool isWalkedCell(Vector2Int _neighbour)
            {
                return _path.IndexOf(_neighbour) >= 0;
            }
        }

        /// <summary>
        /// 1マス分の経路の見た目（順番・次に進めるか・Goal・線・ギミック）
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_path"></param>
        /// <param name="_mapData"></param>
        /// <param name="_hint"></param>
        /// <param name="_lockedIndex"></param>
        private void applyCell(Vector2Int _cell, PuzzlePath _path, MapData _mapData, HintPlan _hint, int _lockedIndex)
        {
            IReadOnlyList<Vector2Int> cells = _path.Cells;
            int last = cells.Count - 1;
            int step = _path.IndexOf(_cell);
            Block block = Get(_cell);

            block.SetPathStep(step);
            block.SetPills(_cell == _path.Head, _path.CanEnterGoal, _path.IsCleared);

            // ワープで飛んだ所には線を引かない
            Vector2Int toPrevious = step > 0 && !_path.IsWarpArrival(step) ? cells[step - 1] - _cell : Vector2Int.zero;
            Vector2Int toNext = step >= 0 && step < last && !_path.IsWarpArrival(step + 1) ? cells[step + 1] - _cell : Vector2Int.zero;
            block.SetLine(step >= 0, toPrevious, toNext);

            // 経路の外にあるヒントのマスだけ、ヒントの線を出す（経路に乗ったら普通の線になる）
            bool isHint = _hint != null && step < 0 && _hint.Contains(_cell);
            block.SetHint(isHint, isHint ? _hint.PreviousDirection(_cell) : Vector2Int.zero, isHint ? _hint.NextDirection(_cell) : Vector2Int.zero);

            gimmickSync.Apply(block, _cell, step, _lockedIndex, _path, _mapData);
        }
    }
}
