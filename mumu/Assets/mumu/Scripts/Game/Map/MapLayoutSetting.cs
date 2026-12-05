using UnityEngine;

namespace mumu
{
    /// <summary>
    /// マップの並びの設定（ScriptableObject。Resources/Settings/MapLayoutSetting）
    /// </summary>
    [CreateAssetMenu(fileName = "MapLayoutSetting", menuName = "mumu/Map Layout Setting")]
    public class MapLayoutSetting : ScriptableObject
    {
        /// <summary>設定のパス（Resources から）</summary>
        public const string ResourcePath = "Settings/MapLayoutSetting";

        private static MapLayoutSetting current = null;

        /// <summary>今の設定（Resources から読む）</summary>
        public static MapLayoutSetting Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<MapLayoutSetting>(ResourcePath);
                }
                return current;
            }
        }

        /// <summary>
        /// マップを中央に置いた後、下へ下げる距離（キャンバスのピクセル）。ヘッダーの分で中心をずらす
        /// </summary>
        [Tooltip("マップを中央に置いた後、下へ下げる距離（キャンバスのピクセル）。ヘッダーの分で中心をずらす")]
        public float MarginPx = 0f;

        /// <summary>マス同士の間に足す隙間（px）。0 = 隙間なし。横と行の両方に入る</summary>
        [Tooltip("マス同士の間に足す隙間（px）。0 で隙間なし。横と行の両方に入る")]
        public float AdditionalCellSpacing = 0f;
    }
}
