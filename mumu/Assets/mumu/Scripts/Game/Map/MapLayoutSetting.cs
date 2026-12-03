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
        /// 拡大の上限（1 = 1マス 32px のまま）。小さいマップが画面いっぱいに大きくなりすぎないようにする。縮小は制限しない
        /// </summary>
        [Tooltip("拡大の上限（1 = 1マス 32px のまま）。小さいマップが大きくなりすぎないようにする。縮小は制限しない")]
        public float MaxZoomInScale = 1f;

        /// <summary>
        /// マップの一番下の段の下端から、画面の下までの距離（キャンバスのピクセル）。マップが画面に入らない時は、入るように自動で小さくなる
        /// </summary>
        [Tooltip("マップの一番下の段の下端から画面の下までの距離（キャンバスのピクセル）。マップが入らない時は自動で小さくなる")]
        public float BottomMarginPx = 120f;

        /// <summary>マス同士の間に足す隙間（px）。0 = 隙間なし。横と行の両方に入る</summary>
        [Tooltip("マス同士の間に足す隙間（px）。0 で隙間なし。横と行の両方に入る")]
        public float AdditionalCellSpacing = 0f;
    }
}
