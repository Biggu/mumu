using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// アイソメトリックのマップ。読み込み・経路の管理と、各クラス（表示・操作・演出）の組み立てを行う
    /// </summary>
    public class InGameMap : IMapCameraTarget
    {
        private MapGenerateManager generateManager = null;
        private GameObject mapRoot => generateManager.gameObject;
        private Block blockPrefab = null;
        private MapData mapData = null;
        private ThemeSprites sprites = null;
        private CharacterData goalCharacter = null;
        private CharacterData playerCharacter = null;
        private PuzzlePath path = null;
        /// <summary>このマップのチェックポイントに出すパグの ID（通る順）</summary>
        private List<int> checkpointPugIds = new List<int>();

        private MapLayout layout = null;
        private TilePicker picker = null;
        private RefusalFeedback refusal = null;
        private MapBlockView blockView = null;
        private MapPathInput pathInput = null;
        private readonly MapMarkers markers = new MapMarkers();
        private readonly MoveSound moveSound = new MoveSound();
        private readonly MapClearSequence clearSequence = new MapClearSequence();
#if UNITY_EDITOR
        private readonly MapDebugTools debugTools = new MapDebugTools();
#endif

        /// <summary>前回の反映時のこわれた橋の順番（新しく壊れたら知らせる）</summary>
        private int lastLockedIndex = -1;
        /// <summary>もどったことがあるか（ミッション判定用）</summary>
        private bool hasRewound = false;
        /// <summary>ヒント（出していなければ null）</summary>
        private HintPlan hint = null;
        /// <summary>このステージで橋が壊れたことを知らせたか</summary>
        private bool isCrumbleNotified = false;
        /// <summary>鍵のお知らせを出した色</summary>
        private readonly System.Collections.Generic.HashSet<int> notifiedKeyColors = new System.Collections.Generic.HashSet<int>();
        /// <summary>この秒数以内に続けて宝箱を拾うと、連続音になる</summary>
        private const float ChestComboWindow = 1.5f;
        /// <summary>最後に宝箱を拾った時刻</summary>
        private float lastChestTime = float.NegativeInfinity;
        /// <summary>続けて拾った宝箱の数（1 から。2 以上で x2・x3 と出す）</summary>
        private int chestCombo = 0;
        /// <summary>ほねの文字の色</summary>
        private static readonly Color BonePopColor = new Color(1f, 0.85f, 0.3f);
        /// <summary>連続の文字の色</summary>
        private static readonly Color ComboPopColor = new Color(1f, 0.55f, 0.2f);
        /// <summary>連続の文字の高さ（ほねの文字より上）</summary>
        private const float ComboOffsetY = 50f;
        /// <summary>文字を出す止め時（画面を閉じたら止まる）</summary>
        private CancellationToken viewToken;

        /// <summary>経路変更時の処理</summary>
        private Action onPathChangedAction = null;
        /// <summary>クリア時の処理</summary>
        private Action onClearedAction = null;
        /// <summary>画面下に出すお知らせの処理（ローカライズのキー）</summary>
        private Action<string> onMessageAction = null;
        /// <summary>確認が必要な巻き戻しの処理（戻すマス）</summary>
        private Action<Vector2Int> onRewindConfirmAction = null;
        /// <summary>確認を済ませた巻き戻しを実行中か</summary>
        private bool isRewindConfirmed = false;
        /// <summary>長押しで選んだ目標のマス</summary>
        private Vector2Int longTarget = Vector2Int.zero;
        /// <summary>長押しの目標までの、進める道（ハイライト中）</summary>
        private readonly List<Vector2Int> longForward = new List<Vector2Int>();
        /// <summary>長押しの目標まで戻す時に消える道（赤くハイライト中）</summary>
        private readonly List<Vector2Int> longRewind = new List<Vector2Int>();
        /// <summary>長押しの目標までの、進めない道（最初に入れないマスから目標まで。黄色でハイライト）</summary>
        private readonly List<Vector2Int> longBlocked = new List<Vector2Int>();
        /// <summary>長押しで線を出したマス（消す時に普通の表示へ戻す）</summary>
        private readonly List<Vector2Int> previewTouched = new List<Vector2Int>();
        /// <summary>今出している道がドラッグの道か（false なら長押しの道）</summary>
        private bool isDragPreview = false;
        /// <summary>線を出す道（先端 → 進める道 → 進めない道）。毎回作り直さず使い回す</summary>
        private readonly List<Vector2Int> previewChain = new List<Vector2Int>();
        /// <summary>効果音を鳴らした最後の目標（同じ目標では鳴らさない）</summary>
        private Vector2Int previewSeTarget = GridUtility.NoCell;
        /// <summary>今デコを薄くしているマス（ドラッグ・長押しの目標の近く）</summary>
        private readonly HashSet<Vector2Int> decoFadedCells = new HashSet<Vector2Int>();
        /// <summary>長押しの道が手前で止まった理由（離した時に案内を出す）</summary>
        private LongRoute.eStopReason longStopReason = LongRoute.eStopReason.None;

        /// <summary>頭が進めない状態か（何も進めない）</summary>
        private bool isStuck = false;
        /// <summary>進めない状態が変わった時の処理（true で知らせを出す）</summary>
        private Action<bool> onStuckChangedAction = null;
        /// <summary>前回の経路の長さ（巻き戻しの判定に使う）</summary>
        private int lastCellCount = -1;

        /// <summary>長押しの道が手前で止まった理由（止まらなければ None）</summary>
        public LongRoute.eStopReason LongStopReason => longStopReason;

        /// <summary>マップデータ</summary>
        public MapData MapData => mapData;
        /// <summary>テーマ画像</summary>
        public ThemeSprites Sprites => sprites;
        /// <summary>経路</summary>
        public PuzzlePath Path => path;
        /// <summary>Goal の子</summary>
        public CharacterData GoalCharacter => goalCharacter;

        /// <summary>
        /// 読み込みとブロック生成
        /// </summary>
        /// <param name="_generator"></param>
        /// <param name="_token"></param>
        /// <param name="_mapData"></param>
        /// <param name="_goalCharacter"></param>
        /// <param name="_playerCharacter"></param>
        public async UniTask<bool> InitAsync(MapGenerateManager _generator, CancellationToken _token = default, MapData _mapData = null, CharacterData _goalCharacter = null, CharacterData _playerCharacter = null)
        {
            generateManager = _generator;
            viewToken = _token;

            // マップデータ未指定なら一覧の先頭のマップ（TODO: ステージ選択の追加後に差し替え）
            mapData = _mapData != null ? _mapData : MapCsv.LoadFirstMap();
            blockPrefab = await ResourceManager.Instance.LoadAsync<Block>(ResourceManager.GetInGamePrefabPath("block"), _token);
            if (blockPrefab == null || mapData == null)
            {
                return false;
            }

            if (!isValidMap())
            {
                return false;
            }

            sprites = await ThemeSprites.LoadAsync(mapData.themeId, _token);
            if (sprites == null)
            {
                Debug.LogError($"[InGameMap] Theme sprites not found: {ResourceManager.GetThemeSpritePath(mapData.themeId, "*")}");
                return false;
            }

            // Goal は報酬の子がいなければマップごとにランダム
            goalCharacter = _goalCharacter ?? CharacterMaster.GetRandom();
            // TODO: 男の子は仮。Spine の ID 2 を借りている（CharacterMaster の既定）
            playerCharacter = _playerCharacter ?? CharacterMaster.Get(CharacterMaster.DefaultBoyId);
            build();
            return true;
        }

        /// <summary>
        /// 経路変更時の処理を設定
        /// </summary>
        /// <param name="_action"></param>
        public void SetOnPathChanged(Action _action)
        {
            onPathChangedAction = _action;
        }

        /// <summary>
        /// 画面下のお知らせの処理を設定（引数はローカライズのキー）
        /// </summary>
        /// <param name="_action"></param>
        public void SetOnMessage(Action<string> _action)
        {
            onMessageAction = _action;
        }

        /// <summary>
        /// クリア時の処理を設定
        /// </summary>
        /// <param name="_action"></param>
        public void SetOnCleared(Action _action)
        {
            onClearedAction = _action;
        }

        /// <summary>
        /// 多く戻る時の確認の処理を設定（引数は戻すマス。確認して OK なら ConfirmRewind を呼ぶ）
        /// </summary>
        /// <param name="_action"></param>
        public void SetOnRewindConfirm(Action<Vector2Int> _action)
        {
            onRewindConfirmAction = _action;
        }

        /// <summary>
        /// 多く戻る時に消える道を赤く出す（_isVisible で出す・消す）
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_isVisible"></param>
        public void SetRewindPreview(Vector2Int _cell, bool _isVisible)
        {
            foreach (Vector2Int cell in path.GetRewindCells(_cell))
            {
                Block block = getBlock(cell);
                if (block != null)
                {
                    block.SetRewindPreview(_isVisible);
                }
            }
        }

        /// <summary>
        /// 確認を済ませた巻き戻しを行う（もどった扱いにする）
        /// </summary>
        /// <param name="_cell"></param>
        public void ConfirmRewind(Vector2Int _cell)
        {
            int countBefore = path.Cells.Count;
            isRewindConfirmed = true;
            try
            {
                applyMove(_cell);
            }
            finally
            {
                isRewindConfirmed = false;
            }
            if (path.Cells.Count < countBefore)
            {
                hasRewound = true;
            }
        }

        /// <summary>
        /// タイトル画面の見本：歩くパグは隠し、ランダムな子を盤面のマスに置く（レア度 1〜_maxRarity の子だけ）
        /// </summary>
        /// <param name="_count"></param>
        /// <param name="_maxRarity"></param>
        public void ShowDemoCreatures(int _count, int _maxRarity)
        {
            // 走る速さ（px/秒）と、ぶつかる距離（パグの幅に対する割合）
            const float DemoRunSpeed = 100f;
            const float DemoBumpRate = 0.8f;

            markers.PlayerPug.gameObject.SetActive(false);

            var cells = new List<Vector2Int>();
            for (int x = 0; x < mapData.width; x++)
            {
                for (int y = 0; y < mapData.height; y++)
                {
                    eBlockType type = mapData.GetBlockType(x, y);
                    var cell = new Vector2Int(x, y);
                    if (type != eBlockType.Empty && type != eBlockType.Water && path.IndexOf(cell) < 0)
                    {
                        cells.Add(cell);
                    }
                }
            }

            var characters = new List<CharacterData>();
            foreach (CharacterData character in CharacterMaster.All)
            {
                if (character.Tier >= 1 && character.Tier <= _maxRarity)
                {
                    characters.Add(character);
                }
            }

            for (int i = 0; i < _count && cells.Count > 0 && characters.Count > 0; i++)
            {
                int cellIndex = UnityEngine.Random.Range(0, cells.Count);
                Vector2Int cell = cells[cellIndex];
                cells.RemoveAt(cellIndex);
                int characterIndex = UnityEngine.Random.Range(0, characters.Count);
                CharacterData character = characters[characterIndex];
                characters.RemoveAt(characterIndex);

                Block block = getBlock(cell);
                var go = new GameObject($"demo_{character.Id}", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(block.transform.parent, false);
                var rect = (RectTransform)go.transform;
                Vector2 size = CharacterSetting.Current.PlayerPugSize;
                UiFactory.SetFootRect(rect, size);
                rect.anchoredPosition = GetCellPosition(cell);
                CharacterUiSpine.Attach(go, character.Id);
                PugAura.Attach(rect, character.Tier, size.x);
                go.transform.SetSiblingIndex(block.transform.GetSiblingIndex() + 1);
                PugWanderer wanderer = go.AddComponent<PugWanderer>();
                wanderer.Setup(IsStandablePosition, GetBlockAtPosition, DemoRunSpeed, size.x * DemoBumpRate);
                wanderer.Begin();
            }
        }

        /// <summary>
        /// マップの座標の位置にあるブロック（空きマス・盤面の外は null）
        /// </summary>
        /// <param name="_position"></param>
        public Block GetBlockAtPosition(Vector2 _position)
        {
            Vector2Int cell = layout.CellAt(_position);
            return mapData.IsInside(cell.x, cell.y) ? getBlock(cell) : null;
        }

        /// <summary>
        /// マップの座標の位置に立てるか（空きマス・水・盤面の外は false）
        /// </summary>
        /// <param name="_position"></param>
        public bool IsStandablePosition(Vector2 _position)
        {
            Vector2Int cell = layout.CellAt(_position);
            if (!mapData.IsInside(cell.x, cell.y))
            {
                return false;
            }
            eBlockType type = mapData.GetBlockType(cell.x, cell.y);
            return type != eBlockType.Empty && type != eBlockType.Water;
        }

#if UNITY_EDITOR
        /// <summary>
        /// 設計した経路どおりに Goal まで進める（デバッグ用、クリア演出も通常どおり）
        /// </summary>
        public void DebugSolve()
        {
            debugTools.Solve(mapData, path, applyMove, refreshPath);
        }
#endif

        /// <summary>
        /// 押した場所の種類（経路上なら巻き戻し、次に進めるマスなら進めてドラッグ開始）
        /// </summary>
        /// <param name="_screenPosition"></param>
        /// <param name="_camera"></param>
        public ePressTarget GetPressTarget(Vector2 _screenPosition, Camera _camera)
        {
            int countBefore = path.Cells.Count;
            ePressTarget target = pathInput.GetPressTarget(_screenPosition, _camera);
            // 押して経路が短くなった＝もどった（ドラッグの1マス戻しはここを通らないので数えない）
            if (path.Cells.Count < countBefore)
            {
                hasRewound = true;
            }
            return target;
        }

        /// <summary>
        /// 指を離してから経路をもどしたか（もどらずクリアのミッション）
        /// </summary>
        public bool HasRewound => hasRewound;

        /// <summary>
        /// 画面上の位置にあるマス（見えているブロックの上面）
        /// </summary>
        /// <param name="_screenPosition"></param>
        /// <param name="_camera"></param>
        /// <param name="_cell"></param>
        public bool TryGetCellAt(Vector2 _screenPosition, Camera _camera, out Vector2Int _cell)
        {
            _cell = GridUtility.NoCell;
            return picker.ToLocal(_screenPosition, _camera, out Vector2 local) && picker.TryGetCell(local, out _cell);
        }

        /// <summary>
        /// 長押しの目標にできるマスか（通れる地形、または入れるゴール）
        /// </summary>
        /// <param name="_cell"></param>
        public bool CanLongTarget(Vector2Int _cell)
        {
            if (!mapData.IsInside(_cell.x, _cell.y))
            {
                return false;
            }

            eBlockType type = mapData.GetBlockType(_cell.x, _cell.y);
            if (type == eBlockType.Goal)
            {
                return canReachGoal(_cell);
            }
            return BlockTypeUtility.IsWalkable(type);
        }

        /// <summary>
        /// Goal のマスか
        /// </summary>
        /// <param name="_cell"></param>
        public bool IsGoalCell(Vector2Int _cell)
        {
            return mapData.GetBlockType(_cell.x, _cell.y) == eBlockType.Goal;
        }

        /// <summary>
        /// Goal まで道を作って、その道のマス数で入れるか（今の経路のマス数に、道のマスを足して数える）
        /// </summary>
        /// <param name="_goal"></param>
        private bool canReachGoal(Vector2Int _goal)
        {
            // 同じフレーム・同じ経路の間は計算し直さない（長押し中に毎フレーム呼ばれるため）
            if (goalReachFrame == Time.frameCount && goalReachCell == _goal && goalReachHead == path.Head && goalReachMoves == path.MoveCount)
            {
                return goalReachValue;
            }
            LongRoute.RouteCandidate route = LongRoute.PlanBestRoute(mapData, path, _goal, null, true);
            goalReachFrame = Time.frameCount;
            goalReachCell = _goal;
            goalReachHead = path.Head;
            goalReachMoves = path.MoveCount;
            goalReachValue = route != null && path.MoveCount + route.Cells.Count - 1 >= path.RequiredMoveCount;
            return goalReachValue;
        }

        /// <summary>Goal に入れるかの計算の結果（canReachGoal の一時保存）</summary>
        private int goalReachFrame = -1;
        private Vector2Int goalReachCell = Vector2Int.zero;
        private Vector2Int goalReachHead = Vector2Int.zero;
        private int goalReachMoves = -1;
        private bool goalReachValue = false;

        /// <summary>
        /// 操作の円の半径（マス数）。マップの中心から角までの距離に余白を足し、設定の倍率をかける
        /// </summary>
        public float DragAreaRadiusCells
        {
            get
            {
                UserControlSetting setting = UserControlSetting.Current;
                float halfDiagonal = Mathf.Sqrt(Mathf.Pow(mapData.width - 1, 2) + Mathf.Pow(mapData.height - 1, 2)) * 0.5f;
                return (halfDiagonal + setting.DragAreaMarginCells) * setting.DragAreaScale;
            }
        }

        /// <summary>
        /// 指がマップの中心から操作の円（DragAreaRadiusCells マス）の中にあるか
        /// </summary>
        /// <param name="_screenPosition"></param>
        /// <param name="_camera"></param>
        public bool IsInDragArea(Vector2 _screenPosition, Camera _camera)
        {
            if (!picker.ToLocal(_screenPosition, _camera, out Vector2 local))
            {
                return false;
            }
            return local.magnitude <= DragAreaRadiusCells * MapLayout.CellDistance;
        }

        /// <summary>
        /// 長押しの目標を指の位置から探す（範囲は DragAreaRadiusCells）。進むモードか戻すモードのどちらかに限れる
        /// </summary>
        /// <param name="_screenPosition"></param>
        /// <param name="_camera"></param>
        /// <param name="_allowForward"></param>
        /// <param name="_allowRewind"></param>
        /// <param name="_cell"></param>
        /// <param name="_isRewind"></param>
        public bool TryFindLongTarget(Vector2 _screenPosition, Camera _camera, bool _allowForward, bool _allowRewind, out Vector2Int _cell, out bool _isRewind)
        {
            _cell = GridUtility.NoCell;
            _isRewind = false;
            if (!picker.ToLocal(_screenPosition, _camera, out Vector2 local) || path.IsCleared)
            {
                return false;
            }
            return tryFindNearest(local, DragAreaRadiusCells, _allowForward, _allowRewind, out _cell, out _isRewind);
        }

        /// <summary>
        /// 進むマスの候補（通れて、経路の外）
        /// </summary>
        /// <param name="_cell"></param>
        private bool isForwardCandidate(Vector2Int _cell)
        {
            // 経路の外にある、通れるマス（または入れるゴール）だけを目標にする。
            return path.IndexOf(_cell) < 0 && CanLongTarget(_cell);
        }

        /// <summary>
        /// 戻すマスの候補（経路上で戻せる）
        /// </summary>
        /// <param name="_cell"></param>
        private bool isRewindCandidate(Vector2Int _cell)
        {
            return path.IndexOf(_cell) >= 0 && path.GetRewindCount(_cell) > 0;
        }

        /// <summary>
        /// 指の位置から一番近い候補マス（マスの上面の中心で測る）。同じ距離なら戻すマスを優先
        /// </summary>
        /// <param name="_local"></param>
        /// <param name="_range"></param>
        /// <param name="_allowForward"></param>
        /// <param name="_allowRewind"></param>
        /// <param name="_cell"></param>
        /// <param name="_isRewind"></param>
        private bool tryFindNearest(Vector2 _local, float _range, bool _allowForward, bool _allowRewind, out Vector2Int _cell, out bool _isRewind)
        {
            _cell = GridUtility.NoCell;
            _isRewind = false;
            float maxDistance = _range * MapLayout.CellDistance;
            float bestDistance = float.MaxValue;
            const float Epsilon = 0.01f;

            for (int x = 0; x < mapData.width; x++)
            {
                for (int y = 0; y < mapData.height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    float distance = Vector2.Distance(_local, judgeTopCenter(cell));
                    if (distance > maxDistance)
                    {
                        continue;
                    }

                    bool isRewind = _allowRewind && isRewindCandidate(cell);
                    bool isForward = !isRewind && _allowForward && isForwardCandidate(cell);
                    if (!isRewind && !isForward)
                    {
                        continue;
                    }

                    bool isCloser = distance < bestDistance - Epsilon;
                    bool isSameAndRewind = Mathf.Abs(distance - bestDistance) <= Epsilon && isRewind && !_isRewind;
                    if (!isCloser && !isSameAndRewind)
                    {
                        continue;
                    }
                    bestDistance = distance;
                    _cell = cell;
                    _isRewind = isRewind;
                }
            }
            return _cell != GridUtility.NoCell;
        }

        /// <summary>
        /// 長押しの目標を変えて、道をハイライトする（目標より前は進む道、後ろは戻る道を赤く）
        /// </summary>
        /// <param name="_target"></param>
        public void PreviewLongTarget(Vector2Int _target, Vector2Int? _through, bool _isDrag = false)
        {
            clearPreview();
            isDragPreview = _isDrag;
            buildLongTarget(_target, _through);
            playPreviewSe(_target);
        }

        /// <summary>
        /// 長押しの目標の道を作る（ハイライトの元）
        /// </summary>
        /// <param name="_target"></param>
        /// <param name="_through"></param>
        private void buildLongTarget(Vector2Int _target, Vector2Int? _through)
        {
            longTarget = _target;
            if (path.IndexOf(_target) >= 0)
            {
                longStopReason = LongRoute.eStopReason.None;
                longRewind.AddRange(path.GetRewindCells(_target));
                applyRewindLines(_target);
                return;
            }
            // 指の下のマスを通る最短の道（無ければ先端から計算し直した道）。止まる所までを進める道にする
            LongRoute.RouteCandidate candidate = LongRoute.PlanBestRoute(mapData, path, _target, _through, IsGoalCell(_target));
            if (candidate == null)
            {
                longStopReason = LongRoute.eStopReason.NoRoute;
                applyForwardLines();
                return;
            }
            longForward.AddRange(LongRoute.TrimRoute(mapData, path, candidate.Cells, _target, out longStopReason, out _));
            longBlocked.AddRange(candidate.Cells.GetRange(longForward.Count, candidate.Cells.Count - longForward.Count));
            applyForwardLines();
        }

        /// <summary>
        /// 長押しの道を線で出す（進む道は緑、進めない道は黄色。線は前のマスへの線を、そのマスが持つ）
        /// </summary>
        private void applyForwardLines()
        {
            previewChain.Clear();
            previewChain.Add(path.Head);
            previewChain.AddRange(longForward);
            previewChain.AddRange(longBlocked);
            // 各マスが前と次の両方への線を持つ（片側だけだと、つなぎ目が途切れて見える）
            for (int i = 0; i < previewChain.Count; i++)
            {
                Vector2Int cell = previewChain[i];
                bool isBlocked = i > longForward.Count;
                Color color = isBlocked ? UserControlSetting.Current.BlockedColor : UserControlSetting.Current.PathColor;
                Vector2Int toPrevious = i > 0 ? previewChain[i - 1] - cell : Vector2Int.zero;
                Vector2Int toNext = i + 1 < previewChain.Count ? previewChain[i + 1] - cell : Vector2Int.zero;
                setPreviewLine(cell, color, toPrevious, toNext);
            }
        }

        /// <summary>
        /// 巻き戻しの道を線で出す（消える道は赤。目標は前への線だけ残し、消える側への線は出さない）
        /// </summary>
        /// <param name="_target"></param>
        private void applyRewindLines(Vector2Int _target)
        {
            IReadOnlyList<Vector2Int> cells = path.Cells;
            foreach (Vector2Int cell in longRewind)
            {
                int index = path.IndexOf(cell);
                // ワープで飛んだ所には線を引かない（通常の経路と同じ）
                Vector2Int toPrevious = path.IsWarpArrival(index) ? Vector2Int.zero : cells[index - 1] - cell;
                // 消える道の次のマスへの線も出す（前の線と組にして、つなぎ目を途切れさせない）
                Vector2Int toNext = index + 1 < cells.Count && !path.IsWarpArrival(index + 1) ? cells[index + 1] - cell : Vector2Int.zero;
                setPreviewLine(cell, UserControlSetting.Current.RewindColor, toPrevious, toNext);
            }
            int targetIndex = path.IndexOf(_target);
            Vector2Int targetPrevious = targetIndex > 0 && !path.IsWarpArrival(targetIndex) ? cells[targetIndex - 1] - _target : Vector2Int.zero;
            setPreviewLine(_target, UserControlSetting.Current.PathColor, targetPrevious, Vector2Int.zero);
        }

        /// <summary>
        /// 1マスに道の線を出す（後で ApplyCell で普通に戻す）
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_color"></param>
        /// <param name="_toPrevious"></param>
        /// <param name="_toNext"></param>
        private void setPreviewLine(Vector2Int _cell, Color _color, Vector2Int _toPrevious, Vector2Int _toNext)
        {
            Block block = getBlock(_cell);
            if (block == null)
            {
                return;
            }
            block.SetPreviewLine(_color, _toPrevious, _toNext);
            BlockColorSetting setting = BlockColorSetting.Current;
            block.SetPreviewTint(isDragPreview ? setting.DragTint : setting.LongPressTint);
            previewTouched.Add(_cell);
        }

        /// <summary>
        /// 出した道の線を、普通の経路の表示に戻す
        /// </summary>
        private void restorePreviewLines()
        {
            foreach (Vector2Int cell in previewTouched)
            {
                Block block = getBlock(cell);
                if (block != null)
                {
                    block.ClearPreviewLine();
                    block.SetPreviewTint(null);
                }
                blockView.ApplyCell(cell, path, mapData, hint);
            }
            previewTouched.Clear();
        }

        /// <summary>
        /// 今の予定（長押し・ドラッグで描いている道）で進むマス数
        /// </summary>
        public int PreviewMoveCount => longForward.Count;

        /// <summary>
        /// 長押しの道と印を消す
        /// </summary>
        public void ClearLongTarget()
        {
            clearPreview();
            previewSeTarget = GridUtility.NoCell;
            SetDecoFadeCenter(null);
        }

        /// <summary>
        /// 目標の近くのデコを薄くする（半径内のマス。外れたマスは元に戻す）
        /// </summary>
        /// <param name="_center"></param>
        public void SetDecoFadeCenter(Vector2Int? _center)
        {
            var next = new HashSet<Vector2Int>();
            if (_center.HasValue)
            {
                float radius = BlockColorSetting.Current.DecoFadeRadius;
                int reach = Mathf.CeilToInt(radius);
                for (int dy = -reach; dy <= reach; dy++)
                {
                    for (int dx = -reach; dx <= reach; dx++)
                    {
                        if (dx * dx + dy * dy <= radius * radius)
                        {
                            next.Add(new Vector2Int(_center.Value.x + dx, _center.Value.y + dy));
                        }
                    }
                }
            }
            foreach (Vector2Int cell in decoFadedCells)
            {
                if (!next.Contains(cell))
                {
                    blockView.SetDecoFaded(cell, false);
                }
            }
            foreach (Vector2Int cell in next)
            {
                if (!decoFadedCells.Contains(cell))
                {
                    blockView.SetDecoFaded(cell, true);
                }
            }
            decoFadedCells.Clear();
            decoFadedCells.UnionWith(next);
        }

        /// <summary>
        /// 予定の道と線を消す（効果音の目標は残す）
        /// </summary>
        private void clearPreview()
        {
            restorePreviewLines();
            longForward.Clear();
            longBlocked.Clear();
            longRewind.Clear();
        }

        /// <summary>
        /// 目標が変わった時に効果音を1回鳴らす（進む道がある時は進む音、戻す時は戻す音）
        /// </summary>
        /// <param name="_target"></param>
        private void playPreviewSe(Vector2Int _target)
        {
            if (_target == previewSeTarget)
            {
                return;
            }
            previewSeTarget = _target;

            bool isRewind = longRewind.Count > 0;
            if (!isRewind && longForward.Count == 0)
            {
                return;
            }
            moveSound.PlayPreview(isRewind, path.MoveCount + (isRewind ? 0 : longForward.Count));
        }

        /// <summary>
        /// 長押しを離した時：進む道なら進み、戻る道なら確認してから戻す
        /// </summary>
        public void CommitLongTarget()
        {
            var forward = new List<Vector2Int>(longForward);
            bool isRewind = longRewind.Count > 0;
            Vector2Int target = longTarget;
            ClearLongTarget();

            if (isRewind)
            {
                // 少ししか戻さない時は確認せずに戻す（多い時は確認する）
                if (path.GetRewindCount(target) <= UserControlSetting.Current.LongRewindNoConfirmCount)
                {
                    ConfirmRewind(target);
                }
                else
                {
                    onRewindConfirmAction?.Invoke(target);
                }
                return;
            }

            // 効果音は離した時に1回だけ鳴らす（ドラッグ中に鳴っている分と重ねない）
            bool wasGoalUnlocked = path.CanEnterGoal;
            int passedBefore = path.PassedCheckpointCount;
            eMoveResult lastResult = eMoveResult.None;
            foreach (Vector2Int cell in forward)
            {
                if (!path.CanAdvanceTo(cell))
                {
                    break;
                }
                eMoveResult result = applyMoveCell(cell, false);
                if (result == eMoveResult.None)
                {
                    break;
                }
                lastResult = result;
                if (result == eMoveResult.Cleared)
                {
                    break;
                }
            }
            if (lastResult != eMoveResult.None)
            {
                moveSound.Play(lastResult, path.MoveCount, !wasGoalUnlocked && path.CanEnterGoal, path.PassedCheckpointCount > passedBefore);
            }

            // 止まった理由を知らせる
            showStopReason(longStopReason);
        }

        /// <summary>止まった理由を画面下に知らせる（理由が無ければ何も出さない）</summary>
        /// <param name="_reason"></param>
        private void showStopReason(LongRoute.eStopReason _reason)
        {
            switch (_reason)
            {
                case LongRoute.eStopReason.Gate:
                    onMessageAction?.Invoke(MumuText.TOAST_GATE());
                    break;
                case LongRoute.eStopReason.Crumble:
                    onMessageAction?.Invoke(MumuText.TOAST_CRUMBLE());
                    break;
                case LongRoute.eStopReason.Key:
                    onMessageAction?.Invoke(MumuText.TOAST_STOP_KEY());
                    break;
                case LongRoute.eStopReason.Warp:
                    onMessageAction?.Invoke(MumuText.TOAST_STOP_WARP());
                    break;
                case LongRoute.eStopReason.OneWay:
                    onMessageAction?.Invoke(MumuText.TOAST_ONEWAY());
                    break;
                case LongRoute.eStopReason.Other:
                    onMessageAction?.Invoke(MumuText.TOAST_OBSTRUCT());
                    break;
                case LongRoute.eStopReason.NoRoute:
                    onMessageAction?.Invoke(MumuText.TOAST_NO_PATH());
                    break;
            }
        }

        /// <summary>
        /// ヒントを出す（設計した経路の一部。経路に乗ると普通の線になる）
        /// </summary>
        /// <param name="_useCount"></param>
        public void ShowHint(int _useCount)
        {
            hint = new HintPlan(HintPlan.GetDesignedPath(mapData), _useCount);
            refreshPath();
        }

        /// <summary>
        /// このマップで使える、ヒントの回数の上限
        /// </summary>
        public int HintMaxUses => HintPlan.GetMaxUses(HintPlan.GetDesignedPath(mapData).Length);

        /// <summary>
        /// 1つ前のマスへ戻せるか（クリア後・先端だけ・こわれた橋より前は戻せない）
        /// </summary>
        public bool CanUndo => !path.IsCleared && path.Cells.Count >= 2 && !path.IsRewindLocked(path.Cells[path.Cells.Count - 2]);

        /// <summary>
        /// 先端を1つ前のマスへ戻す（マスを直接押したのと同じ決まり・もどった扱い）
        /// </summary>
        public void UndoLastStep()
        {
            if (!CanUndo)
            {
                return;
            }
            int countBefore = path.Cells.Count;
            applyMove(path.Cells[path.Cells.Count - 2]);
            if (path.Cells.Count < countBefore)
            {
                hasRewound = true;
            }
        }

        /// <summary>
        /// 指の位置のマス（盤面の外なら false。水や空きマスの上でも、盤面の中ならそのマスを返す）
        /// </summary>
        /// <param name="_screenPosition"></param>
        /// <param name="_camera"></param>
        /// <param name="_cell"></param>
        public bool TryEstimateCellAt(Vector2 _screenPosition, Camera _camera, out Vector2Int _cell)
        {
            _cell = GridUtility.NoCell;
            if (!picker.ToLocal(_screenPosition, _camera, out Vector2 local))
            {
                return false;
            }
            _cell = picker.EstimateCell(local);
            return mapData.IsInside(_cell.x, _cell.y);
        }

        /// <summary>
        /// 指が _from から _to の方向へどれだけ進んだか（0 = _from の中心、1 = _to の中心）
        /// </summary>
        /// <param name="_screenPosition"></param>
        /// <param name="_camera"></param>
        /// <param name="_from"></param>
        /// <param name="_to"></param>
        /// <param name="_progress"></param>
        public bool TryGetDragProgress(Vector2 _screenPosition, Camera _camera, Vector2Int _from, Vector2Int _to, out float _progress)
        {
            _progress = 0f;
            if (!picker.ToLocal(_screenPosition, _camera, out Vector2 local))
            {
                return false;
            }
            Vector2 from = judgeTopCenter(_from);
            Vector2 axis = judgeTopCenter(_to) - from;
            if (axis.sqrMagnitude <= 0f)
            {
                return false;
            }
            _progress = Vector2.Dot(local - from, axis) / axis.sqrMagnitude;
            return true;
        }

        /// <summary>
        /// マスが盤面の中か
        /// </summary>
        /// <param name="_cell"></param>
        public bool IsInsideBoard(Vector2Int _cell)
        {
            return mapData.IsInside(_cell.x, _cell.y);
        }

        /// <summary>
        /// 指で描いた道を線で出す（先端の次から。止まる所までが緑、その先は黄色）。離した時に CommitLongTarget で進む
        /// </summary>
        /// <param name="_cells"></param>
        public void PreviewRoute(List<Vector2Int> _cells)
        {
            clearPreview();
            isDragPreview = true;
            if (_cells.Count == 0)
            {
                return;
            }
            Vector2Int target = _cells[_cells.Count - 1];
            longTarget = target;
            longForward.AddRange(LongRoute.TrimRoute(mapData, path, _cells, target, out longStopReason, out _));
            longBlocked.AddRange(_cells.GetRange(longForward.Count, _cells.Count - longForward.Count));
            applyForwardLines();
            playPreviewSe(target);
        }

        /// <summary>
        /// 描いた道が手前で止まるか（ギミックなどで、先のマスへは進めないか）
        /// </summary>
        /// <param name="_cells"></param>
        public bool IsRouteBlocked(List<Vector2Int> _cells)
        {
            if (_cells.Count == 0)
            {
                return false;
            }
            List<Vector2Int> forward = LongRoute.TrimRoute(mapData, path, _cells, _cells[_cells.Count - 1], out _, out _);
            return forward.Count < _cells.Count;
        }

        /// <summary>
        /// カメラを合わせる位置（経路の先端）
        /// </summary>
        public Vector2 GetFocusPosition()
        {
            return GetHeadPosition();
        }

        /// <summary>
        /// マップ全体の範囲（mapRoot の親の座標系）
        /// </summary>
        public Rect GetContentBounds()
        {
            Rect bounds = layout.ContentBounds(blockView.RingCells);
            Vector2 offset = ((RectTransform)mapRoot.transform).anchoredPosition;
            return new Rect(bounds.position + offset, bounds.size);
        }

        /// <summary>
        /// 経路の先端の上面の中心（mapRoot の親の座標系）
        /// </summary>
        public Vector2 GetHeadPosition()
        {
            return getTopFacePosition(path.Head) + ((RectTransform)mapRoot.transform).anchoredPosition;
        }

        /// <summary>
        /// マスの上面の中心（mapRoot の親の座標系。文字を出す場所に使う）
        /// </summary>
        /// <param name="_cell"></param>
        public Vector2 GetCellPosition(Vector2Int _cell)
        {
            return getTopFacePosition(_cell) + ((RectTransform)mapRoot.transform).anchoredPosition;
        }

        /// <summary>
        /// Goal の上面の中心（mapRoot の親の座標系）
        /// </summary>
        public Vector2 GetGoalPosition()
        {
            mapData.TryFindBlock(eBlockType.Goal, out Vector2Int goal);
            return getTopFacePosition(goal) + ((RectTransform)mapRoot.transform).anchoredPosition;
        }

        /// <summary>
        /// クリア時、走るパグを Goal へ向かう速さにする
        /// </summary>
        public void StartGoalWalk()
        {
            markers.PlayerPug.UseGoalSpeed();
        }

        /// <summary>
        /// 走るパグが先端に着いたか（パグがいなければ true）
        /// </summary>
        public bool IsPlayerArrived()
        {
            PlayerPug pug = markers.PlayerPug;
            return pug == null || pug.IsArrived;
        }

        /// <summary>
        /// クリア演出（MapClearSequence に任せる）
        /// </summary>
        /// <param name="_token"></param>
        public UniTask PlayClearAsync(CancellationToken _token)
        {
            return clearSequence.PlayAsync(markers.PlayerPug, _token);
        }

        /// <summary>
        /// マップデータの大きさと経路が正しいか
        /// </summary>
        private bool isValidMap()
        {
            if (!mapData.IsValidSize())
            {
                Debug.LogError($"[InGameMap] Invalid map data size: {mapData.width}x{mapData.height}");
                return false;
            }

            if (!mapData.ValidatePath(out string error))
            {
                Debug.LogError($"[InGameMap] Map path is invalid: {error}");
                return false;
            }
            return true;
        }

        /// <summary>
        /// 経路と表示の部品を作り、ブロックとマーカーを並べて経路を反映する
        /// </summary>
        private void build()
        {
            path = new PuzzlePath(mapData);
            layout = new MapLayout(mapData);
            picker = new TilePicker(layout, mapData, (RectTransform)mapRoot.transform, getBlock);
            refusal = new RefusalFeedback(getBlock, _msg => onMessageAction?.Invoke(_msg));
            pathInput = new MapPathInput(picker, refusal, mapData, path, applyMove);

            blockView = new MapBlockView(layout);
            blockView.Create(blockPrefab, generateManager, mapData);
            checkpointPugIds = pickCheckpointPugIds(path.Checkpoints.Count);
            blockView.ApplyMap(mapData, sprites, path.Checkpoints, checkpointPugIds);
            blockView.ApplyBasePath(mapData);
            markers.Create(mapRoot.transform, playerCharacter, path, getBlock);
            refreshPath();
        }

        /// <summary>
        /// チェックポイントのパグの ID を、重ならないようにマップごとに選ぶ
        /// </summary>
        /// <param name="_count"></param>
        private List<int> pickCheckpointPugIds(int _count)
        {
            var pool = new List<int>();
            for (int id = BlockCheckpointStar.CheckpointPugFirstId; id <= BlockCheckpointStar.CheckpointPugLastId; id++)
            {
                pool.Add(id);
            }

            var result = new List<int>();
            for (int i = 0; i < _count; i++)
            {
                int index = UnityEngine.Random.Range(0, pool.Count);
                result.Add(pool[index]);
                pool.RemoveAt(index);
            }
            return result;
        }

        /// <summary>
        /// 通る順 _order 番目（0 から）のチェックポイントのパグの ID
        /// </summary>
        /// <param name="_order"></param>
        public int GetCheckpointPugId(int _order)
        {
            return checkpointPugIds[_order];
        }

        /// <summary>
        /// マスのブロック
        /// </summary>
        /// <param name="_cell"></param>
        private Block getBlock(Vector2Int _cell)
        {
            return blockView.Get(_cell);
        }

        /// <summary>
        /// マスの上面の中心（mapRoot の座標系）
        /// </summary>
        /// <param name="_cell"></param>
        private Vector2 getTopFacePosition(Vector2Int _cell)
        {
            return layout.TopFacePosition(_cell);
        }

        /// <summary>
        /// 指の距離を測るマスの中心（ブロック画像の上面の中心。持ち上がっていれば高い位置）
        /// </summary>
        /// <param name="_cell"></param>
        private Vector2 judgeTopCenter(Vector2Int _cell)
        {
            return layout.JudgeTopCenter(_cell);
        }

        /// <summary>
        /// 経路を表示に反映する（こわれた橋の知らせ・ブロック・マーカー・変更の通知）
        /// </summary>
        private void refreshPath()
        {
            // 初めて橋が壊れた時だけ知らせる
            int lockedIndex = path.LockedIndex;
            if (lockedIndex > lastLockedIndex && !isCrumbleNotified)
            {
                isCrumbleNotified = true;
                onMessageAction?.Invoke(MumuText.TOAST_CRUMBLE());
            }
            if (lockedIndex > lastLockedIndex)
            {
                CommonUtility.PlaySe(eSe.CrackWood);
            }
            lastLockedIndex = lockedIndex;

            // 道が短くなった＝巻き戻した（1つ戻す・ドラッグ・Long Press のどれでも）
            bool rewound = lastCellCount >= 0 && path.Cells.Count < lastCellCount;
            lastCellCount = path.Cells.Count;

            blockView.ApplyPath(path, mapData, hint);
            refreshFrames(rewound);
            markers.Refresh(path, getTopFacePosition);
            onPathChangedAction?.Invoke();
        }

        /// <summary>
        /// 進めない状態の知らせを受け取る（true で知らせを出す。false で消す）
        /// </summary>
        /// <param name="_action"></param>
        public void SetOnStuckChanged(Action<bool> _action)
        {
            onStuckChangedAction = _action;
            // 登録の前に進めない状態になっていた時も、今の状態を知らせる
            if (isStuck)
            {
                onStuckChangedAction?.Invoke(true);
            }
        }

        /// <summary>頭の隣のマスの枠の色（refreshFrames で使い回す）</summary>
        private readonly Dictionary<Vector2Int, Color> nextColors = new Dictionary<Vector2Int, Color>();

        /// <summary>
        /// 頭の枠（次に進める黄色・進めない赤）と、仕掛けの枠（緑）を決める。何も進めなければ進めない状態を知らせる
        /// </summary>
        private void refreshFrames(bool _rewound)
        {
            bool cleared = path.IsCleared;
            Vector2Int head = path.Head;
            nextColors.Clear();
            bool hasNext = false;
            if (!cleared)
            {
                foreach (Vector2Int direction in GridUtility.Directions4)
                {
                    Vector2Int next = head + direction;
                    if (!mapData.IsInside(next.x, next.y))
                    {
                        continue;
                    }
                    if (path.CanAdvanceTo(next))
                    {
                        nextColors[next] = UserControlSetting.Current.NextStepColor;
                        hasNext = true;
                    }
                    else if (path.IndexOf(next) < 0 && mapData.GetBlockType(next.x, next.y) != eBlockType.Empty)
                    {
                        nextColors[next] = UserControlSetting.Current.NextStepBlockedColor;
                    }
                }
            }

            // 進めない時は、自分の道の上で隣にあるマス（直前の一手で来たマスは除く）も赤く出す
            if (!cleared && !hasNext)
            {
                int headIndex = path.IndexOf(head);
                foreach (Vector2Int direction in GridUtility.Directions4)
                {
                    Vector2Int next = head + direction;
                    int nextIndex = path.IndexOf(next);
                    if (mapData.IsInside(next.x, next.y) && nextIndex >= 0 && nextIndex != headIndex - 1)
                    {
                        nextColors[next] = UserControlSetting.Current.NextStepBlockedColor;
                    }
                }
            }

            for (int x = 0; x < mapData.width; x++)
            {
                for (int y = 0; y < mapData.height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    Block block = getBlock(cell);
                    if (block == null)
                    {
                        continue;
                    }
                    if (nextColors.TryGetValue(cell, out Color nextColor))
                    {
                        block.SetHighlight(true, nextColor);
                    }
                    else if (!cleared && path.IndexOf(cell) < 0 && isInteractable(cell))
                    {
                        block.SetHighlight(true, UserControlSetting.Current.InteractableColor);
                    }
                    else
                    {
                        block.SetHighlight(false);
                    }
                }
            }

            // 進めない（頭の隣に進めるマスが無い）状態の知らせ。進めない間は出し続ける
            bool stuck = !cleared && !hasNext;
            if (stuck != isStuck)
            {
                isStuck = stuck;
                onStuckChangedAction?.Invoke(stuck);
            }
            else if (stuck && _rewound)
            {
                // 巻き戻した後もまだ進めない：案内を出し直す
                onStuckChangedAction?.Invoke(true);
            }

            // 進めない時は、道以外のブロックと枠を薄くしてデコを隠し、道を赤くする
            for (int x = 0; x < mapData.width; x++)
            {
                for (int y = 0; y < mapData.height; y++)
                {
                    var cell = new Vector2Int(x, y);
                    Block block = getBlock(cell);
                    if (block != null)
                    {
                        block.SetStuckLook(stuck, path.IndexOf(cell) >= 0);
                    }
                }
            }
            blockView.ApplyRingStuckLook(stuck);
        }

        /// <summary>
        /// 鍵・スイッチ・ワープの入口で、まだ通っていないマス（仕掛けの枠を出す）
        /// </summary>
        /// <param name="_cell"></param>
        private bool isInteractable(Vector2Int _cell)
        {
            IReadOnlyList<eBlockSubType> subTypes = mapData.GetBlockSubTypes(_cell.x, _cell.y);
            for (int i = 0; i < subTypes.Count; i++)
            {
                eBlockSubType subType = subTypes[i];
                if (GimmickUtility.IsKey(subType) || GimmickUtility.IsSwitch(subType) || GimmickUtility.IsWarpIn(subType))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// 持っているカギの数
        /// </summary>
        private int countKeys()
        {
            int count = 0;
            for (int color = 0; color < GimmickUtility.ColorCount; color++)
            {
                if (path.HasKey(color))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// 初めて拾ったカギの色があるか（色ごとに1回だけ知らせる。スイッチは含めない）
        /// </summary>
        private bool markNewKeyColors()
        {
            bool isNew = false;
            foreach (Vector2Int cell in path.Cells)
            {
                eBlockSubType key = GimmickUtility.GetKey(mapData.GetBlockSubTypes(cell.x, cell.y));
                if (key != eBlockSubType.None && notifiedKeyColors.Add(GimmickUtility.GetColorIndex(key)))
                {
                    isNew = true;
                }
            }
            return isNew;
        }

        /// <summary>
        /// 進んだ時の鍵・扉・ワープの効果音
        /// </summary>
        /// <param name="_result"></param>
        /// <param name="_keysBefore"></param>
        private void playGimmickSound(eMoveResult _result, int _keysBefore)
        {
            if (_result != eMoveResult.Added)
            {
                return;
            }

            if (countKeys() > _keysBefore)
            {
                CommonUtility.PlaySe(eSe.KeyGet);
                if (markNewKeyColors())
                {
                    onMessageAction?.Invoke(MumuText.TOAST_KEY());
                }
            }
            Vector2Int head = path.Head;
            foreach (eBlockSubType subType in mapData.GetBlockSubTypes(head.x, head.y))
            {
                if (GimmickUtility.IsGate(subType))
                {
                    CommonUtility.PlaySe(eSe.GateOpen);
                    break;
                }
            }
            if (path.IsWarpArrival(path.Cells.Count - 1))
            {
                CommonUtility.PlaySe(eSe.Warp);
            }
            playChestSound(head);
        }

        /// <summary>
        /// 宝箱を拾った時の音（種類ごと。続けて拾うと連続音）
        /// </summary>
        /// <param name="_head"></param>
        private void playChestSound(Vector2Int _head)
        {
            eBlockSubType treasure = GimmickUtility.GetTreasure(mapData.GetBlockSubTypes(_head.x, _head.y));
            if (treasure == eBlockSubType.None)
            {
                return;
            }

            bool isCombo = Time.unscaledTime - lastChestTime < ChestComboWindow;
            lastChestTime = Time.unscaledTime;
            chestCombo = isCombo ? chestCombo + 1 : 1;
            spawnChestPopups(_head);
            if (isCombo)
            {
                CommonUtility.PlaySe(eSe.ChestCombo);
            }
            else if (treasure == eBlockSubType.Treasure1)
            {
                CommonUtility.PlaySe(eSe.ChestWood);
            }
            else if (treasure == eBlockSubType.Treasure2)
            {
                CommonUtility.PlaySe(eSe.ChestSilver);
            }
            else
            {
                CommonUtility.PlaySe(eSe.ChestGold);
            }
        }

        /// <summary>
        /// 拾ったほね（+N）と、続けて拾った数（x2・x3…）を宝箱の上に出す
        /// </summary>
        /// <param name="_cell"></param>
        private void spawnChestPopups(Vector2Int _cell)
        {
            if (mapRoot == null)
            {
                return;
            }
            Transform parent = mapRoot.transform.parent;
            Vector2 position = GetCellPosition(_cell);
            FloatText.Spawn(parent, position, "+" + path.BonesAt(_cell), BonePopColor, viewToken);
            if (chestCombo >= 2)
            {
                FloatText.Spawn(parent, position + new Vector2(0f, ComboOffsetY), "x" + chestCombo, ComboPopColor, viewToken);
            }
        }

        /// <summary>
        /// 指定マスへ進む・巻き戻して表示と効果音に反映
        /// </summary>
        /// <param name="_cell"></param>
        private eMoveResult applyMove(Vector2Int _cell)
        {
            return applyMoveCell(_cell, true);
        }

        /// <summary>
        /// 指定マスへ進む・巻き戻し（_isMoveSeEnabled が false なら進む・戻す効果音は鳴らさない）
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_isMoveSeEnabled"></param>
        private eMoveResult applyMoveCell(Vector2Int _cell, bool _isMoveSeEnabled)
        {
            // 多く戻る時は、確認が済むまで動かさない
            if (!isRewindConfirmed && path.GetRewindCount(_cell) > UserControlSetting.Current.RewindConfirmCount)
            {
                onRewindConfirmAction?.Invoke(_cell);
                return eMoveResult.None;
            }

            bool wasGoalUnlocked = path.CanEnterGoal;
            int passedCheckpoints = path.PassedCheckpointCount;
            int keysBefore = countKeys();

            eMoveResult result = path.MoveTo(_cell);
            if (result == eMoveResult.None)
            {
                // こわれた橋より前を押した時も知らせる
                if (path.IsRewindLocked(_cell))
                {
                    refusal.CheckGimmick(_cell, path);
                }
                return result;
            }

            refusal.Reset();
            refreshPath();
            if (_isMoveSeEnabled)
            {
                moveSound.Play(result, path.MoveCount, !wasGoalUnlocked && path.CanEnterGoal, path.PassedCheckpointCount > passedCheckpoints);
            }
            playGimmickSound(result, keysBefore);

            if (result == eMoveResult.Cleared)
            {
                onClearedAction?.Invoke();
            }
            return result;
        }
    }
}
