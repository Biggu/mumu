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

        /// <summary>押している指の数</summary>
        private int pressedCount = 0;
        /// <summary>入力を受け付けるか</summary>
        private bool isInputEnabled = true;
        /// <summary>目標の印（GameView から渡す。進むは緑、戻すは赤）</summary>
        private RectTransform longTargetMarker = null;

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
        /// <summary>戻る先のマス</summary>
        private Vector2Int manualRewindCell = Vector2Int.zero;

        /// <summary>
        /// 操作対象を設定
        /// </summary>
        /// <param name="_view"></param>
        /// <param name="_map"></param>
        /// <param name="_longTargetMarker"></param>
        public void Setup(MapViewController _view, InGameMap _map, RectTransform _longTargetMarker)
        {
            view = _view;
            map = _map;
            longTargetMarker = _longTargetMarker;
            if (_longTargetMarker == null)
            {
                Debug.LogError("[MapInputController] Long Target Marker が未設定です（GameView の Inspector で設定してください）");
            }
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
            updateLongPress();
        }

        /// <summary>
        /// 押下（1本目の指だけ受け付ける。2本目は操作を取り消す）
        /// </summary>
        /// <param name="_eventData"></param>
        public void OnPointerDown(PointerEventData _eventData)
        {
            if (view == null || map == null || !isInputEnabled || _eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            pressedCount++;
            if (pressedCount > 1)
            {
                // 2本目の指は操作を取り消す
                resetPointers();
                return;
            }

            eventCamera = _eventData.pressEventCamera;

            // 先端を押したら指で道を描く（ドラッグ）。それ以外はブロックの近くで長押し
            if (isNearHead(_eventData.position))
            {
                startManual(_eventData.pointerId);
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

            pressedCount = Mathf.Max(0, pressedCount - 1);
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
            pressedCount = 0;
        }

        /// <summary>
        /// 長押しの操作：ブロックの近くを押したら、目標を選ぶ長押しを始める
        /// </summary>
        /// <param name="_pointerId"></param>
        /// <param name="_position"></param>
        private void beginLongPressInput(int _pointerId, Vector2 _position)
        {
            if (!map.HasBlockNear(_position, eventCamera))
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
            if (map.TryFindLongTarget(_position, eventCamera, true, true, true, out _, out bool isRewind))
            {
                if (isRewind && !map.IsRewindAllowed)
                {
                    map.ShowRewindOffMessage();
                    isLongRewindOnly = true;
                }
                else
                {
                    isLongRewindOnly = isRewind;
                }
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
            if (!map.HasBlockNear(_screenPosition, eventCamera))
            {
                hasLongTargetCell = false;
                clearLongPreview();
                return;
            }

            // 進むモードか戻すモードのどちらかに限る（開始時に決めたモード）。
            hasLongTargetCell = map.TryFindLongTarget(_screenPosition, eventCamera, !isLongRewindOnly, isLongRewindOnly, false, out Vector2Int cell, out _);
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
            longTargetMarker.GetComponent<Image>().color = targetColor;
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
            if (!_isVisible)
            {
                if (_marker.gameObject.activeSelf)
                {
                    _marker.gameObject.SetActive(false);
                }
                return;
            }

            _marker.gameObject.SetActive(true);
            _marker.anchoredPosition = _position;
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
        private void startManual(int _pointerId)
        {
            isManual = true;
            manualPointerId = _pointerId;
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
            if (!map.TryEstimateCellAt(_screenPosition, eventCamera, out Vector2Int cell))
            {
                cancelManual();
                return;
            }

            Vector2Int head = map.Path.Head;
            if (cell == head)
            {
                manualRoute.Clear();
                isManualRewind = false;
                map.ClearLongTarget();
                refreshManualMarker();
                return;
            }

            if (map.Path.IndexOf(cell) >= 0)
            {
                manualRoute.Clear();
                if (!map.IsRewindAllowed)
                {
                    map.ShowRewindOffMessage();
                    isManualRewind = false;
                    map.ClearLongTarget();
                    refreshManualMarker();
                    return;
                }
                isManualRewind = true;
                manualRewindCell = cell;
                map.PreviewLongTarget(cell, cell);
                refreshManualMarker();
                return;
            }

            isManualRewind = false;
            addManualCells(cell);
            map.PreviewRoute(manualRoute);
            refreshManualMarker();
        }

        /// <summary>
        /// 指のマスまで道を伸ばす（間が飛んだ時は間のマスも通る）。戻った時は、そのマスまで道を切る。
        /// 経路の上（進んだ後のマス）は通らない
        /// </summary>
        /// <param name="_target"></param>
        private void addManualCells(Vector2Int _target)
        {
            Vector2Int last = manualRoute.Count > 0 ? manualRoute[manualRoute.Count - 1] : map.Path.Head;
            for (int guard = 0; last != _target && guard < 64; guard++)
            {
                Vector2Int diff = _target - last;
                Vector2Int step = Mathf.Abs(diff.x) >= Mathf.Abs(diff.y)
                    ? new Vector2Int(sign(diff.x), 0)
                    : new Vector2Int(0, sign(diff.y));
                Vector2Int next = last + step;

                if (!map.IsInsideBoard(next))
                {
                    return;
                }
                if (next == map.Path.Head)
                {
                    manualRoute.Clear();
                    return;
                }
                if (map.Path.IndexOf(next) >= 0)
                {
                    return;
                }

                // 戻った：そのマスまで道を切る（そのマスは残す）
                int existing = manualRoute.IndexOf(next);
                if (existing >= 0)
                {
                    manualRoute.RemoveRange(existing + 1, manualRoute.Count - existing - 1);
                    return;
                }

                manualRoute.Add(next);
                last = next;
            }
        }

        /// <summary>
        /// 符号（-1, 0, 1）
        /// </summary>
        /// <param name="_value"></param>
        private static int sign(int _value)
        {
            return _value > 0 ? 1 : _value < 0 ? -1 : 0;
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
            Vector2Int cell = isManualRewind ? manualRewindCell : (manualRoute.Count > 0 ? manualRoute[manualRoute.Count - 1] : map.Path.Head);
            longTargetMarker.GetComponent<Image>().color = isManualRewind ? UserControlSetting.Current.RewindTargetMarkerColor : UserControlSetting.Current.TargetMarkerColor;
            setLongMarker(longTargetMarker, hasTarget, hasTarget ? map.GetCellPosition(cell) : Vector2.zero);
        }
    }
}
