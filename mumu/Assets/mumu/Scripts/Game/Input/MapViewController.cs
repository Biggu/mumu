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
        /// <summary>初期表示でマップが画面に占める割合（横）</summary>
        private static float FitRateX => UserControlSetting.Current.FitRateX;
        /// <summary>初期表示でマップが画面に占める割合（縦）</summary>
        private static float FitRateY => UserControlSetting.Current.FitRateY;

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
        /// 初期化。マップ全体が画面の FitRate 内に入る倍率で、中央に固定する（_startScale は使わない）
        /// </summary>
        /// <param name="_viewport"></param>
        /// <param name="_map"></param>
        /// <param name="_startScale"></param>
        public void Setup(RectTransform _viewport, IMapCameraTarget _map, float _startScale = 0f)
        {
            content = (RectTransform)transform;
            viewport = _viewport;
            map = _map;
            bounds = map.GetContentBounds();

            fitScale = Mathf.Min(
                viewport.rect.width * FitRateX / bounds.width,
                viewport.rect.height * FitRateY / bounds.height);
            // 小さいマップが大きくなりすぎないように、拡大の上限で止める（縮小は制限しない）
            fitScale = Mathf.Min(fitScale, MapLayoutSetting.Current.MaxZoomInScale);
            setScale(fitScale);
            // 横は中央、縦は一番下の段の下端を画面の下から BottomMarginPx だけ上に置く（入らない時は余白を小さくする）
            float mapHeight = bounds.height * fitScale;
            float margin = Mathf.Clamp(MapLayoutSetting.Current.BottomMarginPx, 0f, Mathf.Max(0f, viewport.rect.height - mapHeight));
            float x = -bounds.center.x * fitScale;
            float y = viewport.rect.yMin + margin - bounds.yMin * fitScale;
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
