using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// 1 マスの生成設定（mapgen_stage_setting.csv の 1 行）
    /// </summary>
    public class StageSetting
    {
        /// <summary>マップ ID</summary>
        public int Id;
        /// <summary>難易度（1〜50）</summary>
        public int Difficulty = 1;
        /// <summary>形（Random か eMapPattern の名前）</summary>
        public string Pattern = RandomPattern;
        /// <summary>テーマ ID</summary>
        public int ThemeId = 1;
        /// <summary>チュートリアルか（ギミックは 1 つだけ）</summary>
        public bool IsTutorial;
        /// <summary>ボーナスステージか（10×10 の正方形）</summary>
        public bool IsBonus;
        /// <summary>使うギミック（UnlockOrder の名前。通常のマスは最大 5、チュートリアルは 1）</summary>
        public List<string> Gimmicks = new List<string>();
        /// <summary>通れないブロックの割合（%。初期値は難易度のグラフ）</summary>
        public int ObstructPercent;
        /// <summary>Goal 解放の割合（%。初期値はテーマの中の順番のグラフ、ボーナスは 1%）</summary>
        public int GoalPercent;

        /// <summary>形をランダムにする時の名前</summary>
        public const string RandomPattern = "Random";
    }

    /// <summary>
    /// マップの一括生成・テストの共通処理（一覧・設定・ファイル）
    /// </summary>
    public static class MapBatchUtility
    {
        /// <summary>追加・削除の単位（マス数）</summary>
        public const int RangeSize = 10;
        /// <summary>通常のマスで使うギミックの最大数</summary>
        public const int MaxNormalGimmicks = 5;
        /// <summary>チュートリアルで使うギミックの数</summary>
        public const int MaxTutorialGimmicks = 1;
        /// <summary>テーマ ID の最大（テーマは 1〜33）</summary>
        public const int MaxThemeId = 33;
        /// <summary>ボーナスステージの一辺のマス数</summary>
        public const int BonusSize = 10;
        /// <summary>生成設定の CSV（エディタ用。Resources に入らない）</summary>
        public const string StageSettingAssetPath = "Assets/mumu/EditorData/mapgen_stage_setting.csv";

        /// <summary>旧ルールで、新しいギミックを覚えるマス（1 番目は 11、以後 10 マスごと）</summary>
        private const int firstUnlockStage = 11;
        /// <summary>旧ルールの、ギミックを覚える順（チュートリアルで 1 つずつ教える）</summary>
        public static readonly string[] UnlockOrder =
        {
            "ArrowUp", "KeyRed", "WarpInRed", "ArrowDown", "KeyBlue", "WarpInBlue", "Turn",
            "ArrowLeft", "KeyYellow", "WarpInYellow", "Straight", "ArrowRight", "Crumble",
        };

        /// <summary>陸のテーマで使う形（旧マップ生成の LandPatterns）</summary>
        private static readonly eMapPattern[] landPatterns =
        {
            eMapPattern.Square, eMapPattern.WideRect, eMapPattern.TallRect, eMapPattern.Circle, eMapPattern.Oval, eMapPattern.Hexagon,
            eMapPattern.Diamond, eMapPattern.Cross, eMapPattern.Donut, eMapPattern.LShape, eMapPattern.UShape, eMapPattern.River, eMapPattern.Lake,
        };
        /// <summary>水のテーマで使う形（旧マップ生成の WaterPatterns）</summary>
        private static readonly eMapPattern[] waterPatterns =
        {
            eMapPattern.River, eMapPattern.Lake, eMapPattern.Coast, eMapPattern.Ponds, eMapPattern.Circle, eMapPattern.Donut,
        };
        /// <summary>水のテーマ ID（旧マップ生成の WaterThemes）</summary>
        private static readonly HashSet<int> waterThemes = new HashSet<int> { 2, 11, 12, 13 };
        /// <summary>くじ箱を混ぜる seed（旧マップ生成と同じ値）</summary>
        private const int patternSeed = 20261120;

        /// <summary>テーマ ID の既定（10 マスごとに 1〜14 を繰り返す）</summary>
        private const int themeCycle = 14;

        /// <summary>プロジェクトのフォルダ（Assets の 1 つ上）</summary>
        private static string projectRoot => Directory.GetParent(Application.dataPath).FullName;

        /// <summary>
        /// マップ一覧を読む
        /// </summary>
        public static List<MapInfo> LoadList()
        {
            return MapCsv.ParseList(File.ReadAllText(toAbsolute(MapCsv.GetListAssetPath()), MapCsv.FileEncoding));
        }

        /// <summary>
        /// マップ一覧を書き出す
        /// </summary>
        /// <param name="_list"></param>
        public static void SaveList(List<MapInfo> _list)
        {
            File.WriteAllText(toAbsolute(MapCsv.GetListAssetPath()), MapCsv.WriteList(_list), MapCsv.FileEncoding);
            AssetDatabase.Refresh();
        }

        /// <summary>
        /// 一覧の最後に空のマスを足す（マップの CSV も作る。中身は生成まで無い）
        /// </summary>
        /// <param name="_list"></param>
        /// <param name="_count"></param>
        public static void AppendStages(List<MapInfo> _list, int _count)
        {
            int first = _list.Count + 1;
            for (int i = 0; i < _count; i++)
            {
                int id = first + i;
                _list.Add(new MapInfo
                {
                    Id = id,
                    Name = $"ステージ {id}",
                    ThemeId = GetDefaultThemeId(id),
                    Width = 0,
                    Height = 0,
                    Difficulty = 1,
                    IsBonus = id % RangeSize == 0,
                    GoalPercent = CreateDefault(id).GoalPercent,
                });
                CreateEmptyMapFile(id);
            }
        }

        /// <summary>
        /// マップの CSV のパス（プロジェクトからの絶対パス）
        /// </summary>
        /// <param name="_id"></param>
        public static string GetMapPath(int _id)
        {
            return toAbsolute(MapCsv.GetMapAssetPath(_id));
        }

        /// <summary>
        /// 番号に合わせた既定のテーマ（10 マスごとに 1〜14 を繰り返す）
        /// </summary>
        /// <param name="_id"></param>
        public static int GetDefaultThemeId(int _id)
        {
            return ((_id - 1) / RangeSize) % themeCycle + 1;
        }

        /// <summary>
        /// 空のマップ（生成するまでの中身が無い CSV）を作る
        /// </summary>
        /// <param name="_id"></param>
        public static void CreateEmptyMapFile(int _id)
        {
            string path = GetMapPath(_id);
            if (!File.Exists(path))
            {
                File.WriteAllText(path, string.Empty, MapCsv.FileEncoding);
            }
        }

        /// <summary>
        /// マップの CSV と meta を消す
        /// </summary>
        /// <param name="_id"></param>
        public static void DeleteMapFiles(int _id)
        {
            string path = GetMapPath(_id);
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            if (File.Exists(path + ".meta"))
            {
                File.Delete(path + ".meta");
            }
        }

        /// <summary>
        /// 初期値（難易度は 1〜100 でなめらかに 1→40、101 以降は 40〜48 を 2 ずつ上げて繰り返す。9 番目は前のマス + 2。チュートリアルは 1, 11, 21…。ボーナスはギミックなし。通常のマスは覚えた中の新しい順に最大 5 つ）
        /// </summary>
        /// <param name="_id"></param>
        public static StageSetting CreateDefault(int _id)
        {
            var setting = new StageSetting
            {
                Id = _id,
                Difficulty = defaultDifficulty(_id),
                Pattern = StageSetting.RandomPattern,
                ThemeId = GetDefaultThemeId(_id),
                IsBonus = _id % RangeSize == 0,
            };
            setting.ObstructPercent = toPercent(MapGenerator.GetObstructRate(setting.Difficulty));
            // ボーナスは実行時と同じ 1%、それ以外はテーマの中の順番で 80〜95%
            setting.GoalPercent = setting.IsBonus
                ? toPercent(PuzzlePath.BonusGoalUnlockRate)
                : toPercent(MapGenerator.GetGoalUnlockRate((_id - 1) % MapGenerator.StepsPerBlock));

            // 11 から 10 マスごとに 1 つずつ覚える（その番号が教えるチュートリアル）
            int unlockIndex = _id >= firstUnlockStage ? (_id - firstUnlockStage) / RangeSize : -1;
            bool isNewUnlock = unlockIndex >= 0 && (_id - firstUnlockStage) % RangeSize == 0 && unlockIndex < UnlockOrder.Length;
            setting.IsTutorial = _id == 1 || isNewUnlock;
            if (isNewUnlock)
            {
                setting.Gimmicks.Add(UnlockOrder[unlockIndex]);
            }
            else if (!setting.IsTutorial)
            {
                // 今まで覚えたものの、新しい順に最大 5 つ
                int learned = _id < firstUnlockStage + 1 ? 0 : Math.Min(UnlockOrder.Length, (_id - firstUnlockStage - 1) / RangeSize + 1);
                setting.Gimmicks.AddRange(UnlockOrder.Take(learned).Skip(Math.Max(0, learned - MaxNormalGimmicks)));
            }
            // ボーナスは 10×10 で、ギミックは付けない（宝箱は生成時に通れるマス全部へ置く）
            if (setting.IsBonus)
            {
                setting.Gimmicks.Clear();
            }
            return setting;
        }

        /// <summary>1〜100 の難易度を 1→40 に上げる最後の番号</summary>
        private const int rampLastStage = 100;
        /// <summary>101 以降の難易度の基準の最小値（40 から 2 ずつ）</summary>
        private const int cycleBaseMin = 40;
        /// <summary>101 以降の基準の上がり幅（ブロックごと）</summary>
        private const int cycleStep = 2;
        /// <summary>101 以降の基準の段数（40, 42, 44, 46, 48 の後に 40 へ戻る）</summary>
        private const int cycleCount = 5;
        /// <summary>難易度の上限</summary>
        private const int maxDifficulty = 50;

        /// <summary>
        /// 初期の難易度（9 番目のマスは前のマス + 2、上限 50）
        /// </summary>
        /// <param name="_id"></param>
        private static int defaultDifficulty(int _id)
        {
            if (_id % RangeSize == RangeSize - 1)
            {
                return Mathf.Min(maxDifficulty, normalDifficulty(_id - 1) + 2);
            }
            return normalDifficulty(_id);
        }

        /// <summary>
        /// 普通のマスの難易度（1〜100 は 1→40 のなめらかな曲線（はじめに速く上がる）。101 以降はブロックごとに基準を上げて、40〜48 を繰り返す）
        /// </summary>
        /// <param name="_id"></param>
        private static int normalDifficulty(int _id)
        {
            if (_id <= rampLastStage)
            {
                double t = (_id - 1) / (double)(rampLastStage - 1);
                double eased = 1.0 - (1.0 - t) * (1.0 - t);
                return Mathf.Clamp((int)Math.Round(1.0 + (cycleBaseMin - 1) * eased, MidpointRounding.AwayFromZero), MapGenerator.MinDifficulty, maxDifficulty);
            }
            int block = (_id - rampLastStage - 1) / RangeSize;
            return cycleBaseMin + cycleStep * (block % cycleCount);
        }

        /// <summary>
        /// 生成設定を読む（行が無い番号は初期値を入れる）
        /// </summary>
        /// <param name="_list"></param>
        public static Dictionary<int, StageSetting> LoadStageSettings(List<MapInfo> _list)
        {
            var result = new Dictionary<int, StageSetting>();
            string path = toAbsolute(StageSettingAssetPath);
            if (File.Exists(path))
            {
                string[] lines = File.ReadAllLines(path, MapCsv.FileEncoding);
                for (int i = 1; i < lines.Length; i++)
                {
                    string[] cells = lines[i].Split(',');
                    if (cells.Length < 7 || !int.TryParse(cells[0], out int id))
                    {
                        continue;
                    }
                    result[id] = new StageSetting
                    {
                        Id = id,
                        Difficulty = parseInt(cells[1], 1),
                        Pattern = cells[2],
                        ThemeId = Mathf.Clamp(parseInt(cells[3], 1), 1, MaxThemeId),
                        IsTutorial = bool.TryParse(cells[4], out bool tutorial) && tutorial,
                        IsBonus = bool.TryParse(cells[5], out bool bonus) && bonus,
                        Gimmicks = cells[6].Split(';').Where(item => item.Length > 0).ToList(),
                        // 列が無い・0 の古い行は、下で初期値（グラフの値）を入れる
                        ObstructPercent = parseInt(cells.Length > 7 ? cells[7] : string.Empty, 0),
                        GoalPercent = parseInt(cells.Length > 8 ? cells[8] : string.Empty, 0),
                    };
                    fillPercentDefaults(result[id]);
                }
            }

            foreach (MapInfo info in _list)
            {
                if (!result.ContainsKey(info.Id))
                {
                    result[info.Id] = CreateDefault(info.Id);
                }
            }
            return result;
        }

        /// <summary>
        /// 生成設定を CSV に書く（一覧にある番号だけ、番号順）
        /// </summary>
        /// <param name="_settings"></param>
        /// <param name="_list"></param>
        public static void SaveStageSettings(Dictionary<int, StageSetting> _settings, List<MapInfo> _list)
        {
            string path = toAbsolute(StageSettingAssetPath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var lines = new List<string> { "id,difficulty,pattern,theme_id,tutorial,bonus,gimmicks,obstruct_percent,goal_percent" };
            foreach (MapInfo info in _list)
            {
                if (_settings.TryGetValue(info.Id, out StageSetting s))
                {
                    lines.Add($"{s.Id},{s.Difficulty},{s.Pattern},{s.ThemeId},{s.IsTutorial},{s.IsBonus},{string.Join(";", s.Gimmicks)},{s.ObstructPercent},{s.GoalPercent}");
                }
            }
            File.WriteAllLines(path, lines, MapCsv.FileEncoding);
            AssetDatabase.Refresh();
        }

        /// <summary>
        /// 生成設定を、ギミックの組（GimmickSettings）に直す
        /// </summary>
        /// <param name="_setting"></param>
        public static GimmickSettings ToGimmickSettings(StageSetting _setting)
        {
            var result = new GimmickSettings();
            foreach (string item in _setting.Gimmicks)
            {
                switch (groupOf(item))
                {
                    case "Arrow": result.Arrow = true; break;
                    case "Turn": result.Turn = true; break;
                    case "Straight": result.Straight = true; break;
                    case "Key": result.Key = true; break;
                    case "Warp": result.Warp = true; break;
                    case "Crumble": result.Crumble = true; break;
                }
            }
            return result;
        }

        /// <summary>
        /// チュートリアルで使うギミック（無ければ None）
        /// </summary>
        /// <param name="_setting"></param>
        public static eBlockSubType ToTutorialItem(StageSetting _setting)
        {
            if (!_setting.IsTutorial || _setting.Gimmicks.Count == 0)
            {
                return eBlockSubType.None;
            }
            return Enum.TryParse(_setting.Gimmicks[0], out eBlockSubType item) ? item : eBlockSubType.None;
        }

        /// <summary>
        /// 通れないブロックの割合（%を小数にする）
        /// </summary>
        /// <param name="_setting"></param>
        public static float ToObstructRate(StageSetting _setting)
        {
            return _setting.ObstructPercent / 100f;
        }

        /// <summary>
        /// 0 のままの %（古い CSV）を、グラフの初期値にする
        /// </summary>
        /// <param name="_setting"></param>
        private static void fillPercentDefaults(StageSetting _setting)
        {
            StageSetting def = CreateDefault(_setting.Id);
            if (_setting.ObstructPercent <= 0)
            {
                _setting.ObstructPercent = def.ObstructPercent;
            }
            if (_setting.GoalPercent <= 0)
            {
                _setting.GoalPercent = def.GoalPercent;
            }
        }

        /// <summary>
        /// 0〜1 の割合を % の整数にする（1〜100 に収める）
        /// </summary>
        /// <param name="_rate"></param>
        private static int toPercent(float _rate)
        {
            return Mathf.Clamp(Mathf.RoundToInt(_rate * 100f), 1, 100);
        }

        /// <summary>
        /// Random の形を、旧マップ生成のくじ箱の規則で番号ごとに決める（テーマの水・陸の形から、全部一回ずつ使い切ってから混ぜ直す。通常のマスは直前と同じ形を続けない）。
        /// チュートリアルは形を使わないので Square。手で形を選んだマスは含めない。
        /// </summary>
        /// <param name="_list"></param>
        /// <param name="_settings"></param>
        public static Dictionary<int, eMapPattern> ResolveRandomPatterns(List<MapInfo> _list, Dictionary<int, StageSetting> _settings)
        {
            var result = new Dictionary<int, eMapPattern>();
            var picker = new System.Random(patternSeed);
            var bags = new Dictionary<int, List<eMapPattern>>();
            bool hasPrevious = false;
            eMapPattern previous = eMapPattern.Square;

            foreach (MapInfo info in _list.OrderBy(item => item.Id))
            {
                StageSetting setting = _settings[info.Id];
                if (ToPattern(setting.Pattern).HasValue)
                {
                    continue;
                }
                if (setting.IsTutorial)
                {
                    result[info.Id] = eMapPattern.Square;
                    continue;
                }

                int theme = setting.ThemeId;
                eMapPattern[] pool = waterThemes.Contains(theme) ? waterPatterns : landPatterns;
                if (!bags.TryGetValue(theme, out List<eMapPattern> bag) || bag.Count == 0)
                {
                    bag = new List<eMapPattern>(pool);
                    for (int i = bag.Count - 1; i > 0; i--)
                    {
                        int j = picker.Next(i + 1);
                        (bag[i], bag[j]) = (bag[j], bag[i]);
                    }
                    // 直前の形を先頭にしない（ボーナスは直前を見ない）
                    if (!setting.IsBonus && hasPrevious && bag.Count > 1 && bag[0] == previous)
                    {
                        (bag[0], bag[1]) = (bag[1], bag[0]);
                    }
                    bags[theme] = bag;
                }

                eMapPattern pick = bag[0];
                bag.RemoveAt(0);
                result[info.Id] = pick;
                // ボーナスは直前の形を変えない
                if (!setting.IsBonus)
                {
                    previous = pick;
                    hasPrevious = true;
                }
            }
            return result;
        }

        /// <summary>
        /// 形の名前から形を決める（Random のときは null）
        /// </summary>
        /// <param name="_name"></param>
        public static eMapPattern? ToPattern(string _name)
        {
            return Enum.TryParse(_name, out eMapPattern pattern) ? pattern : (eMapPattern?)null;
        }

        /// <summary>
        /// ギミックの名前から組の名前（Arrow / Key など）
        /// </summary>
        /// <param name="_item"></param>
        private static string groupOf(string _item)
        {
            if (_item.StartsWith("Arrow")) return "Arrow";
            if (_item == "Turn") return "Turn";
            if (_item == "Straight") return "Straight";
            if (_item.StartsWith("Key") || _item.StartsWith("Gate")) return "Key";
            if (_item.StartsWith("WarpIn") || _item.StartsWith("WarpOut")) return "Warp";
            if (_item == "Crumble") return "Crumble";
            return string.Empty;
        }

        /// <summary>
        /// プロジェクトからの相対パスを絶対パスにする
        /// </summary>
        /// <param name="_assetPath"></param>
        private static string toAbsolute(string _assetPath)
        {
            return Path.Combine(projectRoot, _assetPath);
        }

        /// <summary>
        /// 数字を読む（失敗なら既定値）
        /// </summary>
        /// <param name="_text"></param>
        /// <param name="_default"></param>
        private static int parseInt(string _text, int _default)
        {
            return int.TryParse(_text, out int value) ? value : _default;
        }
    }
}
