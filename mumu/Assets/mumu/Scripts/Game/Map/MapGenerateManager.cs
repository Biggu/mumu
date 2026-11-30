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
        [SerializeField]
        private GameObject _viewOrderBase;

        /// <summary>
        /// 表示順の親を並べる。足りない分は _viewOrderBase を複製して作る（既にあるものは使う）
        /// </summary>
        /// <param name="_count"></param>
        public List<Transform> CreateOrders(int _count)
        {
            Transform root = generateRoot.transform;
            var result = new List<Transform>(_count);
            for (int i = 0; i < _count; i++)
            {
                string name = i == 0 ? "_viewOrder" : $"_viewOrder ({i})";
                Transform order = root.Find(name);
                if (order == null)
                {
                    order = Object.Instantiate(_viewOrderBase, root, false).transform;
                    order.name = name;
                }
                order.SetSiblingIndex(i);
                RectTransform rect = (RectTransform)order;
                var center = new Vector2(0.5f, 0.5f);
                rect.anchorMin = center;
                rect.anchorMax = center;
                rect.pivot = center;
                rect.sizeDelta = Vector2.zero;
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one;
                rect.localRotation = Quaternion.identity;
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
        public RingBlock CreateRingBlock()
        {
            return createRing<RingBlock>(RingBlockPath);
        }

        /// <summary>
        /// 枠のデコを生成する（高いデコか小さいデコ。プレハブがなければ null）
        /// </summary>
        /// <param name="_isTall"></param>
        public RingDeco CreateRingDeco(bool _isTall)
        {
            return createRing<RingDeco>(_isTall ? RingDecoTallPath : RingDecoSmallPath);
        }

        /// <summary>
        /// 枠のプレハブを生成する（プレハブがなければ null）
        /// </summary>
        /// <param name="_path"></param>
        private T createRing<T>(string _path) where T : Component
        {
            GameObject prefab = ResourceManager.Instance.Load<GameObject>(_path);
            if (prefab == null)
            {
                Debug.LogWarning($"[MapGenerateManager] 枠のプレハブがありません: {_path}");
                return null;
            }
            GameObject go = Object.Instantiate(prefab, generateRoot.transform, false);
            return go.GetComponent<T>();
        }
    }
}
