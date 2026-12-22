using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// ブロックの経路の見た目（道の画像・足あと・光る枠）
    /// </summary>
    public class BlockPathView
    {
        private const string PawSpritePath = "Sprites/Common/paw";
        private const float PawSize = 14f;
        /// <summary>足あとを左右にずらす量（交互に並べる）</summary>
        private const float PawSideOffset = 4f;

        private static Sprite pawSprite = null;

        private readonly GameObject lineRoot;
        private readonly Image pathImage;
        private readonly Sprite pathStraight;
        private readonly Sprite pathRound;
        private readonly Sprite pathEnd;
        private readonly Image highlight;
        /// <summary>枠の普通の色（赤い予告を消した時に戻す）</summary>
        private readonly Color highlightBaseColor;

        /// <summary>ヒントの道がふわっと出る時間（秒）</summary>
        private const float HintFadeDuration = 0.4f;
        /// <summary>ヒントの道を出しているか（出た時だけフェードする）</summary>
        private bool isHintShown = false;
        private CancellationTokenSource hintFadeCts = null;
        private readonly CancellationToken destroyToken;

        /// <summary>経路上の足あと</summary>
        private RectTransform paw = null;
        private CancellationTokenSource highlightCts = null;
        /// <summary>Long Press の道を出している時は true（SetLine で普通の道に戻る）</summary>
        private bool isPreviewLine = false;

        /// <summary>ヒントの道の色（通ると普通の色に戻る。設定は UserControlSetting.HintLineColor）</summary>
        private static Color hintLineColor => UserControlSetting.Current.HintLineColor;
        /// <summary>道の普通の色（PathColor）</summary>
        private readonly Color normalLineColor = Color.white;
        /// <summary>進めない時の赤い道か</summary>
        private bool isStuckRed = false;

        /// <summary>
        /// 道の画像・足あと・枠を受け取る
        /// </summary>
        /// <param name="_lineRoot"></param>
        /// <param name="_pathImage"></param>
        /// <param name="_pathStraight"></param>
        /// <param name="_pathRound"></param>
        /// <param name="_pathEnd"></param>
        /// <param name="_highlight"></param>
        /// <param name="_destroyToken"></param>
        public BlockPathView(GameObject _lineRoot, Image _pathImage, Sprite _pathStraight, Sprite _pathRound, Sprite _pathEnd, Image _highlight, CancellationToken _destroyToken)
        {
            lineRoot = _lineRoot;
            pathImage = _pathImage;
            pathStraight = _pathStraight;
            pathRound = _pathRound;
            pathEnd = _pathEnd;
            highlight = _highlight;
            highlightBaseColor = _highlight.color;
            destroyToken = _destroyToken;
            // 道は上面の中心（lineRoot の原点）に、上面と同じ大きさで置く
            pathImage.rectTransform.anchoredPosition = Vector2.zero;
            pathImage.rectTransform.sizeDelta = new Vector2(MapLayout.CellSize, MapLayout.CellSize);
            // 光る枠は上面に合わせる（ブロックの中心から上面の中心まで）
            highlight.rectTransform.sizeDelta = new Vector2(MapLayout.CellSize, MapLayout.CellSize);
            highlight.rectTransform.anchoredPosition = -MapLayout.RectOffset(MapLayout.CellSize);
            normalLineColor = UserControlSetting.Current.PathColor;
            pathImage.color = normalLineColor;
        }

        /// <summary>
        /// 経路の道（前後のブロックへの方向、zero でその側なし）
        /// </summary>
        /// <param name="_isOnPath"></param>
        /// <param name="_toPrevious"></param>
        /// <param name="_toNext"></param>
        /// <param name="_hasPaw"></param>
        /// <param name="_pathStep"></param>
        public void SetLine(bool _isOnPath, Vector2Int _toPrevious, Vector2Int _toNext, bool _hasPaw, int _pathStep)
        {
            // Long Press の道を出している間は、経路の更新で上書きしない（ClearPreviewLine で戻す）
            if (isPreviewLine)
            {
                return;
            }
            lineRoot.SetActive(_isOnPath);
            if (!_isOnPath)
            {
                return;
            }

            pathImage.color = lineColor();
            showPath(_toPrevious, _toNext);
            setPaw(_toPrevious, _toNext, _hasPaw, _pathStep);
        }

        /// <summary>
        /// ヒントの道（経路の外にあるマスだけ。経路に乗ると SetLine で普通の色に戻る）
        /// </summary>
        /// <param name="_isHint"></param>
        /// <param name="_toPrevious"></param>
        /// <param name="_toNext"></param>
        public void SetHint(bool _isHint, Vector2Int _toPrevious, Vector2Int _toNext)
        {
            // 道を出している間は、ヒントで上書きしない
            if (isPreviewLine)
            {
                return;
            }
            if (!_isHint)
            {
                isHintShown = false;
                return;
            }

            lineRoot.SetActive(true);
            if (!isHintShown)
            {
                // 初めて出る時だけ、ふわっと出す
                isHintShown = true;
                fadeHintInAsync(TokenUtility.Restart(ref hintFadeCts, destroyToken)).Forget();
            }
            else
            {
                pathImage.color = hintLineColor;
            }
            showPath(_toPrevious, _toNext);
            if (paw != null)
            {
                paw.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// ヒントの道を透明から出す（途中で消えたら止める）
        /// </summary>
        /// <param name="_token"></param>
        private async UniTaskVoid fadeHintInAsync(CancellationToken _token)
        {
            for (float time = 0f; time < HintFadeDuration; time += Time.unscaledDeltaTime)
            {
                setPathAlpha(time / HintFadeDuration);
                if (await UniTask.Yield(PlayerLoopTiming.Update, _token).SuppressCancellationThrow())
                {
                    return;
                }
            }
            setPathAlpha(1f);
        }

        /// <summary>
        /// ヒントの道の透明度を変える（色は hintLineColor のまま）
        /// </summary>
        /// <param name="_alpha"></param>
        private void setPathAlpha(float _alpha)
        {
            pathImage.color = CommonUtility.WithAlpha(hintLineColor, _alpha);
        }

        /// <summary>
        /// 進めない時の道の色（赤。外すと普通の色に戻す）
        /// </summary>
        /// <param name="_isRed"></param>
        public void SetStuckRed(bool _isRed)
        {
            isStuckRed = _isRed;
            pathImage.color = lineColor();
        }

        /// <summary>
        /// 道の今の色（進めない時は戻す色）
        /// </summary>
        private Color lineColor()
        {
            return isStuckRed ? BlockColorSetting.Current.StuckPathColor : normalLineColor;
        }

        /// <summary>
        /// 多く戻る時に消える道を赤く出す（外すと普通の枠に戻す）
        /// </summary>
        /// <param name="_isVisible"></param>
        public void SetRewindPreview(bool _isVisible)
        {
            TokenUtility.Cancel(ref highlightCts);
            Color color = _isVisible ? UserControlSetting.Current.RewindColor : highlightBaseColor;
            highlight.color = color;
            highlight.gameObject.SetActive(_isVisible);
        }

        /// <summary>
        /// Long Press の道を外す（この後の SetLine と SetHint で普通の表示に戻す）
        /// </summary>
        public void ClearPreviewLine()
        {
            isPreviewLine = false;
        }

        /// <summary>
        /// Long Press の道を出す（色と向きは呼ぶ側が決める。ClearPreviewLine で戻す）
        /// </summary>
        /// <param name="_color"></param>
        /// <param name="_toPrevious"></param>
        /// <param name="_toNext"></param>
        public void SetPreviewLine(Color _color, Vector2Int _toPrevious, Vector2Int _toNext)
        {
            isPreviewLine = true;
            lineRoot.SetActive(true);
            pathImage.color = _color;
            showPath(_toPrevious, _toNext);
        }

        /// <summary>
        /// 次に進めるブロックの光る枠
        /// </summary>
        /// <param name="_isVisible"></param>
        /// <param name="_color"></param>
        public void SetHighlight(bool _isVisible, Color? _color = null)
        {
            if (!_isVisible)
            {
                TokenUtility.Cancel(ref highlightCts);
                highlight.gameObject.SetActive(false);
                return;
            }

            if (_color.HasValue)
            {
                highlight.color = _color.Value;
            }

            if (highlightCts == null)
            {
                highlight.gameObject.SetActive(true);
                highlightPulseAsync(TokenUtility.Ensure(ref highlightCts, destroyToken)).Forget();
            }
        }

        /// <summary>
        /// 光る枠の点滅を止める
        /// </summary>
        public void Cancel()
        {
            TokenUtility.Cancel(ref highlightCts);
        }

        /// <summary>
        /// 進む向きに足あとを置く
        /// </summary>
        /// <param name="_toPrevious"></param>
        /// <param name="_toNext"></param>
        /// <param name="_hasPaw"></param>
        /// <param name="_pathStep"></param>
        private void setPaw(Vector2Int _toPrevious, Vector2Int _toNext, bool _hasPaw, int _pathStep)
        {
            if (!_hasPaw)
            {
                if (paw != null)
                {
                    paw.gameObject.SetActive(false);
                }
                return;
            }

            if (paw == null)
            {
                Image pawImage = UiFactory.CreateImage("paw", lineRoot.transform, SpriteUtility.LoadCached(ref pawSprite, PawSpritePath), PawSize);
                // 足あとは経路の色（PathColor）
                pawImage.color = UserControlSetting.Current.PathColor;
                paw = pawImage.rectTransform;
            }

            // 次のマスへ向ける（先端は前のマスから来た向き）
            Vector2Int forward = _toNext != Vector2Int.zero ? _toNext : -_toPrevious;
            paw.gameObject.SetActive(forward != Vector2Int.zero);
            paw.localRotation = GimmickUtility.GetPlaneRotation(forward, -90f);

            // 左右の足を交互に
            float side = (_pathStep % 2 == 0 ? 1f : -1f) * PawSideOffset;
            paw.anchoredPosition = (Vector2)(paw.localRotation * new Vector3(side, 0f, 0f));
            paw.SetAsLastSibling();
        }

        /// <summary>
        /// 道の画像を、前後の向きに合わせて出す（直線・曲がり角・端）
        /// </summary>
        /// <param name="_toPrevious"></param>
        /// <param name="_toNext"></param>
        private void showPath(Vector2Int _toPrevious, Vector2Int _toNext)
        {
            bool hasPrevious = _toPrevious != Vector2Int.zero;
            bool hasNext = _toNext != Vector2Int.zero;
            pathImage.gameObject.SetActive(hasPrevious || hasNext);
            if (!hasPrevious && !hasNext)
            {
                return;
            }

            if (hasPrevious && hasNext)
            {
                if (_toPrevious == -_toNext)
                {
                    pathImage.sprite = pathStraight;
                    pathImage.rectTransform.localRotation = GimmickUtility.GetPlaneRotation(_toNext);
                }
                else
                {
                    pathImage.sprite = pathRound;
                    pathImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, getCornerAngle(_toPrevious, _toNext));
                }
            }
            else
            {
                Vector2Int direction = hasNext ? _toNext : _toPrevious;
                pathImage.sprite = pathEnd;
                pathImage.rectTransform.localRotation = GimmickUtility.GetPlaneRotation(direction);
            }
        }

        /// <summary>
        /// 曲がり角の回転（曲がり角の画像は右と下をつないでいる前提）
        /// </summary>
        /// <param name="_a"></param>
        /// <param name="_b"></param>
        private static float getCornerAngle(Vector2Int _a, Vector2Int _b)
        {
            Vector2 sum = toScreen(_a) + toScreen(_b);
            return Mathf.Atan2(sum.y, sum.x) * Mathf.Rad2Deg + 45f;
        }

        /// <summary>
        /// グリッドの向き → 画面の向き（エディタの下は画面の下）
        /// </summary>
        /// <param name="_direction"></param>
        private static Vector2 toScreen(Vector2Int _direction)
        {
            return new Vector2(_direction.x, -_direction.y);
        }

        /// <summary>
        /// 光る枠を点滅させる
        /// </summary>
        /// <param name="_token"></param>
        private async UniTaskVoid highlightPulseAsync(CancellationToken _token)
        {
            while (!await UniTask.Yield(PlayerLoopTiming.Update, _token).SuppressCancellationThrow())
            {
                // 全ブロックで位相をそろえる
                CommonUtility.SetGraphicAlpha(highlight, TweenAlpha.PingPong(Time.unscaledTime, BlockColorSetting.Current.HighlightPulseSpeed, BlockColorSetting.Current.HighlightMinAlpha));
            }
        }
    }
}
