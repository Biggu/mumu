using UnityEditor;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// マップの並びの設定のアセット（Resources/Settings/MapLayoutSetting.asset）を作る。無い時だけ作る（中身の数値は残る）
    /// </summary>
    [InitializeOnLoad]
    public static class MapLayoutSettingBuilder
    {
        private const string Folder = "Assets/mumu/Resources/Settings";
        private const string AssetPath = Folder + "/MapLayoutSetting.asset";

        /// <summary>
        /// コンパイル後に、無ければ作る
        /// </summary>
        static MapLayoutSettingBuilder()
        {
            EditorApplication.delayCall += create;
        }

        /// <summary>
        /// 設定のアセットを作る（メニューからも作れる）
        /// </summary>
        [MenuItem("mumu/Create Map Layout Setting")]
        public static void create()
        {
            if (AssetDatabase.LoadAssetAtPath<MapLayoutSetting>(AssetPath) != null)
            {
                return;
            }
            EditorAssetUtility.EnsureFolder(Folder);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MapLayoutSetting>(), AssetPath);
            AssetDatabase.SaveAssets();
        }
    }
}
