using System;
using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// マップの外の枠の土台（ring_block。経路・ギミックは持たない）
    /// </summary>
    public class RingBlock : MonoBehaviour
    {
        /// <summary>マスの経路画像（通れないブロックと枠の経路。土台の上、デコの下）</summary>
        [SerializeField]
        private Image cellPathImage;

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
            ((RectTransform)baseImage.transform).anchoredPosition += new Vector2(0f, MapLayoutSetting.Current.RingPaddingY);
            baseImage.raycastTarget = false;
            cellPathImage.raycastTarget = false;
            cellPathImage.gameObject.SetActive(false);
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
            baseImage.color = BlockColorSetting.Current.RingTint;
        }

        /// <summary>
        /// 通れないブロックと枠の経路を出す（周りの同じ仲間とつながる時だけ）
        /// </summary>
        /// <param name="_cell"></param>
        /// <param name="_themeId"></param>
        /// <param name="_isMember"></param>
        public void SetObstructPath(Vector2Int _cell, int _themeId, Func<Vector2Int, bool> _isMember)
        {
            prepare();
            bool isShown = BlockPathFace.HasConnection(_cell, _isMember);
            cellPathImage.gameObject.SetActive(isShown);
            if (!isShown)
            {
                return;
            }

            BlockPathFace.Apply(cellPathImage, _themeId, _cell, _isMember);
            cellPathImage.color = BlockColorSetting.Current.ObstructPathColor;
            cellPathImage.transform.SetSiblingIndex(baseImage.transform.GetSiblingIndex() + 1);
        }

        /// <summary>
        /// 進めない時は薄くする（外すと普通の濃さに戻す）
        /// </summary>
        /// <param name="_isDimmed"></param>
        public void SetDimmed(bool _isDimmed)
        {
            gameObject.GetOrAddComponent<CanvasGroup>().alpha = _isDimmed ? BlockColorSetting.Current.StuckDimAlpha : 1f;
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
