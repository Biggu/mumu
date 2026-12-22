using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// マップの外の枠のデコ（ring_deco_small・ring_deco_tall）。大きさと位置はテーマごとの DecoSetting で決める
    /// </summary>
    public class RingDeco : MonoBehaviour
    {
        /// <summary>デコの下に出す影（デコより前に描く）</summary>
        [SerializeField]
        private Image decoShadow = null;
        [SerializeField]
        private Image decoImage = null;
        /// <summary>進めない時に隠しているか</summary>
        private bool isHiddenByStuck = false;
        /// <summary>薄さ用（初めて使う時に付けて、使い回す）</summary>
        private CanvasGroup fadeGroup = null;

        /// <summary>
        /// デコを設定して表示する（画像の元の大きさにして、テーマの設定で大きさと位置を決める）
        /// </summary>
        /// <param name="_deco"></param>
        /// <param name="_themeId"></param>
        /// <param name="_decoIndex"></param>
        public void Show(Sprite _deco, int _themeId, int _decoIndex)
        {
            gameObject.SetActive(true);
            decoImage.raycastTarget = false;
            decoImage.sprite = _deco;
            applyActive();
            if (_deco == null)
            {
                return;
            }

            DecoEntry setting = DecoSetting.Current.Get(_themeId, _decoIndex);
            decoImage.SetNativeSize();
            applyTransform(decoImage.rectTransform, setting.Deco);
            applyTransform(decoShadow.rectTransform, setting.Shadow);
        }

        /// <summary>
        /// 進めない時は隠す（外すと元に戻す）
        /// </summary>
        /// <param name="_isHidden"></param>
        public void SetHiddenByStuck(bool _isHidden)
        {
            isHiddenByStuck = _isHidden;
            applyActive();
        }

        /// <summary>
        /// デコと影の表示（デコの絵があって、隠していない時だけ出す）
        /// </summary>
        private void applyActive()
        {
            bool isShown = !isHiddenByStuck && decoImage.sprite != null;
            decoImage.gameObject.SetActive(isShown);
            decoShadow.gameObject.SetActive(isShown);
        }

        /// <summary>
        /// 大きさ（倍率）と位置（マップの単位）を当てる
        /// </summary>
        /// <param name="_rect"></param>
        /// <param name="_transform"></param>
        private static void applyTransform(RectTransform _rect, DecoTransform _transform)
        {
            _rect.localScale = new Vector3(_transform.Scale.x, _transform.Scale.y, 1f);
            _rect.anchoredPosition = _transform.Position;
        }

        /// <summary>
        /// 薄くする（ドラッグ・長押しの目標の近く）。外すと元に戻す
        /// </summary>
        /// <param name="_isFaded"></param>
        public void SetFaded(bool _isFaded)
        {
            if (fadeGroup == null)
            {
                fadeGroup = gameObject.GetOrAddComponent<CanvasGroup>();
            }
            fadeGroup.alpha = _isFaded ? BlockColorSetting.Current.StuckDimAlpha : 1f;
        }

        /// <summary>
        /// 表示を消す（再利用のため残す）
        /// </summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
