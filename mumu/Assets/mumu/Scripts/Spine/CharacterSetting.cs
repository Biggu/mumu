using UnityEngine;

namespace mumu
{
    /// <summary>
    /// パグの表示サイズの設定（ScriptableObject。Resources/Settings/CharacterSetting）
    /// </summary>
    [CreateAssetMenu(fileName = "CharacterSetting", menuName = "mumu/Character Setting")]
    public class CharacterSetting : ScriptableObject
    {
        /// <summary>設定のパス（Resources から）</summary>
        public const string ResourcePath = "Settings/CharacterSetting";

        private static CharacterSetting current = null;

        /// <summary>今の設定（Resources から読む）</summary>
        public static CharacterSetting Current
        {
            get
            {
                if (current == null)
                {
                    current = Resources.Load<CharacterSetting>(ResourcePath);
                }
                return current;
            }
        }

        /// <summary>マップ上のプレイヤーのパグの大きさ（px）</summary>
        [Tooltip("マップ上のプレイヤーのパグの大きさ（px）")]
        public float PlayerPugSize = 44f;

        /// <summary>箱庭のパグの大きさ（px）</summary>
        [Tooltip("箱庭のパグの大きさ（px）")]
        public float GardenPugSize = 44f;

        /// <summary>箱庭で装備中のマークの大きさ（px）</summary>
        [Tooltip("箱庭で装備中のマークの大きさ（px）")]
        public float GardenEquippedMarkSize = 22f;

        /// <summary>箱庭で装備中のマークの高さ（パグの中心からの Y 位置 px）</summary>
        [Tooltip("箱庭で装備中のマークの高さ（パグの中心からの Y 位置 px）")]
        public float GardenEquippedMarkY = 46f;

        /// <summary>ステージマップのパグの大きさ（px）</summary>
        [Tooltip("ステージマップのパグの大きさ（px）")]
        public float StageMapPugSize = 64f;

        /// <summary>ステージマップのパグの表示位置の Y ずらし（px）</summary>
        [Tooltip("ステージマップのパグの表示位置の Y ずらし（px）")]
        public float StageMapPugOffsetY = 34f;
    }
}
