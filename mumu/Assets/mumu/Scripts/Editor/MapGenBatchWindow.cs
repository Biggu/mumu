using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace mumu
{
    /// <summary>
    /// 1 マスずつ設定し、現在のマス・範囲・全部を生成する（Tool > Map Gen Batch）
    /// </summary>
    public class MapGenBatchWindow : EditorWindow
    {
        /// <summary>検証に通らない時に、別の seed で作り直す回数</summary>
        private const int MaxRetry = 10;
        /// <summary>1 回の更新で生成に使う時間（ミリ秒）。残りは次の更新に回して、エディタを止めない</summary>
        private const long FrameBudgetMs = 30;
        /// <summary>一覧が空の時に作るマスの数</summary>
        private const int DefaultStageCount = 500;
        /// <summary>画面に出すログの行数（新しい順）</summary>
        private const int LogLineLimit = 20;

        /// <summary>形の選択肢（先頭は Random）</summary>
        private static readonly string[] patternChoices = new[] { StageSetting.RandomPattern }.Concat(Enum.GetNames(typeof(eMapPattern))).ToArray();

        /// <summary>マップ一覧（作業用のコピー）</summary>
        private List<MapInfo> list = new List<MapInfo>();
        /// <summary>マスごとの生成設定</summary>
        private Dictionary<int, StageSetting> settings = new Dictionary<int, StageSetting>();
        /// <summary>今編集しているマス</summary>
        private int currentId = 1;
        /// <summary>範囲の最初と最後の ID</summary>
        private int fromId = 1;
        private int toId = 10;
        /// <summary>画面下に出す結果</summary>
        private string status = string.Empty;
        /// <summary>画面に出すログ（新しいものが先頭）</summary>
        private readonly List<string> logLines = new List<string>();

        /// <summary>Random の形（番号ごと。生成を始める時に決める）</summary>
        private Dictionary<int, eMapPattern> patternOf = new Dictionary<int, eMapPattern>();

        /// <summary>生成中か</summary>
        private bool isRunning = false;
        /// <summary>生成中の対象（ID 順）</summary>
        private List<MapInfo> jobTargets = new List<MapInfo>();
        /// <summary>次に生成するマスの位置</summary>
        private int jobIndex = 0;
        /// <summary>検証に通らなかったマスの数</summary>
        private int jobFailed = 0;
        /// <summary>途中で止められたか</summary>
        private bool isCancelRequested = false;

        /// <summary>
        /// ウィンドウを開く
        /// </summary>
        [MenuItem("Tool/Map Gen Batch")]
        public static void Open()
        {
            GetWindow<MapGenBatchWindow>("Map Gen Batch");
        }

        /// <summary>
        /// 画面が開かれた時（ドメイン再読み込み後にも）一覧と設定を読む
        /// </summary>
        private void OnEnable()
        {
            reload();
        }

        /// <summary>
        /// 一覧と設定を読み直す（一覧が空なら 500 マスを作る）
        /// </summary>
        private void reload()
        {
            list = MapBatchUtility.LoadList();
            if (list.Count < DefaultStageCount)
            {
                MapBatchUtility.AppendStages(list, DefaultStageCount - list.Count);
                MapBatchUtility.SaveList(list);
                status = $"Stages filled to {list.Count}.";
            }
            // 1 から一覧の最後まで、既定の設定を CSV に書く（既に保存した行はそのまま）
            settings = MapBatchUtility.LoadStageSettings(list);
            saveSettings();
            currentId = Mathf.Clamp(currentId, 1, Mathf.Max(1, list.Count));
            toId = Mathf.Min(DefaultStageCount, list.Count);
        }

        /// <summary>
        /// 全部のマスの設定を、旧ルールの初期値に戻す（確認あり）
        /// </summary>
        private void resetAllToDefault()
        {
            if (!EditorUtility.DisplayDialog("Reset All Stages", $"1〜{DefaultStageCount} の設定を全部、初期値（旧ルール）に戻します。501 以降は変わりません。よろしいですか？", "Reset", "Cancel"))
            {
                return;
            }
            // 500 より後のマスは対象外
            int count = 0;
            foreach (MapInfo info in list)
            {
                if (info.Id > DefaultStageCount)
                {
                    continue;
                }
                settings[info.Id] = MapBatchUtility.CreateDefault(info.Id);
                count++;
            }
            saveSettings();
            status = $"Reset {count} stages (1〜{DefaultStageCount}) to default.";
        }

        /// <summary>
        /// 画面を閉じた時、生成中なら止めて、ここまでの結果を保存する
        /// </summary>
        private void OnDisable()
        {
            if (isRunning)
            {
                finishJob("Window closed");
            }
        }

        /// <summary>
        /// 画面を描く
        /// </summary>
        private void OnGUI()
        {
            using (new EditorGUI.DisabledScope(isRunning))
            {
                drawStageRow();
                drawLoadRow();

                EditorGUILayout.Space();
                drawStageFields();

                EditorGUILayout.Space();
                drawBuildRows();
            }

            if (isRunning && GUILayout.Button("Cancel Build"))
            {
                isCancelRequested = true;
            }

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(status, MessageType.None);
            drawLog();
        }

        /// <summary>
        /// マスの番号と、保存・削除
        /// </summary>
        private void drawStageRow()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"Stages: {list.Count}", GUILayout.Width(100f));
                currentId = Mathf.Clamp(EditorGUILayout.IntField("Stage", currentId), 1, Mathf.Max(1, list.Count));
                if (GUILayout.Button("Save", GUILayout.Width(80f)))
                {
                    saveSettings();
                    status = $"Saved stage {currentId}.";
                }
                // 削除は一番最後の 10 マス（今のマスがその中にある時だけ）
                if (list.Count > 0 && currentId >= lastBlockStart() && GUILayout.Button("Delete 10", GUILayout.Width(80f)))
                {
                    deleteLastBlock();
                }
            }
        }

        /// <summary>
        /// 保存した設定を読み直す
        /// </summary>
        private void drawLoadRow()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Load stage", GUILayout.Width(100f));
                if (GUILayout.Button("Load", GUILayout.Width(80f)))
                {
                    settings = MapBatchUtility.LoadStageSettings(list);
                    status = $"Loaded settings. Stage {currentId}.";
                }
                if (GUILayout.Button("Load Last Stage", GUILayout.Width(120f)))
                {
                    currentId = Mathf.Max(1, list.Count);
                    settings = MapBatchUtility.LoadStageSettings(list);
                    status = $"Loaded last stage {currentId}.";
                }
                if (GUILayout.Button("Reset All To Default", GUILayout.Width(150f)))
                {
                    resetAllToDefault();
                }
            }
        }

        /// <summary>
        /// 今のマスの設定欄（形・テーマ・チュートリアル・ギミック）
        /// </summary>
        private void drawStageFields()
        {
            if (list.Count == 0)
            {
                return;
            }

            StageSetting s = getSetting(currentId);
            s.Difficulty = Mathf.Clamp(EditorGUILayout.IntField("Difficulty", s.Difficulty), MapGenerator.MinDifficulty, MapGenerator.MaxDifficulty);

            int patternIndex = Array.IndexOf(patternChoices, s.Pattern);
            s.Pattern = patternChoices[EditorGUILayout.Popup("Pattern", Mathf.Max(0, patternIndex), patternChoices)];

            s.ThemeId = Mathf.Clamp(EditorGUILayout.IntField("Theme ID", s.ThemeId), 1, MapBatchUtility.MaxThemeId);

            s.ObstructPercent = EditorGUILayout.IntSlider("Obstruct %", s.ObstructPercent, 1, 100);
            s.GoalPercent = EditorGUILayout.IntSlider("Goal complete %", s.GoalPercent, 1, 100);

            bool isTutorial = EditorGUILayout.Toggle("Tutorial", s.IsTutorial);
            if (isTutorial != s.IsTutorial)
            {
                s.IsTutorial = isTutorial;
                if (isTutorial)
                {
                    s.IsBonus = false;
                }
                if (s.Gimmicks.Count > MapBatchUtility.MaxTutorialGimmicks)
                {
                    s.Gimmicks.RemoveRange(MapBatchUtility.MaxTutorialGimmicks, s.Gimmicks.Count - MapBatchUtility.MaxTutorialGimmicks);
                }
            }

            bool isBonus = EditorGUILayout.Toggle("Bonus (10×10)", s.IsBonus);
            if (isBonus != s.IsBonus)
            {
                s.IsBonus = isBonus;
                if (isBonus)
                {
                    s.IsTutorial = false;
                }
            }

            drawGimmickField(s);

            if (GUILayout.Button("Reset This Stage To Default"))
            {
                settings[currentId] = MapBatchUtility.CreateDefault(currentId);
                status = $"Stage {currentId} reset to default.";
            }
        }

        /// <summary>
        /// ギミックの選択（ボタンを押すとチェックできる一覧）
        /// </summary>
        /// <param name="_s"></param>
        private void drawGimmickField(StageSetting _s)
        {
            int max = _s.IsTutorial ? MapBatchUtility.MaxTutorialGimmicks : MapBatchUtility.MaxNormalGimmicks;
            string text = _s.Gimmicks.Count == 0 ? "None" : string.Join(", ", _s.Gimmicks);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"Gimmick ({_s.Gimmicks.Count}/{max})", GUILayout.Width(120f));
                if (GUILayout.Button(text, EditorStyles.popup))
                {
                    showGimmickMenu(_s, max);
                }
            }
        }

        /// <summary>
        /// ギミックの一覧をチェック式で出す（上限に達したら残りは選べない）
        /// </summary>
        /// <param name="_s"></param>
        /// <param name="_max"></param>
        private void showGimmickMenu(StageSetting _s, int _max)
        {
            var menu = new GenericMenu();
            menu.AddItem(new GUIContent("None"), _s.Gimmicks.Count == 0, () =>
            {
                _s.Gimmicks.Clear();
                Repaint();
            });
            foreach (string item in MapBatchUtility.UnlockOrder)
            {
                string name = item;
                bool isOn = _s.Gimmicks.Contains(name);
                if (!isOn && _s.Gimmicks.Count >= _max)
                {
                    menu.AddDisabledItem(new GUIContent(name), false);
                    continue;
                }
                menu.AddItem(new GUIContent(name), isOn, () =>
                {
                    toggleGimmick(_s, name, _max);
                    Repaint();
                });
            }
            menu.ShowAsContext();
        }

        /// <summary>
        /// ギミックを付けるか外す（チュートリアルは 1 つだけ。選ぶと前のものは外れる）
        /// </summary>
        /// <param name="_s"></param>
        /// <param name="_item"></param>
        /// <param name="_max"></param>
        private void toggleGimmick(StageSetting _s, string _item, int _max)
        {
            if (_s.Gimmicks.Contains(_item))
            {
                _s.Gimmicks.Remove(_item);
                return;
            }
            if (_max == MapBatchUtility.MaxTutorialGimmicks)
            {
                _s.Gimmicks.Clear();
            }
            if (_s.Gimmicks.Count < _max)
            {
                _s.Gimmicks.Add(_item);
            }
        }

        /// <summary>
        /// 生成ボタン（全部・今のマス・範囲）と、範囲の入力・追加
        /// </summary>
        private void drawBuildRows()
        {
            using (new EditorGUI.DisabledScope(isRunning || list.Count == 0))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Build All Stages"))
                    {
                        startJob(list.OrderBy(info => info.Id).ToList());
                    }
                    if (GUILayout.Button("Build Current Stage"))
                    {
                        startJob(list.Where(info => info.Id == currentId).ToList());
                    }
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    fromId = Mathf.Clamp(EditorGUILayout.IntField("From", fromId), 1, Mathf.Max(1, list.Count));
                    toId = Mathf.Clamp(EditorGUILayout.IntField("To", toId), fromId, Mathf.Max(1, list.Count));
                    if (GUILayout.Button("Build From–To"))
                    {
                        startJob(list.Where(info => info.Id >= fromId && info.Id <= toId).OrderBy(info => info.Id).ToList());
                    }
                }
            }

            using (new EditorGUI.DisabledScope(isRunning))
            {
                if (GUILayout.Button("Add 10 Stages"))
                {
                    addStages(MapBatchUtility.RangeSize);
                }
            }
        }

        /// <summary>
        /// 最新のログを画面に出す（新しい順、最大 LogLineLimit 行）
        /// </summary>
        private void drawLog()
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField($"Log（新しい {LogLineLimit} 行）");
                if (GUILayout.Button("Clear Log", GUILayout.Width(90f)))
                {
                    logLines.Clear();
                }
            }
            foreach (string line in logLines)
            {
                EditorGUILayout.LabelField(line, EditorStyles.wordWrappedLabel);
            }
        }

        /// <summary>
        /// ログを 1 行足す（画面用。新しいものを先頭に、古いものは捨てる）
        /// </summary>
        /// <param name="_line"></param>
        private void addLog(string _line)
        {
            logLines.Insert(0, _line);
            if (logLines.Count > LogLineLimit)
            {
                logLines.RemoveRange(LogLineLimit, logLines.Count - LogLineLimit);
            }
            Repaint();
        }

        /// <summary>
        /// 番号の設定を取る（無ければ初期値を入れる）
        /// </summary>
        /// <param name="_id"></param>
        private StageSetting getSetting(int _id)
        {
            if (!settings.TryGetValue(_id, out StageSetting setting))
            {
                setting = MapBatchUtility.CreateDefault(_id);
                settings[_id] = setting;
            }
            return setting;
        }

        /// <summary>
        /// 生成設定を CSV に保存する
        /// </summary>
        private void saveSettings()
        {
            MapBatchUtility.SaveStageSettings(settings, list);
        }

        /// <summary>
        /// 一番最後の 10 マスの最初の ID（10 マスごとの区切りで数える）
        /// </summary>
        private int lastBlockStart()
        {
            return ((list.Count - 1) / MapBatchUtility.RangeSize) * MapBatchUtility.RangeSize + 1;
        }

        /// <summary>
        /// 一番最後の 10 マス（ID の大きい方から）を、一覧・設定・マップの CSV から消す
        /// </summary>
        private void deleteLastBlock()
        {
            int first = lastBlockStart();
            int last = list[list.Count - 1].Id;
            if (!EditorUtility.DisplayDialog("Delete 10 Stages", $"ステージ {first}〜{last} を消します。よろしいですか？", "Delete", "Cancel"))
            {
                return;
            }

            for (int id = first; id <= last; id++)
            {
                MapBatchUtility.DeleteMapFiles(id);
                settings.Remove(id);
            }
            list.RemoveAll(info => info.Id >= first);
            MapBatchUtility.SaveList(list);
            saveSettings();
            currentId = Mathf.Clamp(currentId, 1, Mathf.Max(1, list.Count));
            toId = Mathf.Min(toId, list.Count);
            status = $"Deleted stages {first}-{last}.";
        }

        /// <summary>
        /// 一覧の最後に、指定した数のマスを足す（既定の設定も入れる）
        /// </summary>
        /// <param name="_count"></param>
        private void addStages(int _count)
        {
            list = MapBatchUtility.LoadList();
            int first = list.Count + 1;
            MapBatchUtility.AppendStages(list, _count);
            MapBatchUtility.SaveList(list);
            foreach (MapInfo info in list)
            {
                getSetting(info.Id);
            }
            saveSettings();
            status = $"Added {first}-{list.Count}.";
        }

        /// <summary>
        /// 生成を始める（エディタの更新ごとに少しずつ進める）
        /// </summary>
        /// <param name="_targets"></param>
        private void startJob(List<MapInfo> _targets)
        {
            if (_targets.Count == 0)
            {
                status = "対象のマスがありません。";
                return;
            }

            saveSettings();
            // Random の形は、一覧の全部から決める（どの範囲を作っても同じ形になる）
            patternOf = MapBatchUtility.ResolveRandomPatterns(list, settings);
            jobTargets = _targets;
            jobIndex = 0;
            jobFailed = 0;
            isCancelRequested = false;
            isRunning = true;
            EditorApplication.update += updateJob;
            string startMessage = $"[MapGenBatch] start {jobTargets[0].Id}-{jobTargets[jobTargets.Count - 1].Id} ({jobTargets.Count} stages)";
            Debug.Log(startMessage);
            addLog(startMessage);
            status = "Building...";
        }

        /// <summary>
        /// エディタの更新ごとに、時間の許す分だけ生成する
        /// </summary>
        private void updateJob()
        {
            var watch = Stopwatch.StartNew();
            while (jobIndex < jobTargets.Count && watch.ElapsedMilliseconds < FrameBudgetMs && !isCancelRequested)
            {
                processOne();
            }

            if (isCancelRequested)
            {
                finishJob("Cancelled");
                return;
            }
            if (jobIndex >= jobTargets.Count)
            {
                finishJob("Done");
                return;
            }

            float progress = jobIndex / (float)jobTargets.Count;
            if (EditorUtility.DisplayCancelableProgressBar("Map Gen Batch", $"{jobIndex}/{jobTargets.Count}", progress))
            {
                isCancelRequested = true;
            }
            Repaint();
        }

        /// <summary>
        /// 次の 1 マスを、その設定で生成して、結果を Console とログに出す
        /// </summary>
        private void processOne()
        {
            MapInfo info = jobTargets[jobIndex];
            StageSetting setting = getSetting(info.Id);
            eMapPattern pattern = MapBatchUtility.ToPattern(setting.Pattern) ?? patternOf[info.Id];

            bool isSuccess = generateOne(info, setting, pattern, out string message);
            if (isSuccess)
            {
                Debug.Log(message);
            }
            else
            {
                jobFailed++;
                Debug.LogWarning(message);
            }
            addLog(message);
            jobIndex++;
        }

        /// <summary>
        /// 生成を終えて一覧と設定を保存し、結果を出す
        /// </summary>
        /// <param name="_reason"></param>
        private void finishJob(string _reason)
        {
            EditorApplication.update -= updateJob;
            EditorUtility.ClearProgressBar();
            isRunning = false;
            isCancelRequested = false;

            MapBatchUtility.SaveList(list);
            saveSettings();
            string range = jobTargets.Count > 0 ? $"{jobTargets[0].Id}-{jobTargets[jobTargets.Count - 1].Id}" : string.Empty;
            status = $"{_reason}: {range} done {jobIndex}/{jobTargets.Count}, invalid {jobFailed}.";
            Debug.Log($"[MapGenBatch] {status}");
            addLog($"[MapGenBatch] {status}");
            jobTargets = new List<MapInfo>();
            jobIndex = 0;
            Repaint();
        }

        /// <summary>
        /// 1 マス生成して CSV と一覧の行を更新する（検証に通らなければ別の seed で作り直す）
        /// </summary>
        /// <param name="_info"></param>
        /// <param name="_setting"></param>
        /// <param name="_pattern"></param>
        /// <param name="_message"></param>
        private bool generateOne(MapInfo _info, StageSetting _setting, eMapPattern _pattern, out string _message)
        {
            var map = new MapData();
            GimmickSettings gimmicks = MapBatchUtility.ToGimmickSettings(_setting);
            eBlockSubType tutorialItem = MapBatchUtility.ToTutorialItem(_setting);
            float obstructRate = MapBatchUtility.ToObstructRate(_setting);
            MapGenerator.Result result = default;
            bool isSuccess = false;
            int attempt = 0;
            for (; attempt < MaxRetry && !isSuccess; attempt++)
            {
                int seed = _info.Id + attempt * 100000;
                // チュートリアルは一本道にギミックを 1 つだけ（通れないブロックの割合は使わない）。ボーナスは 10×10。通常は今までのギミックから
                if (_setting.IsTutorial)
                {
                    result = MapTutorial.Generate(map, _setting.Difficulty, tutorialItem, seed);
                }
                else if (_setting.IsBonus)
                {
                    result = MapGenerator.Generate(map, _setting.Difficulty, _pattern, seed, false, new GimmickSettings(), MapBatchUtility.BonusSize, null, obstructRate);
                    // ボーナスは通れるマスすべてに宝箱（木 80% / 銀 15% / 金 5%）
                    result.Gimmicks = new GimmickPlacer().PlaceBonusTreasures(map, new System.Random(seed ^ GimmickPlacer.SeedSalt));
                }
                else
                {
                    result = MapGenerator.Generate(map, _setting.Difficulty, _pattern, seed, false, gimmicks, 0, null, obstructRate);
                }
                isSuccess = result.IsSuccess;
            }

            File.WriteAllText(MapBatchUtility.GetMapPath(_info.Id), MapCsv.WriteMap(map), MapCsv.FileEncoding);
            _info.ThemeId = _setting.ThemeId;
            _info.IsBonus = _setting.IsBonus;
            _info.GoalPercent = _setting.GoalPercent;
            _info.Width = result.Width;
            _info.Height = result.Height;
            _info.Difficulty = map.difficulty;

            string retry = attempt > 1 ? $" (try {attempt})" : string.Empty;
            string state = isSuccess ? "ok" : $"INVALID after {MaxRetry} tries";
            string tutorial = _setting.IsTutorial ? $" tutorial [{string.Join(", ", _setting.Gimmicks)}]" : string.Empty;
            tutorial += _setting.IsBonus ? " bonus" : string.Empty;
            _message = $"[MapGenBatch] stage {_info.Id} Lv{map.difficulty} {_pattern}{tutorial} seed {_info.Id}{retry}: {result} / {state}";
            return isSuccess;
        }

    }
}
