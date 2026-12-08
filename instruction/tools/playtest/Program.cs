using System;
using System.Collections.Generic;
using System.IO;
using mumu;
using UnityEngine;

// 現在のマップ CSV（client の Resources/MapData）を全部読み、検証と「設計の経路をたどってクリアできるか」を確認する
public static class Program
{
    public static int Main(string[] _args)
    {
        if (_args.Length > 0 && _args[0] == "curve")
        {
            printCurve();
            return 0;
        }
        if (_args.Length > 0 && _args[0] == "tutorial")
        {
            printTutorial();
            return 0;
        }
        if (_args.Length > 0 && _args[0] == "bonus")
        {
            printBonus();
            return 0;
        }
        if (_args.Length > 0 && _args[0] == "obstruct")
        {
            printObstruct();
            return 0;
        }

        string root = _args.Length > 0 ? _args[0] : @"D:\test2\testshader2\client\Assets\mumu\Resources\MapData";
        List<MapInfo> list = MapCsv.ParseList(File.ReadAllText(Path.Combine(root, "map_list.csv")));

        int total = 0, parseFail = 0, validateFail = 0, playFail = 0, pass = 0;
        var failLines = new List<string>();
        foreach (MapInfo info in list)
        {
            total++;
            string file = Path.Combine(root, "maps", $"map_{info.Id:000000}.csv");
            MapData map;
            try
            {
                map = MapCsv.ParseMap(info, File.ReadAllText(file));
            }
            catch (Exception e)
            {
                parseFail++;
                failLines.Add($"map {info.Id} ({info.Name}): parse error: {e.Message}");
                continue;
            }

            string validateError = null;
            if (!map.ValidatePath(out validateError))
            {
                validateFail++;
                failLines.Add($"map {info.Id} ({info.Name}): validate: {validateError}");
                continue;
            }

            string playError = checkPlay(map);
            if (playError != null)
            {
                playFail++;
                failLines.Add($"map {info.Id} ({info.Name}): play: {playError}");
                continue;
            }
            pass++;
        }

        foreach (string line in failLines)
        {
            Console.WriteLine(line);
        }
        Console.WriteLine($"maps: {total}  pass: {pass}  parse fail: {parseFail}  validate fail: {validateFail}  play fail: {playFail}");
        return pass == total ? 0 : 1;
    }

    /// <summary>難易度ごとの生成結果の平均（全形 x seed 1〜3）を出す</summary>
    private static void printCurve()
    {
        int[] levels = { 1, 5, 10, 15, 20, 25, 30, 40, 50 };
        Console.WriteLine("lv  size   moveable  path%  obstruct%  free%  path_short%  play_ok");
        foreach (int lv in levels)
        {
            double pathSum = 0, obSum = 0, freeSum = 0, moveSum = 0;
            int n = 0, shortCount = 0, okCount = 0, sizeW = 0, sizeH = 0, straightMax = 0;
            double straightSum = 0;
            foreach (eMapPattern pattern in Enum.GetValues(typeof(eMapPattern)))
            {
                for (int seed = 1; seed <= 3; seed++)
                {
                    var map = new MapData();
                    MapGenerator.Result r = MapGenerator.Generate(map, lv, pattern, seed, false);
                    n++;
                    sizeW = r.Width;
                    sizeH = r.Height;
                    if (r.Moveable == 0)
                    {
                        continue;
                    }
                    pathSum += (double)r.Waypoints / r.Moveable;
                    obSum += (double)r.Obstructs / r.Moveable;
                    freeSum += (double)r.Free / r.Moveable;
                    moveSum += r.Moveable;
                    double target = MapGenerator.GetWaypointRate(lv);
                    if (r.Waypoints / (double)r.Moveable < target - 0.02)
                    {
                        shortCount++;
                    }
                    if (checkPlay(map) == null)
                    {
                        okCount++;
                    }
                    int run = longestStraight(map);
                    straightSum += run;
                    if (run > straightMax)
                    {
                        straightMax = run;
                    }
                }
            }
            Console.WriteLine($"{lv,2}  {sizeW}x{sizeH,-4} {moveSum / n,8:0}  {pathSum / n,5:P0}  {obSum / n,8:P0}  {freeSum / n,5:P0}  {shortCount * 100.0 / n,10:0}%  {okCount}/{n}  straight avg {straightSum / n:0.0} max {straightMax}");
        }
    }

    /// <summary>通れないブロックの割合の指定（null と 0.10 / 0.40）で、置いた数の割合を比べる</summary>
    private static void printObstruct()
    {
        Console.WriteLine("rate_arg  avg_obstruct_ratio  (moveable = Obstructs / Moveable, lv20, 10 seeds)");
        foreach (float? rate in new float?[] { null, 0.10f, 0.40f })
        {
            double sum = 0;
            int n = 0;
            for (int seed = 1; seed <= 10; seed++)
            {
                var map = new MapData();
                MapGenerator.Result r = MapGenerator.Generate(map, 20, eMapPattern.Square, seed, false, default(GimmickSettings), 0, null, rate);
                if (r.Moveable > 0)
                {
                    sum += r.Obstructs / (double)r.Moveable;
                    n++;
                }
            }
            Console.WriteLine($"{(rate.HasValue ? rate.Value.ToString("0.00") : "auto"),8}  {sum / n:0.000}");
        }
    }

    /// <summary>ボーナス（10×10）を難易度ごとに作って、成功数とクリアを出す</summary>
    private static void printBonus()
    {
        Console.WriteLine("lv  success  play_fail  (10x10, all gimmicks)");
        var all = new GimmickSettings { Arrow = true, Turn = true, Straight = true, Key = true, Warp = true, Crumble = true };
        foreach (int lv in new[] { 1, 10, 20, 30, 40, 50 })
        {
            int ok = 0, playFail = 0;
            for (int seed = 1; seed <= 10; seed++)
            {
                var map = new MapData();
                MapGenerator.Result r = MapGenerator.Generate(map, lv, eMapPattern.Square, seed, false, all, 10);
                if (!r.IsSuccess)
                {
                    continue;
                }
                ok++;
                if (checkPlay(map) != null)
                {
                    playFail++;
                }
            }
            Console.WriteLine($"{lv,2}  {ok,4}/10  {playFail,9}");
        }
    }

    /// <summary>チュートリアルのマップを、ギミックごとに作って成功数・ギミックの数・クリアを出す</summary>
    private static void printTutorial()
    {
        string[] items = { "None", "ArrowUp", "KeyRed", "WarpInRed", "ArrowDown", "KeyBlue", "WarpInBlue", "Turn", "ArrowLeft", "KeyYellow", "WarpInYellow", "Straight", "ArrowRight", "Crumble" };
        const int seeds = 30;
        Console.WriteLine("item            success  wrong_count  play_fail");
        foreach (string name in items)
        {
            var item = (eBlockSubType)Enum.Parse(typeof(eBlockSubType), name);
            int success = 0, wrongCount = 0, playFail = 0;
            int expected = name == "None" ? 0 : (name.StartsWith("Key") || name.StartsWith("WarpIn") ? 2 : 1);
            for (int seed = 1; seed <= seeds; seed++)
            {
                var map = new MapData();
                MapGenerator.Result r = MapTutorial.Generate(map, 1, item, seed);
                if (!r.IsSuccess)
                {
                    continue;
                }
                success++;

                int count = 0;
                for (int x = 0; x < map.width; x++)
                {
                    for (int y = 0; y < map.height; y++)
                    {
                        foreach (eBlockSubType sub in map.GetBlockSubTypes(x, y))
                        {
                            if (sub != eBlockSubType.None)
                            {
                                count++;
                            }
                        }
                    }
                }
                if (count != expected)
                {
                    wrongCount++;
                }
                if (checkPlay(map) != null)
                {
                    playFail++;
                }
            }
            Console.WriteLine($"{name,-16}{success,4}/{seeds}  {wrongCount,11}  {playFail,9}");
        }
    }

    /// <summary>経路の中で、同じ向きに一直線に並ぶ最長のマス数（Start から Goal まで）</summary>
    private static int longestStraight(MapData _map)
    {
        if (!_map.TryFindBlock(eBlockType.Start, out Vector2Int start) || !_map.TryFindBlock(eBlockType.Goal, out Vector2Int goal))
        {
            return 0;
        }
        var cells = new List<Vector2Int> { start };
        cells.AddRange(_map.GetWaypointPositions(out _));
        cells.Add(goal);

        int best = 1, run = 1;
        Vector2Int lastStep = Vector2Int.zero;
        for (int i = 1; i < cells.Count; i++)
        {
            Vector2Int step = cells[i] - cells[i - 1];
            if (step == lastStep)
            {
                run++;
            }
            else
            {
                run = 2;
            }
            lastStep = step;
            if (run > best)
            {
                best = run;
            }
        }
        return best;
    }

    /// <summary>設計の経路（waypoint 順）を進んで Goal でクリアできるか。失敗なら理由を返す</summary>
    private static string checkPlay(MapData _map)
    {
        if (!_map.TryFindBlock(eBlockType.Goal, out Vector2Int goal))
        {
            return "no Goal";
        }

        var path = new PuzzlePath(_map);
        Vector2Int[] waypoints = _map.GetWaypointPositions(out _);
        foreach (Vector2Int w in waypoints)
        {
            if (w == path.Head)
            {
                continue;
            }
            eMoveResult result = path.MoveTo(w);
            if (result != eMoveResult.Added)
            {
                return $"waypoint {w.x},{w.y} gave {result} (head {path.Head.x},{path.Head.y})";
            }
        }

        if (path.MoveTo(goal) != eMoveResult.Cleared)
        {
            return $"Goal not cleared (head {path.Head.x},{path.Head.y}, moves {path.MoveCount}, required {path.RequiredMoveCount})";
        }
        return null;
    }
}
