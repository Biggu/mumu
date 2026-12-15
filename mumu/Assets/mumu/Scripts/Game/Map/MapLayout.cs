using System.Collections.Generic;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// マスの表示位置（フラットな正方形グリッド）。InGameMap と GardenMap（おにわ）で使う
    /// </summary>
    public class MapLayout
    {
        /// <summary>1マスの大きさ（px）。上面は 64×64、横の間隔も行の間隔も 64。720 幅 ÷ 64 = 最大 11 マス</summary>
        public const float CellSize = 64f;
        /// <summary>ブロック画像の高さ（幅に対する倍率）。上面 64 px + 下の土台 32 px = 96 px</summary>
        public const float TileHeightRate = 1.5f;
        /// <summary>土台の高さ（幅に対する倍率）。32 / 64</summary>
        public const float BaseRate = 0.5f;

        /// <summary>マスの間隔（px）＝ 1マスの大きさ ＋ MapLayoutSetting の隙間</summary>
        public static float Pitch => CellSize + MapLayoutSetting.Current.AdditionalCellSpacing;

        /// <summary>隣のマスまでの距離（ローカル座標）</summary>
        public static float CellDistance => Pitch;

        /// <summary>
        /// ブロック画像の矩形の中心を、上面の中心からずらす量（土台の分だけ下）
        /// </summary>
        /// <param name="_cellSize"></param>
        public static Vector2 RectOffset(float _cellSize)
        {
            return new Vector2(0f, -_cellSize * BaseRate * 0.5f);
        }

        /// <summary>通れない・通過済みブロックの持ち上げ量（px）</summary>
        public const float RaiseHeight = 6f;

        private readonly MapData mapData;

        /// <summary>表示の中心を合わせるためのずれ（フラットでは 0 のまま）</summary>
        public Vector2 CenterOffset { get; set; } = Vector2.zero;

        /// <summary>
        /// マップのサイズに合わせて作る
        /// </summary>
        /// <param name="_mapData"></param>
        public MapLayout(MapData _mapData)
        {
            mapData = _mapData;
        }

        /// <summary>
        /// マスの表示位置（mapRoot の座標系）。盤面の中心が原点、y=0 が画面の上（奥）
        /// </summary>
        /// <param name="_x"></param>
        /// <param name="_y"></param>
        public Vector2 BlockPosition(int _x, int _y)
        {
            return CenterPosition(_x, _y, mapData.width, mapData.height) - CenterOffset;
        }

        /// <summary>
        /// 盤面の大きさから、マスの表示位置（盤面の中心が原点、y=0 が上）を出す。本マップと箱庭で共有
        /// </summary>
        /// <param name="_x"></param>
        /// <param name="_y"></param>
        /// <param name="_width"></param>
        /// <param name="_height"></param>
        public static Vector2 CenterPosition(int _x, int _y, int _width, int _height)
        {
            float x = (_x - (_width - 1) * 0.5f) * Pitch;
            float y = ((_height - 1) * 0.5f - _y) * Pitch;
            return new Vector2(x, y);
        }

        /// <summary>
        /// ブロック画像の矩形の中心（mapRoot の座標系）。上面の中心から土台の分だけ下
        /// </summary>
        /// <param name="_x"></param>
        /// <param name="_y"></param>
        public Vector2 BlockRectPosition(int _x, int _y)
        {
            return BlockPosition(_x, _y) + RectOffset(CellSize);
        }

        /// <summary>
        /// ローカル座標 → マス（盤面の外・空きマスでも返す）
        /// </summary>
        /// <param name="_local"></param>
        public Vector2Int CellAt(Vector2 _local)
        {
            Vector2 p = _local + CenterOffset;
            int x = Mathf.RoundToInt(p.x / Pitch + (mapData.width - 1) * 0.5f);
            int y = Mathf.RoundToInt((mapData.height - 1) * 0.5f - p.y / Pitch);
            return new Vector2Int(x, y);
        }

        /// <summary>
        /// マスの上面の中心（mapRoot の座標系）。フラットでは持ち上げない
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_isRaised"></param>
        public Vector2 TopFacePosition(Vector2Int _cell, bool _isRaised)
        {
            return BlockPosition(_cell.x, _cell.y);
        }

        /// <summary>
        /// 指の判定に使うマスの中心（mapRoot の座標系）
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_isRaised"></param>
        public Vector2 JudgeTopCenter(Vector2Int _cell, bool _isRaised)
        {
            return BlockPosition(_cell.x, _cell.y);
        }

        /// <summary>
        /// 空きマス以外の範囲と、追加の枠のマス（mapRoot の座標系）
        /// </summary>
        /// <param name="_extraCells"></param>
        public Rect ContentBounds(IEnumerable<Vector2Int> _extraCells)
        {
            Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
            Vector2 max = new Vector2(float.MinValue, float.MinValue);

            for (int x = 0; x < mapData.width; x++)
            {
                for (int y = 0; y < mapData.height; y++)
                {
                    if (mapData.GetBlockType(x, y) == eBlockType.Empty)
                    {
                        continue;
                    }
                    expandToBlock(BlockRectPosition(x, y), ref min, ref max);
                }
            }

            foreach (Vector2Int cell in _extraCells)
            {
                expandToBlock(BlockRectPosition(cell.x, cell.y), ref min, ref max);
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        /// <summary>
        /// ブロックの画像の矩形（上面と土台の両方）を範囲に広げる
        /// </summary>
        /// <param name="_rectCenter"></param>
        /// <param name="_min"></param>
        /// <param name="_max"></param>
        private static void expandToBlock(Vector2 _rectCenter, ref Vector2 _min, ref Vector2 _max)
        {
            Vector2 half = new Vector2(CellSize * 0.5f, CellSize * TileHeightRate * 0.5f);
            _min = Vector2.Min(_min, _rectCenter - half);
            _max = Vector2.Max(_max, _rectCenter + half);
        }

        /// <summary>
        /// ローカル座標がマス（正方形）の中か
        /// </summary>
        /// <param name="_local"></param>
        /// <param name="_cell"></param>
        /// <param name="_isRaised"></param>
        public bool IsInTopFace(Vector2 _local, Vector2Int _cell, bool _isRaised)
        {
            Vector2 diff = _local - TopFacePosition(_cell, _isRaised);
            return Mathf.Abs(diff.x) <= CellSize * 0.5f && Mathf.Abs(diff.y) <= CellSize * 0.5f;
        }
    }
}
