using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// マップの外の枠の土台（ring_block。経路・ギミックは持たない）
    /// </summary>
    public class RingBlock : MonoBehaviour
    {
        private Image baseImage = null;
        private bool isReady = false;

        /// <summary>
        /// 子の部品を探す（最初の1回だけ）
        /// </summary>
        private void prepare()
        {
            if (isReady)
            {
                return;
            }
            isReady = true;
            baseImage = transform.Find("base").GetComponent<Image>();
            baseImage.raycastTarget = false;
        }

        /// <summary>
        /// 土台を設定して表示する
        /// </summary>
        /// <param name="_base"></param>
        public void Show(Sprite _base)
        {
            prepare();
            gameObject.SetActive(true);

            baseImage.sprite = _base;
            baseImage.enabled = _base != null;
            baseImage.color = Block.ObstructTint;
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
