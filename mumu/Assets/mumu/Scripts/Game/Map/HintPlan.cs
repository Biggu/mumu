using System.Collections.Generic;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// ヒント（設計した経路の両端）。N 回目は Start 側・Goal 側それぞれ、5% × N と 最低マス数 ÷ 2 × N の大きい方（途中は出さない）
    /// 次に使えるのは、まだ隠れているマスが HintMinHiddenToUse より多い時
    /// </summary>
    public class HintPlan
    {
        /// <summary>1 回使うごとに、Start 側と Goal 側それぞれ増える割合</summary>
        public const float RatePerUse = 0.05f;
        /// <summary>安全のための回数の上限（進まない設定で止まらないように）</summary>
        private const int SafetyUseLimit = 99;

        private readonly Vector2Int[] designed;
        private readonly Dictionary<Vector2Int, int> indexByCell = new Dictionary<Vector2Int, int>();
        private readonly HashSet<int> hinted = new HashSet<int>();

        /// <summary>
        /// 設計した経路（順番どおり）と、今まで使った回数からヒントを作る
        /// </summary>
        /// <param name="_designed"></param>
        /// <param name="_useCount">使った回数（0 なら何も出さない）</param>
        public HintPlan(Vector2Int[] _designed, int _useCount)
        {
            designed = _designed;
            for (int i = 0; i < designed.Length; i++)
            {
                indexByCell[designed[i]] = i;
            }
            choose(_useCount);
        }

#if UNITY_EDITOR
        /// <summary>
        /// 設計した経路を全部ヒントにする（デバッグ用）
        /// </summary>
        public void SelectAll()
        {
            for (int i = 0; i < designed.Length; i++)
            {
                hinted.Add(i);
            }
        }
#endif

        /// <summary>
        /// 経路の長さから、使える回数の上限を求める
        /// </summary>
        /// <param name="_routeLength"></param>
        public static int GetMaxUses(int _routeLength)
        {
            if (_routeLength <= 0)
            {
                return 0;
            }
            // 1 回目は必ず使える。その後は、隠れているマスが残っている間だけ増やす
            int uses = 1;
            while (uses < SafetyUseLimit && hiddenAfter(_routeLength, uses) > UserControlSetting.Current.HintMinHiddenToUse)
            {
                uses++;
            }
            return uses;
        }

        /// <summary>
        /// N 回使った後で、Start 側・Goal 側それぞれに出すマスの数（経路の長さを超えない）
        /// </summary>
        /// <param name="_routeLength"></param>
        /// <param name="_useCount"></param>
        public static int RevealPerEnd(int _routeLength, int _useCount)
        {
            if (_useCount <= 0 || _routeLength <= 0)
            {
                return 0;
            }
            int byRate = Mathf.RoundToInt(_routeLength * RatePerUse * _useCount);
            int byMinimum = Mathf.CeilToInt(UserControlSetting.Current.HintMinRevealCells * 0.5f) * _useCount;
            return Mathf.Min(Mathf.Max(byRate, byMinimum), _routeLength);
        }

        /// <summary>
        /// N 回使った後で、まだ隠れているマス
        /// </summary>
        /// <param name="_routeLength"></param>
        /// <param name="_useCount"></param>
        private static int hiddenAfter(int _routeLength, int _useCount)
        {
            return Mathf.Max(0, _routeLength - 2 * RevealPerEnd(_routeLength, _useCount));
        }

        /// <summary>
        /// 設計した経路の位置（順番どおり。見つからない番号は除く）
        /// </summary>
        /// <param name="_mapData"></param>
        public static Vector2Int[] GetDesignedPath(MapData _mapData)
        {
            Vector2Int[] positions = _mapData.GetWaypointPositions(out bool _);
            var result = new List<Vector2Int>(positions.Length);
            foreach (Vector2Int position in positions)
            {
                if (position != MapData.NoPosition)
                {
                    result.Add(position);
                }
            }
            return result.ToArray();
        }

        /// <summary>
        /// このマスがヒントか
        /// </summary>
        /// <param name="_cell"></param>
        public bool Contains(Vector2Int _cell)
        {
            return indexByCell.TryGetValue(_cell, out int index) && hinted.Contains(index);
        }

        /// <summary>
        /// 経路の前のマスがヒントなら、そちらへの向き（なければ zero）
        /// </summary>
        /// <param name="_cell"></param>
        public Vector2Int PreviousDirection(Vector2Int _cell)
        {
            return directionTo(_cell, -1);
        }

        /// <summary>
        /// 経路の次のマスがヒントなら、そちらへの向き（なければ zero）
        /// </summary>
        /// <param name="_cell"></param>
        public Vector2Int NextDirection(Vector2Int _cell)
        {
            return directionTo(_cell, 1);
        }

        /// <summary>
        /// 経路上の前後へ、ヒントのマスなら向きを返す
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_offset"></param>
        private Vector2Int directionTo(Vector2Int _cell, int _offset)
        {
            if (!indexByCell.TryGetValue(_cell, out int index))
            {
                return Vector2Int.zero;
            }
            // 隣が出していないマスでも、その方向へ短い線を出す（隠れている道へ向ける）
            int target = index + _offset;
            if (target < 0 || target >= designed.Length)
            {
                return Vector2Int.zero;
            }
            return designed[target] - _cell;
        }

        /// <summary>
        /// Start 側・Goal 側それぞれ RevealPerEnd のマスを出す
        /// </summary>
        /// <param name="_useCount"></param>
        private void choose(int _useCount)
        {
            int total = designed.Length;
            if (_useCount <= 0 || total == 0)
            {
                return;
            }

            int edge = RevealPerEnd(total, _useCount);
            for (int i = 0; i < edge; i++)
            {
                hinted.Add(i);
                hinted.Add(total - 1 - i);
            }
        }
    }
}
