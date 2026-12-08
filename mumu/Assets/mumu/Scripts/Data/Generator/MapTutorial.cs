using System.Collections.Generic;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// チュートリアルのマップ（一本道。分かれ道と、ほかの土地は無い。ギミックは 1 つだけ）
    /// </summary>
    public static class MapTutorial
    {
        /// <summary>マップの横のマス数</summary>
        public const int Width = 5;
        /// <summary>マップの縦のマス数</summary>
        public const int Height = 7;
        /// <summary>経路のマス数（Start と Goal を含む）の最小</summary>
        public const int MinLength = 8;
        /// <summary>経路のマス数（Start と Goal を含む）の最大</summary>
        public const int MaxLength = 12;
        /// <summary>作り直す回数</summary>
        private const int MaxAttempts = 300;
        /// <summary>上下左右</summary>
        private static readonly Vector2Int[] directions = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        /// <summary>
        /// 一本道を作り、指定したギミックを 1 つだけ置く（同じ種類の中身は seed で決まる）
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_difficulty"></param>
        /// <param name="_item"></param>
        /// <param name="_seed"></param>
        public static MapGenerator.Result Generate(MapData _mapData, int _difficulty, eBlockSubType _item, int _seed)
        {
            var random = new System.Random(_seed);
            var placer = new GimmickPlacer();
            var result = new MapGenerator.Result { Width = Width, Height = Height };
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                List<Vector2Int> route = walk(random, MinLength + random.Next(MaxLength - MinLength + 1));
                if (route == null)
                {
                    continue;
                }

                write(_mapData, route, _difficulty);
                if (!placer.PlaceTutorial(_mapData, _item, random))
                {
                    continue;
                }
                if (!_mapData.ValidatePath(out string error))
                {
                    continue;
                }

                result.Moveable = route.Count;
                result.Waypoints = route.Count - 2;
                result.IsSuccess = true;
                return result;
            }
            return result;
        }

        /// <summary>
        /// 他のマスとつながらない一本道を、ランダムに歩いて作る（失敗なら null）
        /// </summary>
        /// <param name="_random"></param>
        /// <param name="_length"></param>
        private static List<Vector2Int> walk(System.Random _random, int _length)
        {
            var route = new List<Vector2Int> { new Vector2Int(_random.Next(Width), _random.Next(Height)) };
            while (route.Count < _length)
            {
                Vector2Int current = route[route.Count - 1];
                Vector2Int? next = null;
                foreach (Vector2Int direction in shuffled(directions, _random))
                {
                    Vector2Int candidate = current + direction;
                    if (isFreeCell(candidate, route))
                    {
                        next = candidate;
                        break;
                    }
                }
                if (!next.HasValue)
                {
                    return null;
                }
                route.Add(next.Value);
            }

            // Start と Goal は、マス 3 つ以上離す
            Vector2Int start = route[0];
            Vector2Int goal = route[route.Count - 1];
            int distance = Mathf.Abs(start.x - goal.x) + Mathf.Abs(start.y - goal.y);
            return distance >= MapGenerator.MinStartGoalDistance ? route : null;
        }

        /// <summary>
        /// 経路に入れるマスか（盤面の中で、まだ使っていない。途中のマス以外とは隣り合わない）
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_route"></param>
        private static bool isFreeCell(Vector2Int _cell, List<Vector2Int> _route)
        {
            if (_cell.x < 0 || _cell.x >= Width || _cell.y < 0 || _cell.y >= Height || _route.Contains(_cell))
            {
                return false;
            }
            for (int i = 0; i < _route.Count - 1; i++)
            {
                if (MapData.IsAdjacent(_cell, _route[i]))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 配列をランダムに並べ替えた写し
        /// </summary>
        /// <param name="_source"></param>
        /// <param name="_random"></param>
        private static Vector2Int[] shuffled(Vector2Int[] _source, System.Random _random)
        {
            var result = (Vector2Int[])_source.Clone();
            for (int i = result.Length - 1; i > 0; i--)
            {
                int j = _random.Next(i + 1);
                (result[i], result[j]) = (result[j], result[i]);
            }
            return result;
        }

        /// <summary>
        /// 経路を MapData に書く（残りは空きマス）
        /// </summary>
        /// <param name="_mapData"></param>
        /// <param name="_route"></param>
        /// <param name="_difficulty"></param>
        private static void write(MapData _mapData, List<Vector2Int> _route, int _difficulty)
        {
            _mapData.Initialize(Width, Height);
            _mapData.difficulty = Mathf.Clamp(_difficulty, MapGenerator.MinDifficulty, MapGenerator.MaxDifficulty);
            foreach (Vector2Int cell in _route)
            {
                _mapData.SetBlockType(cell.x, cell.y, eBlockType.Walkable);
            }

            Vector2Int start = _route[0];
            Vector2Int goal = _route[_route.Count - 1];
            _mapData.SetBlockType(start.x, start.y, eBlockType.Start);
            _mapData.SetBlockType(goal.x, goal.y, eBlockType.Goal);
            for (int i = 1; i < _route.Count - 1; i++)
            {
                _mapData.SetWaypointIndex(_route[i].x, _route[i].y, i - 1);
            }
        }
    }
}
