using System.Collections.Generic;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// マップ生成で共通の方向・範囲・通れる判定
    /// </summary>
    internal static class MapGrid
    {
        /// <summary>上下左右（順番を変えると同じ seed の結果が変わるので注意）</summary>
        public static readonly Vector2Int[] Directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        /// <summary>
        /// 座標が幅・高さの範囲内か
        /// </summary>
        /// <param name="_x"></param>
        /// <param name="_y"></param>
        /// <param name="_width"></param>
        /// <param name="_height"></param>
        public static bool IsInRange(int _x, int _y, int _width, int _height)
        {
            return _x >= 0 && _y >= 0 && _x < _width && _y < _height;
        }

        /// <summary>
        /// マスが範囲内か
        /// </summary>
        /// <param name="_cells"></param>
        /// <param name="_x"></param>
        /// <param name="_y"></param>
        public static bool IsInside(eCell[,] _cells, int _x, int _y)
        {
            return IsInRange(_x, _y, _cells.GetLength(0), _cells.GetLength(1));
        }

        /// <summary>
        /// 範囲内で、経路にできるマスか
        /// </summary>
        /// <param name="_cells"></param>
        /// <param name="_x"></param>
        /// <param name="_y"></param>
        public static bool IsMoveableAt(eCell[,] _cells, int _x, int _y)
        {
            return IsInside(_cells, _x, _y) && IsMoveable(_cells[_x, _y]);
        }

        /// <summary>
        /// 経路にできるマスか（陸・橋）
        /// </summary>
        /// <param name="_cell"></param>
        public static bool IsMoveable(eCell _cell)
        {
            return _cell == eCell.Land || _cell == eCell.Bridge;
        }

        /// <summary>
        /// 並べ替え（シードで順番を決める。Fisher-Yates）
        /// </summary>
        /// <param name="_list"></param>
        /// <param name="_random"></param>
        public static void Shuffle<T>(IList<T> _list, System.Random _random)
        {
            for (int i = _list.Count - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                T tmp = _list[i];
                _list[i] = _list[j];
                _list[j] = tmp;
            }
        }
    }
}
