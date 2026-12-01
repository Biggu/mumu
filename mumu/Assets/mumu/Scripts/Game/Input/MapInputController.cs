using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// マップの操作（経路ドラッグ・マップ移動・ピンチ／ホイールで拡大縮小・ダブルタップで先端へ移動）
    /// 指の追跡と振り分けを行い、ダブルタップ判定は TapDetector、表示の動きは MapViewController、経路は InGameMap
    /// </summary>
    public class MapInputController : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IInitializePotentialDragHandler, IDragHandler, IScrollHandler
    {
        private const int NoPointer = int.MinValue;

        /// <summary>ホイール1段あたりの倍率</summary>
        private static float ScrollZoomStep => UserControlSetting.Current.ScrollZoomStep;
        private static float MaxScrollDelta => UserControlSetting.Current.MaxScrollDelta;

        private MapViewController view = null;
        private InGameMap map = null;
        private Camera eventCamera = null;
        private readonly TapDetector tapDetector = new TapDetector();

        /// <summary>経路をドラッグしている指（一時停止中は NoPointer）</summary>
        private int pathPointerId = NoPointer;
        /// <summary>経路のドラッグ中か（一時停止・移動に切り替えていても true）</summary>
        private bool isPathDragging = false;
        /// <summary>経路をドラッグしている指の最新の位置</summary>
        private Vector2 routeFingerPosition = Vector2.zero;
        /// <summary>経路を最後に1マス進めた時刻（ドラッグの待ち時間に使う）</summary>
        private float lastStepTime = float.MinValue;
        private Vector2 lastPathPosition = Vector2.zero;
        /// <summary>経路ドラッグ開始前の先端（離した時に変わっていたらカメラを寄せる）</summary>
        private Vector2Int headBeforeDrag = Vector2Int.zero;

        /// <summary>移動・ピンチ中の指（pointerId → スクリーン座標）</summary>
        private readonly Dictionary<int, Vector2> viewPointers = new Dictionary<int, Vector2>();

        /// <summary>押している指の数</summary>
        private int pressedCount = 0;
        /// <summary>今回の操作中に2本指になったか（ピンチ中はダブルタップ判定をしない）</summary>
        private bool isMultiTouch = false;

        /// <summary>エディタで Space を押しているか（前フレームの状態）</summary>
        private bool wasSpaceHeld = false;

        /// <summary>入力を受け付けるか</summary>
        private bool isInputEnabled = true;

        /// <summary>経路ドラッグ中のプレビュー線</summary>
        private RectTransform dragPreview = null;
        /// <summary>画面左下の操作の輪（経路をドラッグした量を渡す）</summary>
        private TouchPad touchPad = null;
        /// <summary>プレビュー開始時の指の位置（コンテンツ座標）。指の移動量だけを線に反映する</summary>
        private Vector2 dragPreviewStartPointerContent = Vector2.zero;
        /// <summary>プレビュー開始時に記録した経路 Head。Head が変わったらプレビューをリセットする</summary>
        private Vector2Int dragPreviewHead = Vector2Int.zero;


        /// <summary>最後に自動フォーカスした時刻（連続発生防止）</summary>
        private float lastAutoFocusTime = float.NegativeInfinity;

        /// <summary>この押下で通常のドラッグを始めたか</summary>
        private bool isDragStarted = false;
        /// <summary>長押しで目標のマスを選んでいるか（指の移動で目標が動く）</summary>
        private bool isLongDistance = false;
        /// <summary>長押しで目標を選んでいる指</summary>
        private int longPointerId = NoPointer;
        /// <summary>長押しの目標を選ぶ指の位置（画面）</summary>
        private Vector2 longScreenPosition = Vector2.zero;
        /// <summary>長押しを開始した指の位置</summary>
        private Vector2 longPressStartPosition = Vector2.zero;
        /// <summary>長押し開始位置から実際にドラッグしたか</summary>
        private bool hasLongPointerDragged = false;
        /// <summary>長押しを開始した時刻</summary>
        private float longPressStartTime = 0f;
        /// <summary>マップを動かした時の指の位置（ここから指が動くまで、目標と動かすのを止める）</summary>
        private Vector2 longPanAnchor = Vector2.zero;
        /// <summary>マップを動かした直後で、目標を変えないでいるか</summary>
        private bool isLongTargetLocked = false;
        /// <summary>最後にマップを動かした時刻</summary>
        private float lastLongPanTime = float.NegativeInfinity;
        /// <summary>直前に長押しの目標にしたマス（変わった時だけ道を計算する）</summary>
        private Vector2Int longPreviewCell = Vector2Int.zero;
        private bool hasLongPreview = false;
        /// <summary>長押しで押した時に決めた目標（指を動かしても変えない）</summary>
        private Vector2Int longTargetCell = Vector2Int.zero;
        private bool hasLongTargetCell = false;
        /// <summary>直前に道を作った時の、指の下のマス（変わった時だけ作り直す）</summary>
        private Vector2Int? longPreviewThrough = null;

        /// <summary>長押しで進めるか（長押しの操作の時だけ。ドラッグの時は長押しは戻す時だけ）</summary>
        private bool isLongPressMode => GameSettings.ControlMode == eControlMode.LongPress;

        /// <summary>
        /// 長押しを始めて良いか。ドラッグの操作の時は、戻せるマスの上だけ長押しを始める
        /// </summary>
        /// <param name="_position"></param>
        private bool canStartLongPress(Vector2 _position)
        {
            if (isLongPressMode)
            {
                return true;
            }
            return map.TryFindLongTarget(_position, eventCamera, false, true, false, out _, out _);
        }
        /// <summary>長押しが巻き戻しだけのモードか（経路の上から始めた時）</summary>
        private bool isLongRewindOnly = false;
        /// <summary>長押しの目標の印（GameView から渡す。表示は目標がある時だけ。進むは緑、戻すは赤）</summary>
        private RectTransform longTargetMarker = null;

        /// <summary>
        /// 操作対象を設定
        /// </summary>
        /// <param name="_view"></param>
        /// <param name="_map"></param>
        /// <param name="_touchPad"></param>
        /// <param name="_longTargetMarker"></param>
        public void Setup(MapViewController _view, InGameMap _map, TouchPad _touchPad, RectTransform _longTargetMarker)
        {
            view = _view;
            map = _map;
            touchPad = _touchPad;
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
        /// エディタで Space の押下・解放を監視する（経路ドラッグ中の一時停止と再開）
        /// 実機では Space は押されないので何もしない
        /// </summary>
        private void Update()
        {
            updateLongPress();

            bool isSpaceHeld = canPanWithSinglePointer();
            if (isSpaceHeld == wasSpaceHeld)
            {
                return;
            }
            wasSpaceHeld = isSpaceHeld;

            if (!isInputEnabled || !isPathDragging)
            {
                return;
            }

            if (isSpaceHeld && pathPointerId != NoPointer)
            {
                // Space を押した：経路のドラッグを止めて、マウスで移動に切り替える
                pauseRouteDrag();
            }
            else if (!isSpaceHeld && pathPointerId == NoPointer && viewPointers.Count == 1)
            {
                // Space を離した（マウスは押したまま）：経路のドラッグを再開する
                resumePathDrag();
            }
        }

        /// <summary>
        /// 押下（1本目の指が経路上なら経路ドラッグ。ドラッグ中に2本目が来たら移動・ピンチに切り替える）
        /// </summary>
        /// <param name="_eventData"></param>
        public void OnPointerDown(PointerEventData _eventData)
        {
            if (view == null || map == null || !isInputEnabled || _eventData.button != PointerEventData.InputButton.Left)
            {
                return;
            }

            view.CancelFocus();
            pressedCount++;
            if (pressedCount == 1)
            {
                isMultiTouch = false;
                tapDetector.OnPress(_eventData.position);
                isDragStarted = false;
            }
            else
            {
                isMultiTouch = true;
                tapDetector.CancelSequence();
                // 2本目の指は長押しの目標選びを取り消す（ピンチ・移動と混ざらないように）
                if (isLongDistance)
                {
                    // Long Press 中に2本目の指が来たら、両方を通常の2本指操作へ引き継ぐ。
                    viewPointers[longPointerId] = longScreenPosition;
                    cancelLongDistance();
                }
            }

            eventCamera = _eventData.pressEventCamera;

            // 経路のドラッグ中に指が増えた：経路のドラッグを一時停止して、移動・ピンチに切り替える
            if (isPathDragging)
            {
                if (pathPointerId != NoPointer)
                {
                    pauseRouteDrag();
                }
                if (viewPointers.Count < 2)
                {
                    viewPointers[_eventData.pointerId] = _eventData.position;
                }
                return;
            }

            // 経路ドラッグは、エディタでスペースを押していない時だけ始められる
            if (pressedCount == 1 && viewPointers.Count == 0 && !canPanWithSinglePointer())
            {
                Vector2Int headBefore = map.Path.Head;
                switch (map.GetPressTarget(_eventData.position, eventCamera))
                {
                    case ePressTarget.PathHead:
                    case ePressTarget.NearHead:
                        beginSinglePointerRouteInput(_eventData.pointerId, _eventData.position, headBefore);
                        return;
                }

                // 経路上でも周辺でもない場所でも経路ドラッグを始める。
                // この分岐ではマップ移動用の viewPointers に登録しない。
                beginSinglePointerRouteInput(_eventData.pointerId, _eventData.position, headBefore);
                return;
            }

            // 移動・ピンチ用に登録（最大2本）
            if (viewPointers.Count < 2)
            {
                viewPointers[_eventData.pointerId] = _eventData.position;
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
        /// ドラッグ（経路・ピンチ・エディタのスペース押下中の移動）
        /// </summary>
        /// <param name="_eventData"></param>
        public void OnDrag(PointerEventData _eventData)
        {
            if (!isInputEnabled)
            {
                return;
            }

            if (isLongDistance)
            {
                if (_eventData.pointerId == longPointerId)
                {
                    longScreenPosition = _eventData.position;
                    float dragDistanceSqr = (_eventData.position - longPressStartPosition).sqrMagnitude;
                    float dragThreshold = EventSystem.current != null ? EventSystem.current.pixelDragThreshold : 0f;
                    if (dragDistanceSqr > 0f && dragDistanceSqr >= dragThreshold * dragThreshold)
                    {
                        hasLongPointerDragged = true;
                    }
                }
                return;
            }

            if (_eventData.pointerId == pathPointerId)
            {
                if (!isDragStarted)
                {
                    isDragStarted = true;
                    touchPad.Show(_eventData.pressPosition, map.GetHeadScreenPosition(eventCamera));
                }
                routeFingerPosition = _eventData.position;
                showDragPreview(_eventData.position);
                touchPad.SetDragOffset(_eventData.position - _eventData.pressPosition);
                dragPath(_eventData.position);
                return;
            }

            if (!viewPointers.TryGetValue(_eventData.pointerId, out Vector2 previous))
            {
                return;
            }

            Vector2 current = _eventData.position;
            if (viewPointers.Count >= 2)
            {
                // 2本指：移動と拡大縮小
                view.Pinch(previous, current, getOtherPointer(_eventData.pointerId), eventCamera);
            }
            else if (canPanWithSinglePointer())
            {
                // エディタでスペース押下中：1本のマウスで移動
                view.PanBy(previous, current, eventCamera);
            }

            // 動かさなかった時も位置を更新する。後から2本目の指が来た時に、大きくずれないようにするため
            viewPointers[_eventData.pointerId] = current;
        }

        /// <summary>
        /// 指を離した（2本指から1本になったら経路のドラッグを再開。ダブルタップなら先端へフォーカス）
        /// </summary>
        /// <param name="_eventData"></param>
        public void OnPointerUp(PointerEventData _eventData)
        {
            if (!isInputEnabled)
            {
                return;
            }

            int pointerId = _eventData.pointerId;
            bool wasLongPress = isLongDistance && pointerId == longPointerId;
            if (wasLongPress)
            {
                finishLongDistance();
            }
            if (isPathDragging)
            {
                if (pointerId == pathPointerId)
                {
                    // 経路の指を離した（他に指がなければ終了）
                    pathPointerId = NoPointer;
                    if (viewPointers.Count == 0)
                    {
                        endPathDrag();
                    }
                }
                else if (viewPointers.Remove(pointerId))
                {
                    if (viewPointers.Count == 1 && pathPointerId == NoPointer)
                    {
                        // 2本指（または Space 移動）から1本へ：指を離さずに経路のドラッグを続ける
                        resumePathDrag();
                    }
                    else if (viewPointers.Count == 0 && pathPointerId == NoPointer)
                    {
                        // 一時停止中の指を全部離した：終了
                        endPathDrag();
                    }
                }
            }
            else
            {
                viewPointers.Remove(pointerId);
            }

            pressedCount = Mathf.Max(0, pressedCount - 1);
            if (pressedCount == 0)
            {
                touchPad.Hide();
            }

            if (pressedCount == 0 && !isMultiTouch && !wasLongPress && tapDetector.OnRelease(_eventData.position))
            {
                view.FocusHead(view.FitScale);
            }
        }

        /// <summary>
        /// ホイールで拡大縮小
        /// </summary>
        /// <param name="_eventData"></param>
        public void OnScroll(PointerEventData _eventData)
        {
            if (!isInputEnabled || view == null)
            {
                return;
            }

            view.CancelFocus();
            eventCamera = _eventData.enterEventCamera;
            float delta = Mathf.Clamp(_eventData.scrollDelta.y, -MaxScrollDelta, MaxScrollDelta);
            view.ZoomAt(_eventData.position, view.Scale * Mathf.Pow(ScrollZoomStep, delta), eventCamera);
        }

        /// <summary>
        /// 無効化時に入力状態をリセット
        /// </summary>
        private void OnDisable()
        {
            resetPointers();
            if (view != null)
            {
                view.CancelFocus();
            }
        }

        /// <summary>
        /// 指の状態を初期化
        /// </summary>
        private void resetPointers()
        {
            if (isLongDistance)
            {
                cancelLongDistance();
            }
            pathPointerId = NoPointer;
            isPathDragging = false;
            routeFingerPosition = Vector2.zero;
            viewPointers.Clear();
            pressedCount = 0;
            hideDragPreview();
        }

        /// <summary>
        /// 1本の指（マウス）でマップを動かしてよいか。
        /// 実機では不可（2本指のみ）。エディタではスペースを押している間だけ可
        /// </summary>
        private bool canPanWithSinglePointer()
        {
#if UNITY_EDITOR
            return Input.GetKey(KeyCode.Space);
#else
            return false;
#endif
        }

        /// <summary>
        /// 経路のドラッグを一時停止する。マップは動かさず、1本目の指は移動用の指として今の位置で登録し直す
        /// </summary>
        private void pauseRouteDrag()
        {
            hideDragPreview();

            viewPointers[pathPointerId] = routeFingerPosition;
            pathPointerId = NoPointer;
        }

        /// <summary>
        /// 一時停止していた経路のドラッグを、残った1本の指で再開する（開始位置・回数はそのまま続ける）
        /// </summary>
        private void resumePathDrag()
        {
            int remainingId = NoPointer;
            Vector2 remainingPosition = Vector2.zero;
            foreach (var pair in viewPointers)
            {
                remainingId = pair.Key;
                remainingPosition = pair.Value;
            }

            viewPointers.Clear();
            pathPointerId = remainingId;
            routeFingerPosition = remainingPosition;
            lastPathPosition = remainingPosition;
            startDragPreview(remainingPosition);
        }

        /// <summary>
        /// 経路のドラッグを終了（先端が変わっていたら寄せる）
        /// </summary>
        private void endPathDrag()
        {
            isPathDragging = false;
            hideDragPreview();
            if (map.Path.Head != headBeforeDrag)
            {
                view.FocusHead(view.Scale);
            }
        }

        /// <summary>
        /// ドラッグ開始時の指位置を基準として保存する。開始時のプレビューは Head 上の点になる。
        /// </summary>
        private void startDragPreview(Vector2 _pointerPosition)
        {
            dragPreviewStartPointerContent = view.ScreenToContentPosition(_pointerPosition, eventCamera);
            dragPreviewHead = map.Path.Head;
            showDragPreview(_pointerPosition);
        }

        /// <summary>
        /// Head から、ドラッグ開始地点からの指の移動量だけプレビュー線を表示する。
        /// </summary>
        private void showDragPreview(Vector2 _pointerPosition)
        {
            if (dragPreview == null)
            {
                Image image = UiFactory.CreateImage("routeDragPreview", view.transform, null, new Vector2(UserControlSetting.Current.DragPreviewThickness, UserControlSetting.Current.DragPreviewThickness));
                image.color = UserControlSetting.Current.DragPreviewColor;
                image.preserveAspect = false;
                dragPreview = image.rectTransform;
            }

            Vector2 currentPointerContent = view.ScreenToContentPosition(_pointerPosition, eventCamera);

            // Head が進んだ／戻った場合は、現在の指位置を新しいドラッグ起点にしてプレビューを点へリセットする。
            Vector2Int currentHead = map.Path.Head;
            if (currentHead != dragPreviewHead)
            {
                dragPreviewHead = currentHead;
                dragPreviewStartPointerContent = currentPointerContent;
            }

            Vector2 start = map.GetHeadPosition();
            Vector2 dragOffset = currentPointerContent - dragPreviewStartPointerContent;
            Vector2 end = start + dragOffset;
            Vector2 diff = end - start;
            float length = diff.magnitude;

            dragPreview.gameObject.SetActive(true);

            // Drag Mode 開始直後／指が動いていない時は Head 上に小さな点を表示する。
            if (length < UserControlSetting.Current.DragPreviewMinLength)
            {
                dragPreview.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, UserControlSetting.Current.DragPreviewThickness);
                dragPreview.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, UserControlSetting.Current.DragPreviewThickness);
                dragPreview.anchoredPosition = start;
                dragPreview.localRotation = Quaternion.identity;
                return;
            }

            dragPreview.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, length);
            dragPreview.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, UserControlSetting.Current.DragPreviewThickness);
            dragPreview.anchoredPosition = (start + end) * 0.5f;
            dragPreview.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// オブジェクトを残さずプレビュー線を隠す
        /// </summary>
        private void hideDragPreview()
        {
            if (dragPreview != null)
            {
                Destroy(dragPreview.gameObject);
                dragPreview = null;
            }
            touchPad.ResetDragOffset();
        }

/// <summary>
/// 前回位置から今の位置までの方向へ経路を1マス進める（起点は進んだ位置へ移す）
/// カメラは動かさない（戻る時も）
/// </summary>
/// <param name="_position"></param>
private void dragPath(Vector2 _position)
        {
            if (!map.TryGetDragDirection(lastPathPosition, _position, eventCamera, out Vector2Int direction))
            {
                return;
            }

            // Wait between route steps, without changing the drag origin. Going back uses its own delay.
            UserControlSetting settings = UserControlSetting.Current;
            float delay = map.IsRewindDirection(direction) ? settings.DragRewindDelayPerBlock : settings.DragDelayPerBlock;
            if (delay > 0f && Time.unscaledTime - lastStepTime < delay)
            {
                return;
            }

            // Capture the Head's viewport position before the route step.
            Vector2 previousHeadViewportPosition = view.GetHeadViewportPosition();

            map.DragStep(direction);
            lastPathPosition = _position;
            lastStepTime = Time.unscaledTime;

            checkAutoFocusNearEdge(previousHeadViewportPosition);
        }


        /// <summary>
        /// When the Head enters the configured edge margin while moving toward that edge,
        /// focus it using the existing FocusHead behavior.
        /// </summary>
        private void checkAutoFocusNearEdge(Vector2 _previousHeadViewportPosition)
        {
            UserControlSetting settings = UserControlSetting.Current;
            if (!settings.AutoFocusNearEdge)
            {
                return;
            }

            if (Time.unscaledTime - lastAutoFocusTime < settings.AutoFocusCooldown)
            {
                return;
            }

            Vector2 currentHeadViewportPosition = view.GetHeadViewportPosition();
            if (!view.IsHeadMovingTowardEdge(
                _previousHeadViewportPosition,
                currentHeadViewportPosition,
                settings.AutoFocusEdgeMarginRate))
            {
                return;
            }

            lastAutoFocusTime = Time.unscaledTime;
            view.FocusHead(view.Scale);
        }

        /// <summary>
        /// Long Press モード中は、指の位置に合わせて目標を更新する。
        /// モード自体は押下開始時に決定し、指を動かしても Drag へ切り替えない。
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
        /// 押下開始時に入力モードを決める。範囲内なら即 Long Press、範囲外なら Drag。
        /// </summary>
        private void beginSinglePointerRouteInput(int _pointerId, Vector2 _position, Vector2Int _headBefore)
        {
            // 長押しの操作では、ブロックから離れた所からの指は何もしない（ドラッグにしない）
            if (isLongPressMode && !map.HasBlockNear(_position, eventCamera))
            {
                // 2本目の指で移動・ピンチできるように、マップ移動用として登録しておく（この指だけでは何もしない）
                if (viewPointers.Count < 2)
                {
                    viewPointers[_pointerId] = _position;
                }
                return;
            }

            isPathDragging = true;
            pathPointerId = _pointerId;
            routeFingerPosition = _position;
            lastPathPosition = _position;
            headBeforeDrag = _headBefore;

            if (map.HasBlockNear(_position, eventCamera) && canStartLongPress(_position))
            {
                tapDetector.CancelSequence();
                // Long Press は待ち時間なしで開始。以後、このタッチは Drag に切り替わらない。
                isLongDistance = true;
                longPointerId = _pointerId;
                longScreenPosition = _position;
                longPressStartPosition = _position;
                hasLongPointerDragged = false;
                longPressStartTime = Time.unscaledTime;
                longPanAnchor = _position;
                isLongTargetLocked = false;
                hasLongTargetCell = false;
                longPreviewThrough = null;
                lastLongPanTime = float.NegativeInfinity;
                pathPointerId = NoPointer;
                isPathDragging = false;

                // 開始時に進む／戻すのどちらの操作かを固定する。
                if (map.TryFindLongTarget(_position, eventCamera, isLongPressMode, true, true, out _, out bool isRewind))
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
                return;
            }

            // 範囲外で始まったタッチは Drag に固定。
            isDragStarted = false;
            startDragPreview(_position);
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
                updateLongPan(_screenPosition);
                return;
            }

            // 進むモードか戻すモードのどちらかに限る（開始時に決めたモード）。
            // 指を動かすたび、指に最も近い候補を新しい目標にする。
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
            updateLongPan(_screenPosition);
        }

        /// <summary>
        /// 長押しの目標の印を、マスの中心ではなく指の位置に置く（毎フレーム。マップを動かしても指の位置のまま）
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
        /// 目標が画面の端にある時、マップを中央へ少し動かす。指が動いていない間は動かさない
        /// </summary>
        /// <param name="_screenPosition"></param>
        private void updateLongPan(Vector2 _screenPosition)
        {
            UserControlSetting settings = UserControlSetting.Current;
            if (Vector2.Distance(_screenPosition, longPanAnchor) < settings.LongPressPanThreshold)
            {
                return;
            }
            if (Time.unscaledTime - lastLongPanTime < settings.AutoFocusCooldown || !view.IsScreenPointNearEdge(_screenPosition, eventCamera, settings.AutoFocusEdgeMarginRate, out float depth))
            {
                return;
            }

            Vector2 center = new Vector2(Screen.width, Screen.height) * 0.5f;
            Vector2 direction = (center - _screenPosition).normalized;
            if (direction.sqrMagnitude <= 0f)
            {
                return;
            }

            // 指の動きと同じ向きにマップが動く。中央へ向かう向きに動かす。端に近いほど大きく動く
            view.PanBy(_screenPosition, _screenPosition + direction * settings.LongPressPanStep * (1f + depth), eventCamera);
            lastLongPanTime = Time.unscaledTime;
            longPanAnchor = _screenPosition;
            isLongTargetLocked = true;
        }

        /// <summary>
        /// 長押しの目標の印を出す・消す（位置はマップの座標）
        /// </summary>
        private void refreshLongMarkers()
        {
            // 目標の印：目標（候補）がある間だけ。進むは緑、戻すは赤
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
        /// 指を離した：目標までの道を進める（戻る道なら確認してから戻す）
        /// </summary>
        private void finishLongDistance()
        {
            isLongDistance = false;
            longPointerId = NoPointer;
            bool hasHeldLongEnough = isLongPressMode
                && Time.unscaledTime - longPressStartTime >= UserControlSetting.Current.LongPressCommitDelay;
            bool hasTarget = hasLongPreview && (hasLongPointerDragged || hasHeldLongEnough);
            hasLongPreview = false;
            hasLongTargetCell = false;
            hasLongPointerDragged = false;
            longPressStartTime = 0f;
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
            hasLongPointerDragged = false;
            longPressStartTime = 0f;
            refreshLongMarkers();
            map.ClearLongTarget();
        }

        /// <summary>
        /// もう1本の指の位置
        /// </summary>
        /// <param name="_pointerId"></param>
        private Vector2 getOtherPointer(int _pointerId)
        {
            foreach (var pair in viewPointers)
            {
                if (pair.Key != _pointerId)
                {
                    return pair.Value;
                }
            }
            return Vector2.zero;
        }
    }
}