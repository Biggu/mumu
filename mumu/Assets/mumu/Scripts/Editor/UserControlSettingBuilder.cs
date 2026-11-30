using UnityEditor;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// マップの操作の設定のアセット（Resources/Settings/UserControlSetting.asset）を作る。無い時だけ作る（中身の数値は残る）
    /// </summary>
    [InitializeOnLoad]
    public static class UserControlSettingBuilder
    {
        private const string Folder = "Assets/mumu/Resources/Settings";
        private const string AssetPath = Folder + "/UserControlSetting.asset";

        /// <summary>
        /// コンパイル後に、無ければ作る
        /// </summary>
        static UserControlSettingBuilder()
        {
            EditorApplication.delayCall += create;
        }

        /// <summary>
        /// 設定のアセットを作る（メニューからも作れる）
        /// </summary>
        [MenuItem("mumu/Create User Control Setting")]
        public static void create()
        {
            if (AssetDatabase.LoadAssetAtPath<UserControlSetting>(AssetPath) != null)
            {
                return;
            }
            EditorAssetUtility.EnsureFolder(Folder);
            AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<UserControlSetting>(), AssetPath);
            AssetDatabase.SaveAssets();
        }
    }
}
