using UnityEngine;

namespace mumu
{
    /// <summary>
    /// GameObject の拡張メソッド
    /// </summary>
    public static class GameObjectExtension
    {
        /// <summary>
        /// コンポーネントを取得し、無ければ追加する
        /// </summary>
        /// <param name="_gameObject"></param>
        public static T GetOrAddComponent<T>(this GameObject _gameObject) where T : Component
        {
            T component = _gameObject.GetComponent<T>();
            if (component == null)
            {
                component = _gameObject.AddComponent<T>();
            }
            return component;
        }

        /// <summary>
        /// 表示が違う時だけ、表示・非表示を切り替える
        /// </summary>
        /// <param name="_gameObject"></param>
        /// <param name="_isActive"></param>
        public static void SetActiveIfChanged(this GameObject _gameObject, bool _isActive)
        {
            if (_gameObject.activeSelf != _isActive)
            {
                _gameObject.SetActive(_isActive);
            }
        }
    }
}
