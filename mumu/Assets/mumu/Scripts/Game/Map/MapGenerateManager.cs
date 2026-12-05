using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// マップのブロック・枠と、表示順の親（_viewOrder）の生成
    /// </summary>
    public class MapGenerateManager : MonoBehaviour
    {
        /// <summary>マップの外の枠の土台のプレハブ（Resources から）</summary>
        private const string RingBlockPath = "Prefabs/InGame/ring_block";
        /// <summary>マップの外の枠の高いデコのプレハブ（Resources から）</summary>
        private const string RingDecoTallPath = "Prefabs/InGame/ring_deco_tall";
        /// <summary>マップの外の枠の小さい・普通のデコのプレハブ（Resources から）</summary>
        private const string RingDecoSmallPath = "Prefabs/InGame/ring_deco_small";

        [SerializeField]
        private Image bg;
        [SerializeField]
        private GameObject generateRoot;
        /// <summary>ドラッグ・長押しの操作範囲の円（マップの中心に出す。この下に置く）</summary>
        [SerializeField]
        private Image dragArea = null;

        /// <summary>操作範囲の円</summary>
        public Image DragArea => dragArea;

        /// <summary>
        /// 表示順の親（_viewOrder0, _viewOrder1, …）を generateRoot の下に並べる。無いものは作る。
        /// 番号の小さい親ほど奥（先に描く）
        /// </summary>
        /// <param name="_count"></param>
        public List<Transform> CreateOrders(int _count)
        {
            Transform root = generateRoot.transform;
            var result = new List<Transform>(_count);
            for (int i = 0; i < _count; i++)
            {
                string name = $"_viewOrder{i}";
                Transform order = root.Find(name);
                if (order == null)
                {
                    var go = new GameObject(name, typeof(RectTransform));
                    order = go.transform;
                    order.SetParent(root, false);
                    RectTransform rect = (RectTransform)order;
                    rect.anchorMin = Vector2.zero;
                    rect.anchorMax = Vector2.one;
                    rect.offsetMin = Vector2.zero;
                    rect.offsetMax = Vector2.zero;
                    rect.localScale = Vector3.one;
                    rect.localRotation = Quaternion.identity;
                }
                order.SetSiblingIndex(i);
                result.Add(order);
            }
            return result;
        }

        /// <summary>
        /// マスのブロックを指定の親に生成する
        /// </summary>
        /// <param name="_prefab"></param>
        /// <param name="_parent"></param>
        public Block CreateBlock(Block _prefab, Transform _parent)
        {
            return Object.Instantiate(_prefab, _parent);
        }

        /// <summary>
        /// 背景にテーマの絵を出す（ブロックの後ろに回す）
        /// </summary>
        /// <param name="_sprites"></param>
        public void ShowBackground(ThemeSprites _sprites)
        {
            ThemeBackground.Show(bg, _sprites);
            bg.transform.SetAsFirstSibling();
        }

        /// <summary>
        /// 背景をドラッグの受け口にするか
        /// </summary>
        /// <param name="_isTarget"></param>
        public void SetBackgroundRaycast(bool _isTarget)
        {
            bg.raycastTarget = _isTarget;
        }

        /// <summary>
        /// 枠の土台を生成する（プレハブがなければ null）
        /// </summary>
        /// <param name="_parent"></param>
        public RingBlock CreateRingBlock(Transform _parent)
        {
            return createRing<RingBlock>(RingBlockPath, _parent);
        }

        /// <summary>
        /// 枠のデコを生成する（高いデコか小さいデコ。プレハブがなければ null）
        /// </summary>
        /// <param name="_isTall"></param>
        /// <param name="_parent"></param>
        public RingDeco CreateRingDeco(bool _isTall, Transform _parent)
        {
            return createRing<RingDeco>(_isTall ? RingDecoTallPath : RingDecoSmallPath, _parent);
        }

        /// <summary>
        /// 枠のプレハブを生成する（プレハブがなければ null）
        /// </summary>
        /// <param name="_path"></param>
        /// <param name="_parent"></param>
        private T createRing<T>(string _path, Transform _parent) where T : Component
        {
            GameObject prefab = ResourceManager.Instance.Load<GameObject>(_path);
            if (prefab == null)
            {
                Debug.LogWarning($"[MapGenerateManager] 枠のプレハブがありません: {_path}");
                return null;
            }
            GameObject go = Object.Instantiate(prefab, _parent, false);
            return go.GetComponent<T>();
        }
    }
}
