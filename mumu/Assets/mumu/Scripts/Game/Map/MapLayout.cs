using UnityEngine;

namespace mumu
{
    /// <summary>
    /// マスの表示位置（フラットな正方形グリッド）。InGameMap で使う。おにわ（GardenMap）は下のアイソメ用の定数を使う
    /// </summary>
    public class MapLayout
    {
        /// <summary>1マスの大きさ（px）。上面は 32×32、横の間隔も行の間隔も 32。720 幅 ÷ 32 = 最大 22 マス</summary>
        public const float CellSize = 32f;
        /// <summary>ブロック画像の高さ（幅に対する倍率）。上面 32 px + 下の土台 8 px = 40 px</summary>
        public const float TileHeightRate = 1.25f;
        /// <summary>土台の高さ（幅に対する倍率）。8 / 32</summary>
        public const float BaseRate = 0.25f;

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

        /// <summary>ブロックの幅（px）。おにわ（アイソメ）用</summary>
        public const int BlockSize = 60;
        public const int BlockSpacing = 0;
        /// <summary>ブロック中心からキューブ上面の中心までの高さ。おにわ（アイソメ）用</summary>
        public const float TopFaceOffsetY = BlockSize * 0.25f;
        public const float TileWidth = BlockSize + BlockSpacing;
        /// <summary>おにわ（アイソメ）用の半分の幅</summary>
        public const float HalfTileWidth = TileWidth * 0.5f;
        /// <summary>おにわ（アイソメ）用の半分の高さ</summary>
        public const float HalfTileHeight = TileWidth * 0.25f;
        /// <summary>通れない・通過済みブロックの持ち上げ量。おにわ（アイソメ）用</summary>
        public const float RaiseHeight = 6f;
        /// <summary>判定の高さのずれ（フラット表示では 0）</summary>
        public const float JudgeTopCenterOffsetY = 0f;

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
            float x = (_x - (mapData.width - 1) * 0.5f) * Pitch;
            float y = ((mapData.height - 1) * 0.5f - _y) * Pitch;
            return new Vector2(x, y) - CenterOffset;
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
        /// 空きマス以外の範囲（mapRoot の座標系）
        /// </summary>
        public Rect ContentBounds()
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

                    Vector2 center = BlockPosition(x, y);
                    min = Vector2.Min(min, center - Vector2.one * (CellSize * 0.5f));
                    max = Vector2.Max(max, center + Vector2.one * (CellSize * 0.5f));
                }
            }

            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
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
