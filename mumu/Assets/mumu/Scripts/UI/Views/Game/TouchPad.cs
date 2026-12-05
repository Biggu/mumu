using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// 画面を触っている間、触った場所に出る操作の輪（経路をドラッグした向きにつまみが動く）
    /// </summary>
    public class TouchPad : MonoBehaviour
    {
        /// <summary>輪の画像</summary>
        [SerializeField]
        private Image baseImage = null;
        /// <summary>つまみの画像（輪の子に置く）</summary>
        [SerializeField]
        private Image knobImage = null;

        /// <summary>経路をドラッグした量（押した場所から今の指まで）</summary>
        private Vector2 dragOffset = Vector2.zero;
        /// <summary>輪を出す場所（画面の座標）</summary>
        private Vector2 centerScreen = Vector2.zero;
        /// <summary>輪を出しているか（先端に近い時は出さない）</summary>
        private bool isShown = false;
        private Canvas canvas = null;
        private RectTransform rectTransform = null;

        /// <summary>
        /// 初期化
        /// </summary>
        private void Awake()
        {
            canvas = GetComponentInParent<Canvas>();
            rectTransform = (RectTransform)transform;
        }

        /// <summary>
        /// 触った時に、その場所へ輪を出す（先端に近ければ出さない）
        /// </summary>
        /// <param name="_screenPosition"></param>
        /// <param name="_headScreenPosition"></param>
        public void Show(Vector2 _screenPosition, Vector2 _headScreenPosition)
        {
            centerScreen = _screenPosition;
            dragOffset = Vector2.zero;
            isShown = Vector2.Distance(_screenPosition, _headScreenPosition) >= UserControlSetting.Current.TouchPadHideNearHead;
        }

        /// <summary>
        /// 指を離した時に、輪を隠す
        /// </summary>
        public void Hide()
        {
            isShown = false;
            dragOffset = Vector2.zero;
        }

        /// <summary>
        /// 経路をドラッグした量を設定（つまみはこの向きに動く）
        /// </summary>
        /// <param name="_offset"></param>
        public void SetDragOffset(Vector2 _offset)
        {
            dragOffset = _offset;
        }

        /// <summary>
        /// ドラッグを止めた時に、つまみを中央へ戻す
        /// </summary>
        public void ResetDragOffset()
        {
            dragOffset = Vector2.zero;
        }

        /// <summary>
        /// 毎フレーム、輪とつまみを設定に合わせて表示する
        /// </summary>
        private void Update()
        {
            UserControlSetting settings = UserControlSetting.Current;
            bool isVisible = settings.TouchPadEnabled && isShown;
            baseImage.enabled = isVisible;
            knobImage.enabled = isVisible;
            if (!isVisible)
            {
                return;
            }

            RectTransform parent = (RectTransform)transform.parent;
            Camera eventCamera = canvas.worldCamera;
            float size = settings.TouchPadSize;
            RectTransform rect = rectTransform;
            rect.sizeDelta = new Vector2(size, size);
            baseImage.color = new Color(1f, 1f, 1f, settings.TouchPadAlpha);

            // 輪は触った場所に固定する
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, centerScreen, eventCamera, out Vector2 ringLocal))
            {
                return;
            }
            rect.localPosition = ringLocal;

            // つまみは経路をドラッグした向き（TouchPadMaxDistance まで）に動く
            RectTransform knobRect = knobImage.rectTransform;
            knobRect.sizeDelta = new Vector2(size * settings.TouchPadKnobSizeRate, size * settings.TouchPadKnobSizeRate);
            Vector2 offset = dragOffset;
            if (offset.magnitude > settings.TouchPadMaxDistance)
            {
                offset = offset.normalized * settings.TouchPadMaxDistance;
            }
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, centerScreen + offset, eventCamera, out Vector2 knobLocal))
            {
                knobRect.anchoredPosition = knobLocal - ringLocal;
            }
            knobImage.color = new Color(1f, 1f, 1f, Mathf.Min(1f, settings.TouchPadAlpha * settings.TouchPadKnobAlphaRate));
        }
    }
}
