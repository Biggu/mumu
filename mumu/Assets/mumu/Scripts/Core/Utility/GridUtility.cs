using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// 共通処理（GridUtility）
    /// </summary>
    public static class GridUtility
    {
        /// <summary>
        /// 「マスなし」を表す値
        /// </summary>
        public static readonly Vector2Int NoCell = new Vector2Int(int.MinValue, int.MinValue);


        /// <summary>
        /// 上・下・左・右の隣のマス
        /// </summary>
        public static readonly Vector2Int[] Directions4 = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        /// <summary>
        /// 符号（-1, 0, 1）
        /// </summary>
        /// <param name="_value"></param>
        public static int Sign(int _value)
        {
            return _value > 0 ? 1 : _value < 0 ? -1 : 0;
        }


        /// <summary>
        /// グリッド方向 → 画面上の角度（画像は右向き）
        /// </summary>
        /// <param name="_direction"></param>
        public static float GetPlaneAngle(Vector2Int _direction)
        {
            if (_direction.x > 0) return 0f;     // 右
            if (_direction.x < 0) return 180f;   // 左
            if (_direction.y > 0) return -90f;   // 下（エディタの下方向）
            return 90f;                          // 上（エディタの上方向）
        }
    }
}
