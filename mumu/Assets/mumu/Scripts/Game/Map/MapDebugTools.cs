#if UNITY_EDITOR
using System;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// エディタでの確認用の操作（ゲームの動作には使わない）
    /// </summary>
    public class MapDebugTools
    {
        /// <summary>
        /// 設計した経路どおりに Goal まで進める（クリア演出も通常どおり）
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_path"></param>
        /// <param name="_move"></param>
        /// <param name="_refresh"></param>
        public void Solve(MapData _mapData, PuzzlePath _path, Func<Vector2Int, eMoveResult> _move, Action _refresh)
        {
            if (_path.IsCleared || !_mapData.TryFindBlock(eBlockType.Goal, out Vector2Int goal))
            {
                return;
            }

            _path.Reset();
            foreach (Vector2Int waypoint in _mapData.GetWaypointPositions(out _))
            {
                _path.MoveTo(waypoint);
            }
            _refresh();
            _move(goal);
        }

    }
}
#endif
