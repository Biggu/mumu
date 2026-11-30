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
            decoImage.gameObject.SetActive(_deco != null);
            decoShadow.gameObject.SetActive(_deco != null);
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
        /// 表示を消す（再利用のため残す）
        /// </summary>
        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
