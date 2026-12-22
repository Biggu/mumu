using System;
using System.Collections.Generic;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// 長押しで選んだマスまでの道（先端から最短。ギミックや通れないマスの手前で止まる）
    /// </summary>
    public static class LongRoute
    {
        /// <summary>道が手前で止まった理由（案内の文に使う）</summary>
        public enum eStopReason
        {
            /// <summary>目標まで行けた</summary>
            None,
            /// <summary>閉じた扉の手前</summary>
            Gate,
            /// <summary>こわれる橋の手前</summary>
            Crumble,
            /// <summary>通れない地形（障害・水・空き）</summary>
            Other,
            /// <summary>やじるし・一方通行の決まりに合わない向き</summary>
            OneWay,
            /// <summary>カギ・スイッチの所で一度止まる</summary>
            Key,
            /// <summary>ワープの入口で一度止まる</summary>
            Warp,
            /// <summary>目標までの道がない</summary>
            NoRoute,
        }

        /// <summary>
        /// 道（先端の次から目標まで）を、ギミックで止まる所まで進める分だけ返す。止まった理由と場所も返す
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_path"></param>
        /// <param name="_route"></param>
        /// <param name="_target"></param>
        /// <param name="_reason"></param>
        /// <param name="_stopCell"></param>
        public static List<Vector2Int> TrimRoute(MapData _mapData, PuzzlePath _path, List<Vector2Int> _route, Vector2Int _target, out eStopReason _reason, out Vector2Int _stopCell)
        {
            var result = new List<Vector2Int>();
            _reason = eStopReason.None;
            _stopCell = _target;
            Vector2Int previous = _path.Head;
            for (int i = 0; i < _route.Count; i++)
            {
                Vector2Int cell = _route[i];
                Vector2Int exit = i + 1 < _route.Count ? _route[i + 1] - cell : Vector2Int.zero;
                // Goal は、ここまでに道のマス数が足りていれば入れる
                bool isGoalEnterable = isGoalCell(_mapData, cell) && _path.IndexOf(cell) < 0
                    && _path.MoveCount + result.Count >= _path.RequiredMoveCount && _path.IsGimmickAllowedAt(cell);
                eStep step = isGoalEnterable ? eStep.Stop : checkStep(_mapData, _path, cell, cell - previous, exit);
                if (step == eStep.Before)
                {
                    _reason = blockingReason(_mapData, _path, cell, cell - previous, exit);
                    _stopCell = cell;
                    break;
                }
                result.Add(cell);
                if (step == eStep.Stop)
                {
                    // 目標がそのマスなら、そこで着くので止まった理由は無い
                    if (cell != _target)
                    {
                        _reason = stopReasonAt(_mapData, cell);
                        _stopCell = cell;
                    }
                    break;
                }
                previous = cell;
            }
            return result;
        }

        /// <summary>
        /// 道の1マスの扱い（通る・そこで止まる・手前で止まる）
        /// </summary>
        private enum eStep
        {
            /// <summary>通って次へ</summary>
            Pass,
            /// <summary>そのマスに入って止まる（カギ・スイッチ・ワープの入口）</summary>
            Stop,
            /// <summary>入れないので、手前で止まる（閉じた扉・通れない地形・決まりに合わない向き）</summary>
            Before,
        }

        /// <summary>候補の道1本（先端の次から目標まで）。直線からの離れ方で評価する</summary>
        public sealed class RouteCandidate
        {
            /// <summary>先端の次から目標まで</summary>
            public readonly List<Vector2Int> Cells;
            /// <summary>直線から一番離れたマスの距離（小さいほど直線に沿う）</summary>
            public readonly float WorstDistance;
            /// <summary>直線から離れた距離の合計</summary>
            public readonly float TotalDistance;
            /// <summary>曲がった回数（同じ距離なら少ない方を選ぶ）</summary>
            public readonly int Turns;

            /// <summary>候補の中身を受け取る</summary>
            public RouteCandidate(List<Vector2Int> _cells, float _worstDistance, float _totalDistance, int _turns)
            {
                Cells = _cells;
                WorstDistance = _worstDistance;
                TotalDistance = _totalDistance;
                Turns = _turns;
            }
        }

        /// <summary>
        /// 先端から目標までの最短の道のうち一番良いもの。_through があれば、そのマスを通る道の中で一番良いものを返す。
        /// そのマスを通る最短の道が無ければ、通らない道の中で一番良いものを返す（先端から計算し直した道）
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_path"></param>
        /// <param name="_target"></param>
        /// <param name="_through"></param>
        public static RouteCandidate PlanBestRoute(MapData _mapData, PuzzlePath _path, Vector2Int _target, Vector2Int? _through, bool _goalOpen = false)
        {
            if (_through.HasValue)
            {
                List<RouteCandidate> through = planTop(_mapData, _path, _target, 1, _through, _goalOpen);
                if (through.Count > 0)
                {
                    return through[0];
                }
            }
            List<RouteCandidate> best = planTop(_mapData, _path, _target, 1, null, _goalOpen);
            return best.Count > 0 ? best[0] : null;
        }

        /// <summary>
        /// 最短の道の上位 _count 本。_through があれば、そのマスを通る道だけを対象にする
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_path"></param>
        /// <param name="_target"></param>
        /// <param name="_count"></param>
        /// <param name="_through"></param>
        private static List<RouteCandidate> planTop(MapData _mapData, PuzzlePath _path, Vector2Int _target, int _count, Vector2Int? _through, bool _goalOpen)
        {
            var result = new List<RouteCandidate>();
            if (_count <= 0 || !isRouteCell(_mapData, _path, _target, _goalOpen))
            {
                return result;
            }

            int[,] distance = distancesToTarget(_mapData, _path, _target, _goalOpen);
            Vector2Int head = _path.Head;
            if (distance[head.x, head.y] <= 0)
            {
                return result;
            }

            var search = new RouteSearch(_mapData, _path, _target, distance, _count, _through);
            search.Run();
            return search.Best;
        }

        /// <summary>
        /// 目標までの距離（道を作れるマスだけ通る。先端は通ってよい）。届かないマスは -1
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_path"></param>
        /// <param name="_target"></param>
        private static int[,] distancesToTarget(MapData _mapData, PuzzlePath _path, Vector2Int _target, bool _goalOpen)
        {
            int[,] distance = new int[_mapData.width, _mapData.height];
            for (int x = 0; x < _mapData.width; x++)
            {
                for (int y = 0; y < _mapData.height; y++)
                {
                    distance[x, y] = -1;
                }
            }

            Vector2Int head = _path.Head;
            var queue = new Queue<Vector2Int>();
            distance[_target.x, _target.y] = 0;
            queue.Enqueue(_target);
            while (queue.Count > 0)
            {
                Vector2Int cell = queue.Dequeue();
                // Goal は道の終わりなので、目標以外からは先へ広げない
                if (cell != _target && isGoalCell(_mapData, cell))
                {
                    continue;
                }
                foreach (Vector2Int direction in GridUtility.Directions4)
                {
                    Vector2Int next = cell + direction;
                    if (!_mapData.IsInside(next.x, next.y) || distance[next.x, next.y] >= 0)
                    {
                        continue;
                    }
                    if (next != head && !isRouteCell(_mapData, _path, next, _goalOpen))
                    {
                        continue;
                    }
                    distance[next.x, next.y] = distance[cell.x, cell.y] + 1;
                    queue.Enqueue(next);
                }
            }
            return distance;
        }

        /// <summary>直線に沿う最短の道を探す（上位だけ残す。一番離れたマスの距離で枝刈り）</summary>
        private sealed class RouteSearch
        {
            private const float Epsilon = 0.0001f;

            private readonly MapData mapData;
            private readonly Vector2Int head;
            private readonly Vector2Int target;
            private readonly int[,] distance;
            private readonly int count;
            private readonly float dirX;
            private readonly float dirY;
            private readonly float length;
            private readonly List<Vector2Int> stack = new List<Vector2Int>();
            private readonly bool hasMust;
            private readonly Vector2Int mustCell;

            /// <summary>上位の候補（良い順）</summary>
            public readonly List<RouteCandidate> Best = new List<RouteCandidate>();

            /// <summary>探す道を受け取る</summary>
            public RouteSearch(MapData _mapData, PuzzlePath _path, Vector2Int _target, int[,] _distance, int _count, Vector2Int? _through)
            {
                mapData = _mapData;
                head = _path.Head;
                target = _target;
                distance = _distance;
                count = _count;
                hasMust = _through.HasValue;
                mustCell = _through.HasValue ? _through.Value : Vector2Int.zero;
                dirX = _target.x - head.x;
                dirY = _target.y - head.y;
                length = (float)Math.Sqrt(dirX * dirX + dirY * dirY);
            }

            /// <summary>探索を始める</summary>
            public void Run()
            {
                visit(head, 0f, 0f, 0, Vector2Int.zero);
            }

            /// <summary>マスの、先端→目標の直線からの距離</summary>
            private float distanceFromLine(Vector2Int _cell)
            {
                float px = _cell.x - head.x;
                float py = _cell.y - head.y;
                return (float)Math.Abs(dirX * py - dirY * px) / length;
            }

            /// <summary>先端からたどる（距離が1つずつ減る向きだけ。最短になる）</summary>
            private void visit(Vector2Int _cell, float _worst, float _total, int _turns, Vector2Int _lastDirection)
            {
                if (_cell == target)
                {
                    if (!hasMust || stack.Contains(mustCell))
                    {
                        addCandidate(new RouteCandidate(new List<Vector2Int>(stack), _worst, _total, _turns));
                    }
                    return;
                }

                foreach (Vector2Int direction in GridUtility.Directions4)
                {
                    Vector2Int next = _cell + direction;
                    if (!mapData.IsInside(next.x, next.y) || distance[next.x, next.y] != distance[_cell.x, _cell.y] - 1)
                    {
                        continue;
                    }
                    // Goal は道の終わり。目標でなければ通り抜けない
                    if (next != target && isGoalCell(mapData, next))
                    {
                        continue;
                    }

                    float d = distanceFromLine(next);
                    float worst = Math.Max(_worst, d);
                    // 一番離れたマスは増える一方なので、上位に入らないと分かったら止める
                    if (Best.Count >= count && worst > Best[count - 1].WorstDistance + Epsilon)
                    {
                        continue;
                    }

                    // 先端から最初の一歩は曲がりではない
                    int turns = _turns + (_lastDirection != Vector2Int.zero && direction != _lastDirection ? 1 : 0);
                    stack.Add(next);
                    visit(next, worst, _total + d, turns, direction);
                    stack.RemoveAt(stack.Count - 1);
                }
            }

            /// <summary>候補を良い順に入れて、上位 count 本だけ残す</summary>
            private void addCandidate(RouteCandidate _candidate)
            {
                int index = Best.Count;
                while (index > 0 && isBetter(_candidate, Best[index - 1]))
                {
                    index--;
                }
                Best.Insert(index, _candidate);
                if (Best.Count > count)
                {
                    Best.RemoveAt(Best.Count - 1);
                }
            }

            /// <summary>_a が _b より良いか（一番離れた距離 → 合計 → 曲がりの回数の順に小さい方）</summary>
            private static bool isBetter(RouteCandidate _a, RouteCandidate _b)
            {
                if (Math.Abs(_a.WorstDistance - _b.WorstDistance) > Epsilon)
                {
                    return _a.WorstDistance < _b.WorstDistance;
                }
                if (Math.Abs(_a.TotalDistance - _b.TotalDistance) > Epsilon)
                {
                    return _a.TotalDistance < _b.TotalDistance;
                }
                return _a.Turns < _b.Turns;
            }
        }

        /// <summary>盤面内で、歩行可能かつ既存の経路上ではないマスか</summary>
        private static bool isAvailableWalkable(MapData _mapData, PuzzlePath _path, Vector2Int _cell)
        {
            return _mapData.IsInside(_cell.x, _cell.y)
                && isPlannableCell(_mapData, _path, _cell)
                && _path.IndexOf(_cell) < 0;
        }

        /// <summary>
        /// 道を作れるマスか。_goalOpen なら Goal は今の経路の数に関係なく候補にする（入れるかは TrimRoute で数える）
        /// </summary>
        private static bool isRouteCell(MapData _mapData, PuzzlePath _path, Vector2Int _cell, bool _goalOpen)
        {
            if (_goalOpen && isGoalCell(_mapData, _cell))
            {
                return _mapData.IsInside(_cell.x, _cell.y) && _path.IndexOf(_cell) < 0;
            }
            return isAvailableWalkable(_mapData, _path, _cell);
        }

        /// <summary>
        /// 道を作る時に通れるマスか。Goal は、今の経路で入れる時（CanEnterGoal）だけ通れる
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_path"></param>
        /// <param name="_cell"></param>
        private static bool isPlannableCell(MapData _mapData, PuzzlePath _path, Vector2Int _cell)
        {
            eBlockType type = _mapData.GetBlockType(_cell.x, _cell.y);
            return BlockTypeUtility.IsWalkable(type) || (type == eBlockType.Goal && _path.CanEnterGoal);
        }

        /// <summary>
        /// Goal は道の終わり。そこから先へは道を伸ばさない
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_cell"></param>
        private static bool isGoalCell(MapData _mapData, Vector2Int _cell)
        {
            return _mapData.GetBlockType(_cell.x, _cell.y) == eBlockType.Goal;
        }

        /// <summary>
        /// 手前で止まった理由（閉じた扉・こわれる橋・その他）
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_path"></param>
        /// <param name="_cell"></param>
        private static eStopReason blockingReason(MapData _mapData, PuzzlePath _path, Vector2Int _cell, Vector2Int _entry, Vector2Int _exit)
        {
            // checkStep と同じ順番で、入れない理由を返す
            if (!isPlannableCell(_mapData, _path, _cell))
            {
                return eStopReason.Other;
            }
            IReadOnlyList<eBlockSubType> subTypes = _mapData.GetBlockSubTypes(_cell.x, _cell.y);
            eBlockSubType route = GimmickUtility.GetRoute(subTypes);
            if (route != eBlockSubType.None && !GimmickUtility.IsAllowed(route, _entry, _exit))
            {
                return eStopReason.OneWay;
            }
            foreach (eBlockSubType subType in subTypes)
            {
                if (GimmickUtility.IsGate(subType) && !_path.IsGateOpenAt(_cell))
                {
                    return eStopReason.Gate;
                }
                if (subType == eBlockSubType.Crumble)
                {
                    return eStopReason.Crumble;
                }
            }
            return eStopReason.Other;
        }

        /// <summary>
        /// 一度止まるマスの理由（カギ・スイッチ・ワープの入口）
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_cell"></param>
        private static eStopReason stopReasonAt(MapData _mapData, Vector2Int _cell)
        {
            foreach (eBlockSubType subType in _mapData.GetBlockSubTypes(_cell.x, _cell.y))
            {
                if (GimmickUtility.IsWarpIn(subType))
                {
                    return eStopReason.Warp;
                }
                if (GimmickUtility.IsKey(subType) || GimmickUtility.IsSwitch(subType))
                {
                    return eStopReason.Key;
                }
            }
            return eStopReason.None;
        }

        /// <summary>
        /// 道の1マスを判定する（_entry は入る向き、_exit は出る向き。最後のマスは zero）
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_path"></param>
        /// <param name="_cell"></param>
        /// <param name="_entry"></param>
        /// <param name="_exit"></param>
        private static eStep checkStep(MapData _mapData, PuzzlePath _path, Vector2Int _cell, Vector2Int _entry, Vector2Int _exit)
        {
            if (!isPlannableCell(_mapData, _path, _cell) || _path.IndexOf(_cell) >= 0)
            {
                return eStep.Before;
            }

            IReadOnlyList<eBlockSubType> subTypes = _mapData.GetBlockSubTypes(_cell.x, _cell.y);
            eBlockSubType route = GimmickUtility.GetRoute(subTypes);
            if (route != eBlockSubType.None && !GimmickUtility.IsAllowed(route, _entry, _exit))
            {
                return eStep.Before;
            }

            eStep step = eStep.Pass;
            for (int i = 0; i < subTypes.Count; i++)
            {
                eBlockSubType subType = subTypes[i];
                if (GimmickUtility.IsGate(subType) && !_path.IsGateOpenAt(_cell))
                {
                    return eStep.Before;
                }
                if (subType == eBlockSubType.Crumble)
                {
                    return eStep.Before;
                }
                if (GimmickUtility.IsKey(subType) || GimmickUtility.IsSwitch(subType) || GimmickUtility.IsWarpIn(subType))
                {
                    step = eStep.Stop;
                }
            }
            return step;
        }
    }
}
