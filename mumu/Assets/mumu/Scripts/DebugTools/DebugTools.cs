#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// デバッグ機能（エディタだけ）。キー操作（C: クリア）と、D のメニューの項目をここにまとめる。
    /// 項目を増やす時は registerItems に Group(題名) と Add(名前, 処理) を書く
    /// </summary>
    public static class DebugTools
    {
        /// <summary>ほねを最大にする時の数</summary>
        private const int MaxBones = 999999;
        /// <summary>ゲームの速さ（2倍と1倍を切り替える）</summary>
        private const float FastSpeed = 2f;

        private const System.Reflection.BindingFlags PrivateInstance = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;

        private static readonly List<DebugGroup> groups = new List<DebugGroup>();
        /// <summary>今 項目を足しているまとまり（Group で切り替える）</summary>
        private static DebugGroup currentGroup = null;
        /// <summary>デバッグマップを遊ぶために待っているマップ（一度使ったら空になる）</summary>
        private static MapData pendingMap = null;
        /// <summary>デバッグマップの場所（Resources から）</summary>
        private const string DebugMapFolder = "MapData/debug/";
        /// <summary>GameView の非公開の map</summary>
        private static readonly FieldInfo gameViewMapField = typeof(GameView).GetField("map", PrivateInstance);
        /// <summary>InGameMap の非公開の hasRewound</summary>
        private static readonly FieldInfo inGameMapHasRewoundField = typeof(InGameMap).GetField("hasRewound", PrivateInstance);
        /// <summary>InGameMap の非公開の hint</summary>
        private static readonly FieldInfo inGameMapHintField = typeof(InGameMap).GetField("hint", PrivateInstance);
        /// <summary>InGameMap の非公開の refreshPath</summary>
        private static readonly MethodInfo inGameMapRefreshPathMethod = typeof(InGameMap).GetMethod("refreshPath", PrivateInstance);

        /// <summary>メニューに並ぶまとまり（登録した順）</summary>
        public static IReadOnlyList<DebugGroup> Groups => groups;

        /// <summary>待っているデバッグマップがあるか（GameSession が使う）</summary>
        public static bool HasPendingMap => pendingMap != null;

        /// <summary>待っているデバッグマップを渡して、空にする（GameSession が使う）</summary>
        public static MapData TakePendingMap()
        {
            MapData map = pendingMap;
            pendingMap = null;
            return map;
        }

        /// <summary>
        /// 次に足す項目のまとまりを作る（題名の並び）
        /// </summary>
        /// <param name="_title"></param>
        public static void Group(string _title)
        {
            currentGroup = new DebugGroup(_title);
            groups.Add(currentGroup);
        }

        /// <summary>
        /// 今のまとまりに項目を追加する（名前と、押した時の処理）
        /// </summary>
        /// <param name="_label"></param>
        /// <param name="_action"></param>
        public static void Add(string _label, Action _action)
        {
            currentGroup.Items.Add(new DebugItem(_label, _action));
        }

        /// <summary>
        /// 起動後にメニューを作る（シーンが変わっても1つだけ）
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void create()
        {
            if (UnityEngine.Object.FindAnyObjectByType<DebugOverlay>() != null)
            {
                return;
            }
            groups.Clear();
            registerItems();

            var go = new GameObject("DebugMenu");
            go.AddComponent<DebugOverlay>();
            UnityEngine.Object.DontDestroyOnLoad(go);
        }

        /// <summary>
        /// 毎フレーム呼ぶ。キーでデバッグ操作をする
        /// </summary>
        public static void Update()
        {
            InGameMap map = currentMap();
            bool isPlaying = map != null && map.Path != null && !map.Path.IsCleared;

            if (isPlaying && Input.GetKeyDown(KeyCode.C))
            {
                map.DebugSolve();
            }
        }

        /// <summary>
        /// メニューの項目（ここに Add を足す）
        /// </summary>
        private static void registerItems()
        {
            Group("ステージ");
            Add("今のステージを クリア", solveCurrentStage);
            Add("今のステージを クリア（もどり あり・ボーナスなし）", solveWithRewind);
            Add("経路を全部 ヒントの線で出す", showAllHint);
            Add("全ステージを ★3で クリア", () => clearAllStages(3, false));
            Add("全ステージを ★4（大きな星）で クリア", () => clearAllStages(3, true));
            Add("全ステージを 未クリアに戻す", unclearAllStages);
            Add("今日のおさんぽを やり直す（回数と日付を 戻す）", () =>
            {
                editSave(_data =>
                {
                    _data.dailyStrollCount = 0;
                    _data.dailyStrollDate = "";
                });
            });
            Add("デバッグマップを 読み込んで 遊ぶ", playDebugMap);

            Group("セーブデータ");
            Add("パグを全部 仲間に", addAllPugs);
            Add("パグを 1匹だけ残す", keepOnePug);
            Add("ほねを 最大にする", () =>
            {
                editSave(_data => _data.bones = MaxBones);
            });
            Add("フラグを全部 リセット（ヒント・テーマのおはなし・ギミックの説明）", () =>
            {
                editSave(_data =>
                {
                    _data.hintStage = 0;
                    _data.seenThemeStories.Clear();
                    _data.seenGimmicks.Clear();
                });
            });

            Group("その他");
            Add("ゲームの速さ 2倍 ⇄ 1倍", () => Time.timeScale = Time.timeScale > 1f ? 1f : FastSpeed);

            // ギミックのテスト（障害物なし。1種類ずつ5×5の一本道）
            Group("ギミックテスト");
            foreach (string piece in GimmickTestMap.Pieces)
            {
                Add("ギミックテスト: " + piece, () => playMap(GimmickTestMap.Build(piece)));
            }
        }

        /// <summary>
        /// 今のステージを、設計した経路どおりにその場でクリアする
        /// </summary>
        private static void solveCurrentStage()
        {
            InGameMap map = currentMap();
            if (map != null && !map.Path.IsCleared)
            {
                map.DebugSolve();
            }
        }

        /// <summary>
        /// 今のステージを、もどった扱いでクリアする（もどらずボーナスと大きな★は出ない）
        /// </summary>
        private static void solveWithRewind()
        {
            InGameMap map = currentMap();
            if (map == null || map.Path.IsCleared)
            {
                return;
            }
            // 本体のコードは変えず、もどった記録の欄だけ立ててからクリアする
            inGameMapHasRewoundField.SetValue(map, true);
            map.DebugSolve();
        }

        /// <summary>
        /// 今のステージの経路を全部ヒントの線で出す
        /// </summary>
        private static void showAllHint()
        {
            InGameMap map = currentMap();
            if (map == null || map.Path.IsCleared)
            {
                return;
            }

            var plan = new HintPlan(HintPlan.GetDesignedPath(map.MapData), 0);
            plan.SelectAll();
            // 本体のコードは変えず、非公開の欄に反映して描き直す
            inGameMapHintField.SetValue(map, plan);
            inGameMapRefreshPathMethod.Invoke(map, null);
        }

        /// <summary>
        /// 今表示しているマップ（ステージ画面でなければ null）。GameView の非公開の map を読む
        /// </summary>
        private static InGameMap currentMap()
        {
            GameView view = UnityEngine.Object.FindAnyObjectByType<GameView>();
            if (view == null)
            {
                return null;
            }
            var map = gameViewMapField.GetValue(view) as InGameMap;
            return map != null && map.Path != null ? map : null;
        }

        /// <summary>
        /// 全ステージを指定の★で、もどらず（任意）でクリアにする
        /// </summary>
        /// <param name="_stars"></param>
        /// <param name="_isNoRewind"></param>
        private static void clearAllStages(int _stars, bool _isNoRewind)
        {
            int count = MapCsv.LoadList().Count;
            for (int i = 0; i < count; i++)
            {
                StageRecord.Save(i + 1, _stars, false, _isNoRewind);
            }
            SaveDataManager.Data.clearedCount = count;
            SaveDataManager.Data.stageIndex = Mathf.Max(0, count - 1);
            SaveDataManager.Save();
        }

        /// <summary>
        /// 全ステージの記録と進み具合を消す（最初のステージから）
        /// </summary>
        private static void unclearAllStages()
        {
            editSave(_data =>
            {
                _data.stageRecords.Clear();
                _data.clearedCount = 0;
                _data.stageIndex = 0;
                _data.hintStage = 0;
            });
        }

        /// <summary>
        /// 持っているパグを全部仲間にする
        /// </summary>
        private static void addAllPugs()
        {
            editSave(_data =>
            {
                foreach (CharacterData character in CharacterMaster.All)
                {
                    if (!_data.pugs.Contains(character.Id))
                    {
                        _data.pugs.Add(character.Id);
                    }
                }
            });
        }

        /// <summary>
        /// パグを1匹だけ残す（おにわにも1匹だけ。連れていく子は男の子）
        /// </summary>
        private static void keepOnePug()
        {
            UserSaveData data = SaveDataManager.Data;
            int keep = data.pugs.Count > 0 ? data.pugs[0] : PugCollection.DefaultPlayerId;
            data.pugs.Clear();
            data.pugs.Add(keep);
            data.gardenPugs.Clear();
            data.gardenPugs.Add(keep);
            data.equippedPugId = PugCollection.DefaultPlayerId;
            SaveDataManager.Save();
        }

        /// <summary>
        /// 渡したマップを、おさんぽとして遊ぶ（デバッグ。クリアしても冒険の進みは変わらない）
        /// </summary>
        /// <param name="_map"></param>
        private static void playMap(MapData _map)
        {
            pendingMap = _map;
            GameSession.StartStroll();
            ViewManager.Instance.ToGameWithFade().Forget();
        }

        /// <summary>
        /// デバッグマップを読み込んで、おさんぽとして遊ぶ（クリアしても冒険の進みは変わらない）
        /// </summary>
        private static void playDebugMap()
        {
            MapData map = loadDebugMap();
            if (map == null)
            {
                return;
            }
            playMap(map);
        }

        /// <summary>
        /// 保存したデバッグマップを読む（無ければ null）
        /// </summary>
        private static MapData loadDebugMap()
        {
            var listAsset = ResourceManager.LoadResource<TextAsset>(DebugMapFolder + "debug_map_list");
            var mapAsset = ResourceManager.LoadResource<TextAsset>(DebugMapFolder + "debug_map");
            if (listAsset == null || mapAsset == null)
            {
                Debug.LogError("[DebugTools] デバッグマップがありません（マップ編集の Save Debug で保存する）");
                return null;
            }
            List<MapInfo> list = MapCsv.ParseList(listAsset.text);
            return list.Count > 0 ? MapCsv.ParseMap(list[0], mapAsset.text) : null;
        }

        /// <summary>
        /// セーブデータを書き換えて保存する
        /// </summary>
        /// <param name="_edit"></param>
        private static void editSave(Action<UserSaveData> _edit)
        {
            _edit(SaveDataManager.Data);
            SaveDataManager.Save();
        }
    }
}
#endif
