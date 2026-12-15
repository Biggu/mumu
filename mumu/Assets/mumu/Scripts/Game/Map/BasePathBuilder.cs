using System.Collections.Generic;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// マップの形と枠に沿った経路の下地の画像を作る
    /// </summary>
    public static class BasePathBuilder
    {
        /// <summary>経路の太さ（マップと枠の外側のマス数）。MapLayoutSetting で設定</summary>
        private static int PathThickness => MapLayoutSetting.Current.BasePathThickness;
        /// <summary>1マスの上面の大きさ（px）。MapLayout.CellSize と同じ</summary>
        private const int TilePixels = 64;

        /// <summary>面の画像のピクセル（上の行から）。一度読んだものは使い回す</summary>
        private static readonly Dictionary<Sprite, Color32[]> pixelCache = new Dictionary<Sprite, Color32[]>();

        /// <summary>
        /// 経路の下地の画像を作る。マップと枠（外側 PathThickness マス）の外側だけに経路を置く
        /// </summary>
        /// <param name="_themeId"></param>
        /// <param name="_width"></param>
        /// <param name="_height"></param>
        /// <param name="_isTerrain"></param>
        /// <param name="_ringCells"></param>
        /// <param name="_topCenter"></param>
        /// <param name="_bounds"></param>
        public static Texture2D Build(int _themeId, int _width, int _height, System.Func<Vector2Int, bool> _isTerrain, IReadOnlyList<Vector2Int> _ringCells, System.Func<Vector2Int, Vector2> _topCenter, out Rect _bounds)
        {
            // 地形と枠の範囲（この中は経路の下に入る）
            var region = new HashSet<Vector2Int>(_ringCells);
            for (int x = 0; x < _width; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    if (_isTerrain(new Vector2Int(x, y)))
                    {
                        region.Add(new Vector2Int(x, y));
                    }
                }
            }

            int minX = int.MaxValue;
            int minY = int.MaxValue;
            int maxX = int.MinValue;
            int maxY = int.MinValue;
            foreach (Vector2Int cell in region)
            {
                minX = Mathf.Min(minX, cell.x);
                minY = Mathf.Min(minY, cell.y);
                maxX = Mathf.Max(maxX, cell.x);
                maxY = Mathf.Max(maxY, cell.y);
            }
            minX -= PathThickness;
            minY -= PathThickness;
            maxX += PathThickness;
            maxY += PathThickness;

            // 範囲の外側へ PathThickness 層まで広げる（経路の場所）
            var layers = new Dictionary<Vector2Int, int>();
            var queue = new Queue<Vector2Int>();
            foreach (Vector2Int cell in region)
            {
                foreach (Vector2Int next in neighbours(cell))
                {
                    if (canPlace(next, region, minX, minY, maxX, maxY) && !layers.ContainsKey(next))
                    {
                        layers[next] = 1;
                        queue.Enqueue(next);
                    }
                }
            }
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                int layer = layers[cell];
                if (layer >= PathThickness)
                {
                    continue;
                }
                foreach (Vector2Int next in neighbours(cell))
                {
                    if (canPlace(next, region, minX, minY, maxX, maxY) && !layers.ContainsKey(next))
                    {
                        layers[next] = layer + 1;
                        queue.Enqueue(next);
                    }
                }
            }

            var path = new HashSet<Vector2Int>(layers.Keys);
            addEnclosedCells(region, path, minX, minY, maxX, maxY);
            // 経路の中は全部経路で埋める（地形と枠の下も含む）
            var paint = new HashSet<Vector2Int>(path);
            paint.UnionWith(region);
            bool isPathCell(Vector2Int _cell) => paint.Contains(_cell);

            // 経路の画像の範囲（マスの上面の外側）
            float half = TilePixels * 0.5f;
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);
            foreach (Vector2Int cell in paint)
            {
                Vector2 center = _topCenter(cell);
                min =Vector2.Min(min, center - new Vector2(half, half));
                max = Vector2.Max(max, center + new Vector2(half, half));
            }
            _bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);

            int width = Mathf.RoundToInt(max.x - min.x);
            int height = Mathf.RoundToInt(max.y - min.y);
            var pixels = new Color32[width * height];
            foreach (Vector2Int cell in paint)
            {
                BlockPathFace.GetFace(_themeId, cell, isPathCell, out Sprite sprite, out int clockwise);
                Color32[] tile = rotateClockwise(readPixels(sprite), clockwise / 90);
                Vector2 center = _topCenter(cell);
                int left = Mathf.RoundToInt(center.x - half - min.x);
                int bottom = Mathf.RoundToInt(center.y - half - min.y);
                for (int row = 0; row < TilePixels; row++)
                {
                    for (int col = 0; col < TilePixels; col++)
                    {
                        int py = bottom + (TilePixels - 1 - row);
                        pixels[py * width + left + col] = tile[row * TilePixels + col];
                    }
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        /// <summary>
        /// 範囲の外とつながらない空きマス（地形の中の穴）を経路に加える
        /// </summary>
        /// <param name="_region"></param>
        /// <param name="_path"></param>
        /// <param name="_minX"></param>
        /// <param name="_minY"></param>
        /// <param name="_maxX"></param>
        /// <param name="_maxY"></param>
        private static void addEnclosedCells(HashSet<Vector2Int> _region, HashSet<Vector2Int> _path, int _minX, int _minY, int _maxX, int _maxY)
        {
            // 範囲の端から、空きマスを外とつながる順にたどる
            var outside = new HashSet<Vector2Int>();
            var queue = new Queue<Vector2Int>();
            for (int x = _minX; x <= _maxX; x++)
            {
                for (int y = _minY; y <= _maxY; y++)
                {
                    bool isBorder = x == _minX || x == _maxX || y == _minY || y == _maxY;
                    var cell = new Vector2Int(x, y);
                    if (isBorder && !_region.Contains(cell) && outside.Add(cell))
                    {
                        queue.Enqueue(cell);
                    }
                }
            }
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                foreach (Vector2Int next in neighbours(cell))
                {
                    if (canPlace(next, _region, _minX, _minY, _maxX, _maxY) && outside.Add(next))
                    {
                        queue.Enqueue(next);
                    }
                }
            }

            // 外とつながらない空きマスは中の穴なので、経路で埋める
            for (int x = _minX; x <= _maxX; x++)
            {
                for (int y = _minY; y <= _maxY; y++)
                {
                    var cell = new Vector2Int(x, y);
                    if (!_region.Contains(cell) && !outside.Contains(cell))
                    {
                        _path.Add(cell);
                    }
                }
            }
        }

        /// <summary>
        /// 上下左右の隣のマス
        /// </summary>
        /// <param name="_cell"></param>
        private static Vector2Int[] neighbours(Vector2Int _cell)
        {
            return new[]
            {
                _cell + Vector2Int.up,
                _cell + Vector2Int.down,
                _cell + Vector2Int.left,
                _cell + Vector2Int.right,
            };
        }

        /// <summary>
        /// 経路を置けるマスか（範囲の中で、地形と枠の外）
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_region"></param>
        /// <param name="_minX"></param>
        /// <param name="_minY"></param>
        /// <param name="_maxX"></param>
        /// <param name="_maxY"></param>
        private static bool canPlace(Vector2Int _cell, HashSet<Vector2Int> _region, int _minX, int _minY, int _maxX, int _maxY)
        {
            if (_cell.x < _minX || _cell.x > _maxX || _cell.y < _minY || _cell.y > _maxY)
            {
                return false;
            }
            return !_region.Contains(_cell);
        }

        /// <summary>
        /// 面の画像をピクセルで読む（上の行から）
        /// </summary>
        /// <param name="_sprite"></param>
        private static Color32[] readPixels(Sprite _sprite)
        {
            if (pixelCache.TryGetValue(_sprite, out Color32[] cached))
            {
                return cached;
            }

            Texture2D source = _sprite.texture;
            Rect r = _sprite.textureRect;
            Rect uv = new Rect(
                r.x / source.width,
                r.y / source.height,
                r.width / source.width,
                r.height / source.height);

            RenderTexture target = RenderTexture.GetTemporary(TilePixels, TilePixels, 0, RenderTextureFormat.ARGB32);
            target.filterMode = FilterMode.Point;
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = target;
            GL.Clear(true, true, Color.clear);
            GL.PushMatrix();
            GL.LoadPixelMatrix(0, TilePixels, TilePixels, 0);
            Graphics.DrawTexture(new Rect(0, 0, TilePixels, TilePixels), source, uv, 0, 0, 0, 0);
            GL.PopMatrix();

            var readback = new Texture2D(TilePixels, TilePixels, TextureFormat.RGBA32, false);
            readback.ReadPixels(new Rect(0, 0, TilePixels, TilePixels), 0, 0);
            Color32[] stored = readback.GetPixels32();

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(readback);

            // テクスチャは下から並ぶので、上の行から並べ直す
            var topFirst = new Color32[TilePixels * TilePixels];
            for (int y = 0; y < TilePixels; y++)
            {
                for (int x = 0; x < TilePixels; x++)
                {
                    topFirst[y * TilePixels + x] = stored[(TilePixels - 1 - y) * TilePixels + x];
                }
            }
            pixelCache.Add(_sprite, topFirst);
            return topFirst;
        }

        /// <summary>
        /// ピクセルを時計回りに回す（quarterTurns 回 90 度）
        /// </summary>
        /// <param name="_source"></param>
        /// <param name="_quarterTurns"></param>
        private static Color32[] rotateClockwise(Color32[] _source, int _quarterTurns)
        {
            Color32[] current = _source;
            for (int turn = 0; turn < _quarterTurns % 4; turn++)
            {
                var next = new Color32[current.Length];
                for (int y = 0; y < TilePixels; y++)
                {
                    for (int x = 0; x < TilePixels; x++)
                    {
                        next[y * TilePixels + x] = current[(TilePixels - 1 - x) * TilePixels + y];
                    }
                }
                current = next;
            }
            return current;
        }
    }
}
