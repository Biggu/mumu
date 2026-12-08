using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// ID の範囲（または全部）のマップを検証し、設計の経路をたどってクリアできるか調べる（Tool > Map Test Batch）
    /// </summary>
    public class MapTestBatchWindow : EditorWindow
    {
        /// <summary>マップ一覧（作業用のコピー）</summary>
        private List<MapInfo> list = new List<MapInfo>();
        /// <summary>範囲の最初と最後の ID</summary>
        private int fromId = 1;
        private int toId = 10;
        /// <summary>全部のマスを対象にするか</summary>
        private bool isAll = true;
        /// <summary>結果の行（問題のあったマス）</summary>
        private readonly List<string> resultLines = new List<string>();
        /// <summary>結果の集計</summary>
        private string summary = string.Empty;
        /// <summary>結果の一覧のスクロール位置</summary>
        private Vector2 scroll = Vector2.zero;

        /// <summary>
        /// ウィンドウを開く
        /// </summary>
        [MenuItem("Tool/Map Test Batch")]
        public static void Open()
        {
            var window = GetWindow<MapTestBatchWindow>("Map Test Batch");
            window.list = MapBatchUtility.LoadList();
        }

        /// <summary>
        /// 画面を描く
        /// </summary>
        private void OnGUI()
        {
            EditorGUILayout.LabelField("Stages", list.Count.ToString());
            isAll = EditorGUILayout.Toggle("All Stages", isAll);
            using (new EditorGUI.DisabledScope(isAll))
            {
                fromId = Mathf.Clamp(EditorGUILayout.IntField("From ID", fromId), 1, Mathf.Max(1, list.Count));
                toId = Mathf.Clamp(EditorGUILayout.IntField("To ID", toId), fromId, Mathf.Max(1, list.Count));
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Reload List"))
                {
                    list = MapBatchUtility.LoadList();
                }
                using (new EditorGUI.DisabledScope(list.Count == 0))
                {
                    if (GUILayout.Button("Run Test"))
                    {
                        runTest();
                    }
                }
            }

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(summary, MessageType.None);
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (string line in resultLines)
            {
                EditorGUILayout.LabelField(line);
            }
            EditorGUILayout.EndScrollView();
        }

        /// <summary>
        /// 選んだ範囲のマップを 1 つずつ調べる
        /// </summary>
        private void runTest()
        {
            list = MapBatchUtility.LoadList();
            int from = isAll ? 1 : fromId;
            int to = isAll ? list.Count : toId;
            List<MapInfo> targets = list.Where(info => info.Id >= from && info.Id <= to).OrderBy(info => info.Id).ToList();

            resultLines.Clear();
            int pass = 0, fail = 0, notGenerated = 0;
            foreach (MapInfo info in targets)
            {
                string path = MapBatchUtility.GetMapPath(info.Id);
                string text = File.Exists(path) ? File.ReadAllText(path, MapCsv.FileEncoding) : string.Empty;
                if (string.IsNullOrEmpty(text))
                {
                    notGenerated++;
                    continue;
                }

                string error = checkMap(info, text);
                if (error == null)
                {
                    pass++;
                }
                else
                {
                    fail++;
                    resultLines.Add($"NG stage {info.Id} ({info.Name}): {error}");
                }
            }

            summary = $"Stages {from}-{to} ({targets.Count}): pass {pass}, fail {fail}, not generated {notGenerated}";
            if (resultLines.Count == 0)
            {
                resultLines.Add("No failed stages.");
            }
            Debug.Log($"[MapTestBatch] {summary}");
        }

        /// <summary>
        /// 1 マスを検証し、問題があれば理由を返す（問題なしは null）
        /// </summary>
        /// <param name="_info"></param>
        /// <param name="_text"></param>
        private static string checkMap(MapInfo _info, string _text)
        {
            MapData map;
            try
            {
                map = MapCsv.ParseMap(_info, _text);
            }
            catch (System.Exception e)
            {
                return $"parse error: {e.Message}";
            }

            if (!map.ValidatePath(out string validateError))
            {
                return $"validate: {validateError}";
            }
            return checkPlay(map);
        }

        /// <summary>
        /// 設計の経路（waypoint 順）を進んで Goal でクリアできるか。失敗なら理由を返す
        /// </summary>
        /// <param name="_map"></param>
        private static string checkPlay(MapData _map)
        {
            if (!_map.TryFindBlock(eBlockType.Goal, out Vector2Int goal))
            {
                return "no Goal";
            }

            var path = new PuzzlePath(_map);
            foreach (Vector2Int waypoint in _map.GetWaypointPositions(out _))
            {
                if (waypoint == path.Head)
                {
                    continue;
                }
                eMoveResult result = path.MoveTo(waypoint);
                if (result != eMoveResult.Added)
                {
                    return $"waypoint {waypoint.x},{waypoint.y} gave {result}";
                }
            }

            if (path.MoveTo(goal) != eMoveResult.Cleared)
            {
                return $"Goal not cleared (moves {path.MoveCount}, required {path.RequiredMoveCount})";
            }
            return null;
        }
    }
}
