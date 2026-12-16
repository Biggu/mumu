using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// マップの表示（画面に合わせて固定。移動・拡大縮小はしない）
    /// </summary>
    public class MapViewController : MonoBehaviour
    {
        /// <summary>マップを表示する領域の幅（px。ヘッダーの分を除く）</summary>
        public const float MapAreaWidth = 720f;
        /// <summary>マップを表示する領域の高さ（px。ヘッダーの分を除く）</summary>
        public const float MapAreaHeight = 1000f;
        /// <summary>マップの左右にあける余白（px）</summary>
        public const float SideMarginPx = 20f;

        /// <summary>
        /// マップ全体が表示領域の四隅に届く倍率（ゲーム・おにわ・タイトルで共通）
        /// </summary>
        /// <param name="_bounds"></param>
        public static float GetFitScale(Rect _bounds)
        {
            // 空のマップ（範囲が 0）で割らないように、最小 1 とする
            float width = Mathf.Max(_bounds.width, 1f);
            float height = Mathf.Max(_bounds.height, 1f);
            return Mathf.Min((MapAreaWidth - 2f * SideMarginPx) / width, MapAreaHeight / height);
        }

        /// <summary>移動・拡大する対象（自身）</summary>
        private RectTransform content = null;
        private RectTransform viewport = null;
        private IMapCameraTarget map = null;
        private Rect bounds;
        private float fitScale = 1f;

        /// <summary>現在の倍率（画面に合わせた固定値）</summary>
        public float Scale => content.localScale.x;
        /// <summary>マップ全体が入る倍率（固定）</summary>
        public float FitScale => fitScale;

        /// <summary>
        /// 経路の先端位置を viewport ローカル座標で取得する（pivot 基準）
        /// </summary>
        public Vector2 GetHeadViewportPosition()
        {
            return content.anchoredPosition + map.GetFocusPosition() * Scale;
        }

        /// <summary>
        /// 指定したスクリーン位置を、マップのローカル座標へ変換
        /// </summary>
        /// <param name="_screenPosition"></param>
        /// <param name="_camera"></param>
        public Vector2 ScreenToContentPosition(Vector2 _screenPosition, Camera _camera)
        {
            Vector2 viewportPosition = toViewport(_screenPosition, _camera);
            return (viewportPosition - content.anchoredPosition) / content.localScale.x;
        }

        /// <summary>
        /// 初期化。マップ全体が表示領域の四隅に届く倍率で、中央に置く（MarginPx だけ下げる）
        /// </summary>
        /// <param name="_viewport"></param>
        /// <param name="_map"></param>
        public void Setup(RectTransform _viewport, IMapCameraTarget _map)
        {
            content = (RectTransform)transform;
            viewport = _viewport;
            map = _map;
            bounds = map.GetContentBounds();

            fitScale = GetFitScale(bounds);
            setScale(fitScale);
            // マップの中心を表示の中心に置き、MarginPx だけ下げる
            Vector2 center = viewport.rect.center;
            float x = center.x - bounds.center.x * fitScale;
            float y = center.y - bounds.center.y * fitScale - MapLayoutSetting.Current.MarginPx;
            content.anchoredPosition = new Vector2(x, y);
        }

        /// <summary>
        /// クリア時に、指定したマス（2匹のパグ）へ寄る。_visibleWidth の幅が画面に映る倍率まで、なめらかに移動する
        /// </summary>
        /// <param name="_position"></param>
        /// <param name="_visibleWidth"></param>
        /// <param name="_duration"></param>
        /// <param name="_token"></param>
        public async UniTask ZoomToAsync(Vector2 _position, float _visibleWidth, float _duration, CancellationToken _token)
        {
            Vector2 startPosition = content.anchoredPosition;
            float startScale = content.localScale.x;
            float scale = viewport.rect.width / Mathf.Max(1f, _visibleWidth);
            Vector2 targetPosition = -_position * scale;
            float time = 0f;

            while (time < _duration)
            {
                if (await UniTask.Yield(PlayerLoopTiming.Update, _token).SuppressCancellationThrow())
                {
                    return;
                }
                time += Time.unscaledDeltaTime;

                // ease out
                float t = 1f - Mathf.Pow(1f - Mathf.Clamp01(time / _duration), 3f);
                setScale(Mathf.Lerp(startScale, scale, t));
                content.anchoredPosition = Vector2.Lerp(startPosition, targetPosition, t);
            }
            setScale(scale);
            content.anchoredPosition = targetPosition;
        }

        /// <summary>
        /// 指定の位置へ _visibleWidth の倍率まで寄せ、そのあと _isDone になるまで追いかける（_isSkip で途中で止める）
        /// </summary>
        /// <param name="_getPosition"></param>
        /// <param name="_isDone"></param>
        /// <param name="_isSkip"></param>
        /// <param name="_visibleWidth"></param>
        /// <param name="_panDuration"></param>
        /// <param name="_token"></param>
        public async UniTask FollowAsync(Func<Vector2> _getPosition, Func<bool> _isDone, Func<bool> _isSkip, float _visibleWidth, float _panDuration, CancellationToken _token)
        {
            Vector2 startPosition = content.anchoredPosition;
            float startScale = content.localScale.x;
            float scale = viewport.rect.width / Mathf.Max(1f, _visibleWidth);
            float time = 0f;

            // 寄せは必ず _panDuration まで行い、そのあと到着するまで追いかける（時間制限なし）
            while (!_isSkip() && (time < _panDuration || !_isDone()))
            {
                if (await UniTask.Yield(PlayerLoopTiming.Update, _token).SuppressCancellationThrow())
                {
                    return;
                }
                time += Time.unscaledDeltaTime;

                // ease out で寄せてから、位置に合わせて追いかける（pan が終わると t = 1 で目標ちょうど）
                float t = 1f - Mathf.Pow(1f - Mathf.Clamp01(time / _panDuration), 3f);
                float currentScale = Mathf.Lerp(startScale, scale, t);
                setScale(currentScale);
                Vector2 targetPosition = -_getPosition() * currentScale;
                content.anchoredPosition = Vector2.Lerp(startPosition, targetPosition, t);
            }
        }

        /// <summary>
        /// 倍率を設定
        /// </summary>
        /// <param name="_scale"></param>
        private void setScale(float _scale)
        {
            content.localScale = new Vector3(_scale, _scale, 1f);
        }

        /// <summary>
        /// スクリーン座標 → viewport のローカル座標
        /// </summary>
        /// <param name="_screenPosition"></param>
        /// <param name="_camera"></param>
        private Vector2 toViewport(Vector2 _screenPosition, Camera _camera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(viewport, _screenPosition, _camera, out Vector2 local);
            return local;
        }
    }
}
