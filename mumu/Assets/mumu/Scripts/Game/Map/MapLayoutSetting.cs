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

        /// <summary>通れないブロックと枠の経路の色（画像の色に掛ける。暗くする）</summary>
        [Tooltip("通れないブロックと枠の経路の色（画像の色に掛ける。暗くする）")]
        public Color ObstructPathColor = new Color(0.5f, 0.46f, 0.5f);

        /// <summary>マップの下の経路の太さ（マップと枠の外側のマス数）</summary>
        [Tooltip("マップの下の経路の太さ（マップと枠の外側のマス数）")]
        public int BasePathThickness = 1;

        [Header("ブロックの見た目の位置（Y を上へ。px。経路・枠の線は動かない）")]
        [Tooltip("通るブロック（Start・Goal を含む）の上へ上げる量（px）")]
        public float BlockPaddingY = 0f;
        [Tooltip("橋の上へ上げる量（px）")]
        public float BridgePaddingY = 0f;
        [Tooltip("水の上へ上げる量（px）")]
        public float WaterPaddingY = 0f;
        [Tooltip("通れないブロック（岩・木など）の上へ上げる量（px）")]
        public float ObstructPaddingY = 0f;
        [Tooltip("マップを囲む枠のブロックの上へ上げる量（px）")]
        public float RingPaddingY = 0f;
    }
}
