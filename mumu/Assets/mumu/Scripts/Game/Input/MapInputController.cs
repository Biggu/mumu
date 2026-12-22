using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// マップの操作。長押し（目標を選んで離す）と、ドラッグ（先端を押して指で道を描き、離して進む）
    /// </summary>
    public class MapInputController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler
    {
        private const int NoPointer = int.MinValue;

        private MapViewController view = null;
        private InGameMap map = null;
        private Camera eventCamera = null;

        /// <summary>入力を受け付けるか</summary>
        private bool isInputEnabled = true;
        /// <summary>目標の印（GameView から渡す。進むは緑、戻すは赤）</summary>
        private RectTransform longTargetMarker = null;
        /// <summary>目標の印の画像（最初に使う時に取る）</summary>
        private Image longTargetImage = null;

        /// <summary>長押しで目標を選んでいるか（指の移動で目標が動く）</summary>
        private bool isLongDistance = false;
        /// <summary>長押しで目標を選んでいる指</summary>
        private int longPointerId = NoPointer;
        /// <summary>長押しの目標を選ぶ指の位置（画面）</summary>
        private Vector2 longScreenPosition = Vector2.zero;
        /// <summary>直前に長押しの目標にしたマス（変わった時だけ道を計算する）</summary>
        private Vector2Int longPreviewCell = Vector2Int.zero;
        private bool hasLongPreview = false;
        /// <summary>長押しで押した時に決めた目標（指を動かしても変えない）</summary>
        private Vector2Int longTargetCell = Vector2Int.zero;
        private bool hasLongTargetCell = false;
        /// <summary>直前に道を作った時の、指の下のマス（変わった時だけ作り直す）</summary>
        private Vector2Int? longPreviewThrough = null;
        /// <summary>長押しが巻き戻しだけのモードか</summary>
        private bool isLongRewindOnly = false;

        /// <summary>ドラッグの操作で、指で道を描いているか</summary>
        private bool isManual = false;
        /// <summary>道を描いている指</summary>
        private int manualPointerId = NoPointer;
        /// <summary>指で描いた道（先端の次から。指が通ったマス）</summary>
        private readonly List<Vector2Int> manualRoute = new List<Vector2Int>();
        /// <summary>指が経路の上（戻る側）にあるか。戻る時は長押しと同じく道を自動で探す</summary>
        private bool isManualRewind = false;
        /// <summary>隣のマスの向き（上下左右）</summary>
        private static readonly Vector2Int[] stepDirections = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
        /// <summary>1回の動きで進む（戻る）最大のマス数</summary>
        private const int MaxStepsPerMove = 100;
        /// <summary>描いている指の画面上の位置（目標の印をここに置く）</summary>
        private Vector2 manualScreenPosition = Vector2.zero;

        /// <summary>操作の円（ドラッグ・長押しの間だけ出す）</summary>
        private Image dragArea = null;
        /// <summary>操作の円の RectTransform</summary>
        private RectTransform dragAreaRect = null;
        /// <summary>操作の円のフェードを付ける部品</summary>
        private CanvasGroup dragAreaGroup = null;
        /// <summary>操作の円の出る・消える時間（秒）</summary>
        private const float DragAreaAnimSeconds = 0.2f;
        /// <summary>操作の円の出具合（0 = 消えている、1 = 出ている）</summary>
        private float dragAreaRate = 0f;
        /// <summary>ドラッグで描く線（先端から指まで）の画像</summary>
        private Image dragLineImage = null;
        /// <summary>ドラッグで描く線の RectTransform</summary>
        private RectTransform dragLineRect = null;
        /// <summary>Setup が終わったか（終わるまで Update を動かさない）</summary>
        private bool isSetup = false;

        /// <summary>
        /// 操作対象を設定
        /// </summary>
        /// <param name="_view"></param>
        /// <param name="_map"></param>
        /// <param name="_longTargetMarker"></param>
        /// <param name="_dragArea"></param>
        /// <param name="_dragLine"></param>
        /// <param name="_mapRoot"></param>
        public void Setup(MapViewController _view, InGameMap _map, RectTransform _longTargetMarker, Image _dragArea, Image _dragLine, Transform _mapRoot)
        {
            view = _view;
            map = _map;
            longTargetMarker = _longTargetMarker;
            longTargetImage = null;
            dragArea = _dragArea;
            dragAreaRect = _dragArea.rectTransform;
            dragAreaGroup = _dragArea.gameObject.GetOrAddComponent<CanvasGroup>();
            // 円の中心をマップに合わせるため、MapGenerateManager の下に置く
            if (_dragArea.rectTransform.parent != _mapRoot)
            {
                Debug.LogError("[MapInputController] Drag Area は Map Generate Manager の下に置いてください");
            }
            dragLineImage = _dragLine;
            dragLineRect = _dragLine.rectTransform;
            dragLineRect.anchorMin = new Vector2(0.5f, 0.5f);
            dragLineRect.anchorMax = new Vector2(0.5f, 0.5f);
            // 線は先端の点から伸ばすので、左の端を軸にする
            dragLineRect.pivot = new Vector2(0f, 0.5f);
            _dragLine.raycastTarget = false;
            _dragLine.gameObject.SetActiveIfChanged(false);
            if (_dragLine.rectTransform.parent != _mapRoot)
            {
                Debug.LogError("[MapInputController] Drag Line は Map Generate Manager の下に置いてください");
            }
            if (_longTargetMarker == null)
            {
                Debug.LogError("[MapInputController] Long Target Marker が未設定です（GameView の Inspector で設定してください）");
            }
            isSetup = true;
        }

        /// <summary>
        /// 入力の有効・無効（無効にすると操作中の指も解除）
        /// </summary>
        /// <param name="_isEnabled"></param>
        public void SetInputEnabled(bool _isEnabled)
        {
            isInputEnabled = _isEnabled;
            if (!_isEnabled)
            {
                resetPointers();
            }
        }

        /// <summary>
        /// 長押しの目標を毎フレーム更新する
        /// </summary>
        private void Update()
        {
            if (!isSetup)
            {
                return;
            }
            updateLongPress();
            updateDragArea();
            updateDragLine();
        }

        /// <summary>
        /// ドラッグで道を描いている間、先端（描いた道の最後のマス）から指まで線を出す
        /// </summary>
        private void updateDragLine()
        {
            if (!isManual)
            {
                dragLineImage.gameObject.SetActiveIfChanged(false);
                return;
            }

            Vector2Int last = manualRoute.Count > 0 ? manualRoute[manualRoute.Count - 1] : map.Path.Head;
            Vector2 start = map.GetCellPosition(last);
            Vector2 end = view.ScreenToContentPosition(manualScreenPosition, eventCamera);
            Vector2 delta = end - start;
            float length = delta.magnitude;
            // 止まっている道の先（黄色）へは、指の線を出さない
            bool isStuck = manualRoute.Count > 0 && map.IsRouteBlocked(manualRoute);

            UserControlSetting setting = UserControlSetting.Current;
            dragLineImage.gameObject.SetActiveIfChanged(length > 0f && !isStuck);
            dragLineImage.color = setting.DragLineColor;
            dragLineRect.anchoredPosition = start;
            dragLineRect.sizeDelta = new Vector2(length, setting.DragLineThickness);
            dragLineRect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// 操作の円を、ドラッグ・長押しの間だけマップの中心に出す（大きさはマスの数から）
        /// </summary>
        private void updateDragArea()
        {
            // Setup の前（マップの読み込み中）は何もしない
            if (map == null)
            {
                return;
            }
            bool isActive = isLongDistance || isManual;
            dragAreaRate = Mathf.MoveTowards(dragAreaRate, isActive ? 1f : 0f, Time.unscaledDeltaTime / DragAreaAnimSeconds);
            if (isActive)
            {
                dragArea.gameObject.SetActiveIfChanged(true);
            }
            if (dragAreaRate <= 0f)
            {
                dragArea.gameObject.SetActiveIfChanged(false);
                return;
            }

            float diameter = map.DragAreaRadiusCells * 2f * MapLayout.CellDistance;
            dragAreaRect.anchoredPosition = Vector2.zero;
            dragAreaRect.sizeDelta = new Vector2(diameter, diameter);
            // 出る時は 0 → 1 に広がってフェードイン、消える時はその逆
            dragAreaRect.localScale = Vector3.one * dragAreaRate;
            dragAreaGroup.alpha = dragAreaRate;
        }

        /// <summary>
        /// 押下（操作中の2本目以降の指は無視する）
        /// </summary>
        /// <param name="_eventData"></param>
        public void OnPointerDown(PointerEventData _eventData)
        {
            if (view == null || map == null || !isInputEnabled || _eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            // 操作中に来た2本目以降の指は無視する（操作は最初の指のまま）
            if (isLongDistance || isManual)
            {
                return;
            }

            eventCamera = _eventData.pressEventCamera;

            // 先端を押したら指で道を描く（円の中の時だけ）。それ以外は円の中で長押し
            if (isNearHead(_eventData.position) && map.IsInDragArea(_eventData.position, eventCamera))
            {
                startManual(_eventData.pointerId, _eventData.position);
            }
            else
            {
                beginLongPressInput(_eventData.pointerId, _eventData.position);
            }
        }

        /// <summary>
        /// ドラッグ判定のしきい値を無効化
        /// </summary>
        /// <param name="_eventData"></param>
        public void OnInitializePotentialDrag(PointerEventData _eventData)
        {
            _eventData.useDragThreshold = false;
        }

        /// <summary>
        /// ドラッグ（長押しの目標選び、または指で道を描く）
        /// </summary>
        /// <param name="_eventData"></param>
        public void OnDrag(PointerEventData _eventData)
        {
            if (!isInputEnabled)
            {
                return;
            }

            if (isLongDistance && _eventData.pointerId == longPointerId)
            {
                longScreenPosition = _eventData.position;
                return;
            }

            if (isManual && _eventData.pointerId == manualPointerId)
            {
                updateManual(_eventData.position);
            }
        }

        /// <summary>
        /// 指を離した：長押しは目標へ進む／戻す。描いた道は進む（盤面の外で取り消した時は何もしない）
        /// </summary>
        /// <param name="_eventData"></param>
        public void OnPointerUp(PointerEventData _eventData)
        {
            if (!isInputEnabled)
            {
                return;
            }

            if (isLongDistance && _eventData.pointerId == longPointerId)
            {
                finishLongDistance();
            }
            if (isManual && _eventData.pointerId == manualPointerId)
            {
                finishManual();
            }

        }

        /// <summary>
        /// 無効化時に入力状態をリセット
        /// </summary>
        private void OnDisable()
        {
            if (map != null)
            {
                resetPointers();
            }
        }

        /// <summary>
        /// 指の状態を初期化（描いている道・長押しは取り消す）
        /// </summary>
        private void resetPointers()
        {
            if (isLongDistance)
            {
                cancelLongDistance();
            }
            if (isManual)
            {
                cancelManual();
            }
        }

        /// <summary>
        /// 長押しの操作：ブロックの近くを押したら、目標を選ぶ長押しを始める
        /// </summary>
        /// <param name="_pointerId"></param>
        /// <param name="_position"></param>
        private void beginLongPressInput(int _pointerId, Vector2 _position)
        {
            if (!map.IsInDragArea(_position, eventCamera))
            {
                return;
            }
            startLongDistance(_pointerId, _position);
        }

        /// <summary>
        /// 押した場所が先端の近く（DragStartRange マス以内。1 = 先端のマスだけ）か
        /// </summary>
        /// <param name="_position"></param>
        private bool isNearHead(Vector2 _position)
        {
            if (map.Path.IsCleared || !map.TryEstimateCellAt(_position, eventCamera, out Vector2Int cell))
            {
                return false;
            }
            Vector2Int head = map.Path.Head;
            int range = UserControlSetting.Current.DragStartRange;
            return Mathf.Max(Mathf.Abs(cell.x - head.x), Mathf.Abs(cell.y - head.y)) < range;
        }


        /// <summary>
        /// 長押しの目標を選び始める（指を離すまで目標を変えられる）
        /// </summary>
        /// <param name="_pointerId"></param>
        /// <param name="_position"></param>
        private void startLongDistance(int _pointerId, Vector2 _position)
        {
            isLongDistance = true;
            longPointerId = _pointerId;
            longScreenPosition = _position;
            hasLongTargetCell = false;
            longPreviewThrough = null;

            // 開始時に進む／戻すのどちらの操作かを固定する
            if (map.TryFindLongTarget(_position, eventCamera, true, true, out _, out bool isRewind))
            {
                isLongRewindOnly = isRewind;
            }
            else
            {
                isLongRewindOnly = false;
            }
            updateLongTarget(_position);
        }

        /// <summary>
        /// Long Press モード中は、指の位置に合わせて目標を更新する
        /// </summary>
        private void updateLongPress()
        {
            if (!isInputEnabled || view == null || map == null || !isLongDistance)
            {
                return;
            }
            updateLongTarget(longScreenPosition);
        }

        /// <summary>
        /// 長押しの目標を、指に一番近い候補のマスに合わせる。指から一番近いブロックが範囲の外に出たら取り消す
        /// </summary>
        /// <param name="_screenPosition"></param>
        private void updateLongTarget(Vector2 _screenPosition)
        {
            if (!map.IsInDragArea(_screenPosition, eventCamera))
            {
                hasLongTargetCell = false;
                clearLongPreview();
                return;
            }

            // 進むモードか戻すモードのどちらかに限る（開始時に決めたモード）。
            hasLongTargetCell = map.TryFindLongTarget(_screenPosition, eventCamera, !isLongRewindOnly, isLongRewindOnly, out Vector2Int cell, out _);
            if (hasLongTargetCell)
            {
                longTargetCell = cell;
            }

            if (!hasLongTargetCell)
            {
                clearLongPreview();
            }
            else
            {
                // 指の下のマスを通る道にする。マスの外なら通る道の指定は無し（先端から計算し直した道）
                Vector2Int? through = null;
                if (map.TryGetCellAt(_screenPosition, eventCamera, out Vector2Int touched))
                {
                    through = touched;
                }

                if (!hasLongPreview || longTargetCell != longPreviewCell || through != longPreviewThrough)
                {
                    map.PreviewLongTarget(longTargetCell, through);
                    map.SetDecoFadeCenter(longTargetCell);
                    longPreviewThrough = through;
                    longPreviewCell = longTargetCell;
                    hasLongPreview = true;
                    refreshLongMarkers();
                }
            }
            followLongMarker(_screenPosition);
        }

        /// <summary>
        /// 長押しの目標の印を、マスの中心ではなく指の位置に置く（毎フレーム）
        /// </summary>
        /// <param name="_screenPosition"></param>
        private void followLongMarker(Vector2 _screenPosition)
        {
            if (!hasLongPreview || longTargetMarker == null)
            {
                return;
            }
            longTargetMarker.anchoredPosition = view.ScreenToContentPosition(_screenPosition, eventCamera);
        }

        /// <summary>
        /// 候補がない時に、目標のハイライトを消す（離しても何もしない）
        /// </summary>
        private void clearLongPreview()
        {
            if (!hasLongPreview)
            {
                return;
            }
            map.ClearLongTarget();
            hasLongPreview = false;
            refreshLongMarkers();
        }

        /// <summary>
        /// 目標の印の画像
        /// </summary>
        private Image getLongTargetImage()
        {
            if (longTargetImage == null)
            {
                longTargetImage = longTargetMarker.GetComponent<Image>();
            }
            return longTargetImage;
        }

        /// <summary>
        /// 長押しの目標の印の表示を更新する（進むは緑、戻すは赤）
        /// </summary>
        private void refreshLongMarkers()
        {
            if (longTargetMarker == null)
            {
                return;
            }
            bool hasTarget = hasLongPreview;
            Color targetColor = isLongRewindOnly ? UserControlSetting.Current.RewindTargetMarkerColor : UserControlSetting.Current.TargetMarkerColor;
            getLongTargetImage().color = targetColor;
            setLongMarker(longTargetMarker, hasTarget, hasTarget ? map.GetCellPosition(longPreviewCell) : Vector2.zero);
        }

        /// <summary>
        /// 印を1つ出す・消す（_position は マップの座標）
        /// </summary>
        /// <param name="_marker"></param>
        /// <param name="_isVisible"></param>
        /// <param name="_position"></param>
        private void setLongMarker(RectTransform _marker, bool _isVisible, Vector2 _position)
        {
            _marker.gameObject.SetActiveIfChanged(_isVisible);
            if (_isVisible)
            {
                _marker.anchoredPosition = _position;
            }
        }

        /// <summary>
        /// 長押しを離した：目標までの道を進める（戻る道なら確認してから戻す）
        /// </summary>
        private void finishLongDistance()
        {
            isLongDistance = false;
            longPointerId = NoPointer;
            bool hasTarget = hasLongPreview;
            hasLongPreview = false;
            hasLongTargetCell = false;
            refreshLongMarkers();
            if (hasTarget)
            {
                map.CommitLongTarget();
            }
            else
            {
                map.ClearLongTarget();
            }
        }

        /// <summary>
        /// 長押しを取り消す（ハイライトを消して、何もしない）
        /// </summary>
        private void cancelLongDistance()
        {
            isLongDistance = false;
            longPointerId = NoPointer;
            hasLongPreview = false;
            hasLongTargetCell = false;
            refreshLongMarkers();
            map.ClearLongTarget();
        }

        /// <summary>
        /// ドラッグの道を描き始める（先端を押した）
        /// </summary>
        /// <param name="_pointerId"></param>
        /// <param name="_position"></param>
        private void startManual(int _pointerId, Vector2 _position)
        {
            isManual = true;
            manualPointerId = _pointerId;
            // 押した位置を先に入れる（線と印が、最初の移動を待たずに正しい位置に出る）
            manualScreenPosition = _position;
            manualRoute.Clear();
            isManualRewind = false;
            map.ClearLongTarget();
            refreshManualMarker();
        }

        /// <summary>
        /// 指の位置に合わせて道を描く。盤面の外へ出たら取り消す。経路の上へ戻ったら長押しの戻すと同じ
        /// </summary>
        /// <param name="_screenPosition"></param>
        private void updateManual(Vector2 _screenPosition)
        {
            manualScreenPosition = _screenPosition;
            // 操作の円から出たら取り消す（円の中で盤面の外にいる時は、道はそのまま）
            if (!map.IsInDragArea(_screenPosition, eventCamera))
            {
                cancelManual();
                return;
            }
            if (!map.TryEstimateCellAt(_screenPosition, eventCamera, out Vector2Int cell))
            {
                return;
            }

            // 通った道の上（先端以外）は、先端の近くのマスだけ戻れる
            Vector2Int head = map.Path.Head;
            if (cell != head && map.Path.IndexOf(cell) >= 0)
            {
                // 通った道は、先端の近くのマスだけ戻れる
                if (!isDragRewindCell(cell))
                {
                    return;
                }
                manualRoute.Clear();
                isManualRewind = true;
                map.PreviewLongTarget(cell, cell, true);
                map.SetDecoFadeCenter(cell);
                refreshManualMarker();
                return;
            }

            isManualRewind = false;
            stepManual(_screenPosition);
            if (manualRoute.Count > 0)
            {
                map.PreviewRoute(manualRoute);
            }
            else
            {
                map.ClearLongTarget();
            }
            map.SetDecoFadeCenter(cell);
            refreshManualMarker();
        }

        /// <summary>
        /// 指の向きに合わせて、隣のマスへ1マスずつ道を伸ばす／一つ前へ戻す。割合を越えた時だけ動く
        /// </summary>
        /// <param name="_screenPosition"></param>
        private void stepManual(Vector2 _screenPosition)
        {
            float threshold = UserControlSetting.Current.DragStepThreshold;
            for (int i = 0; i < MaxStepsPerMove; i++)
            {
                Vector2Int last = manualRoute.Count > 0 ? manualRoute[manualRoute.Count - 1] : map.Path.Head;

                // 一つ前のマス（先端を含む）へ割合まで戻ったら、最後のマスを消す
                if (manualRoute.Count > 0)
                {
                    Vector2Int previous = manualRoute.Count >= 2 ? manualRoute[manualRoute.Count - 2] : map.Path.Head;
                    if (map.TryGetDragProgress(_screenPosition, eventCamera, last, previous, out float back) && back >= threshold)
                    {
                        manualRoute.RemoveAt(manualRoute.Count - 1);
                        continue;
                    }
                }

                // ギミックなどで止まっている道（黄色）の先へは進めない。戻すのは上で済ませている
                if (manualRoute.Count > 0 && map.IsRouteBlocked(manualRoute))
                {
                    return;
                }

                // Goal に入ったら、そこで道は終わり
                if (manualRoute.Count > 0 && map.IsGoalCell(last))
                {
                    return;
                }

                if (!tryNextManualCell(_screenPosition, last, threshold, out Vector2Int next))
                {
                    return;
                }
                manualRoute.Add(next);
            }
        }

        /// <summary>
        /// 隣の4マスのうち指が一番向いているマスが、割合まで進んでいて進めるなら、そのマスを返す
        /// </summary>
        /// <param name="_screenPosition"></param>
        /// <param name="_last"></param>
        /// <param name="_threshold"></param>
        /// <param name="_next"></param>
        private bool tryNextManualCell(Vector2 _screenPosition, Vector2Int _last, float _threshold, out Vector2Int _next)
        {
            _next = _last;
            bool found = false;
            float best = _threshold;
            foreach (Vector2Int direction in stepDirections)
            {
                Vector2Int cell = _last + direction;
                if (map.TryGetDragProgress(_screenPosition, eventCamera, _last, cell, out float progress) && progress >= best)
                {
                    best = progress;
                    _next = cell;
                    found = true;
                }
            }
            if (!found)
            {
                return false;
            }

            // 通れない・描いた道・先端のマスへは進まない（道は残す）。Goal は必要なマス数が要る
            if (_next == map.Path.Head || manualRoute.Contains(_next) || !isManualCellClear(_next))
            {
                return false;
            }
            return !map.IsGoalCell(_next) || map.Path.MoveCount + manualRoute.Count + 1 >= map.Path.RequiredMoveCount;
        }

        /// <summary>
        /// ドラッグで通った道を戻れるマスか（先端から NoDragRange マス以内）
        /// </summary>
        /// <param name="_cell"></param>
        private bool isDragRewindCell(Vector2Int _cell)
        {
            Vector2Int head = map.Path.Head;
            int range = UserControlSetting.Current.NoDragRange;
            return Mathf.Max(Mathf.Abs(_cell.x - head.x), Mathf.Abs(_cell.y - head.y)) <= range;
        }

        /// <summary>
        /// 道を伸ばせるマスか（盤面の中で、通れて、経路の外。先端と描いた道の上は通ってよい）
        /// </summary>
        /// <param name="_cell"></param>
        private bool isManualCellClear(Vector2Int _cell)
        {
            if (!map.IsInsideBoard(_cell))
            {
                return false;
            }
            if (_cell == map.Path.Head || manualRoute.Contains(_cell))
            {
                return true;
            }
            if (map.IsGoalCell(_cell))
            {
                // Goal は、入るのに必要なマス数を tryNextManualCell で確かめる
                return map.Path.IndexOf(_cell) < 0;
            }
            return map.Path.IndexOf(_cell) < 0 && map.CanLongTarget(_cell);
        }


        /// <summary>
        /// 指を離した：描いた道、または戻す先へ進む。道が無ければ何もしない
        /// </summary>
        private void finishManual()
        {
            bool hasRoute = manualRoute.Count > 0 || isManualRewind;
            isManual = false;
            manualPointerId = NoPointer;
            manualRoute.Clear();
            isManualRewind = false;
            refreshManualMarker();
            if (hasRoute)
            {
                map.CommitLongTarget();
            }
            else
            {
                map.ClearLongTarget();
            }
        }

        /// <summary>
        /// 描いた道を取り消す（盤面の外へ出た時。何も進まない）
        /// </summary>
        private void cancelManual()
        {
            isManual = false;
            manualPointerId = NoPointer;
            manualRoute.Clear();
            isManualRewind = false;
            map.ClearLongTarget();
            refreshManualMarker();
        }

        /// <summary>
        /// 描いている道の目標の印を出す（道の先端。戻る時は戻す先）
        /// </summary>
        private void refreshManualMarker()
        {
            if (longTargetMarker == null)
            {
                return;
            }
            if (!isManual)
            {
                setLongMarker(longTargetMarker, false, Vector2.zero);
                return;
            }

            bool hasTarget = isManualRewind || manualRoute.Count > 0;
            getLongTargetImage().color = isManualRewind ? UserControlSetting.Current.RewindTargetMarkerColor : UserControlSetting.Current.TargetMarkerColor;
            // 指の位置に置く（マスの中心には合わせない）
            setLongMarker(longTargetMarker, hasTarget, view.ScreenToContentPosition(manualScreenPosition, eventCamera));
        }
    }
}
