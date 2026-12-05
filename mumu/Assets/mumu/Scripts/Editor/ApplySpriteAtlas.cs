using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace mumu
{
    /// <summary>
    /// テーマごとのデコ画像（_2〜_9）と道の画像を、スプライトアトラスにまとめる（メニュー: mumu > Apply Sprite Atlas）
    /// </summary>
    public static class ApplySpriteAtlas
    {
        private const string ThemesFolder = "Assets/mumu/Resources/Sprites/Themes";
        private const string PathFolder = "Assets/mumu/Resources/Sprites/Path";
        private const string AtlasFolder = "Assets/mumu/Resources/Sprites/Atlas";
        private const string PathAtlasName = "path";
        private const int ThemeCount = 33;
        private const int DecoFirstSlot = 2;
        private const int DecoLastSlot = 9;

        /// <summary>
        /// 全テーマのデコと道の画像をアトラスにまとめて、パッキングする（作り直す）
        /// </summary>
        [MenuItem("Tool/Apply Sprite Atlas (All Themes)")]
        public static void ApplyAll()
        {
            Apply(1, ThemeCount);
            applyPath();
        }

        /// <summary>
        /// 指定したテーマ（_firstTheme〜_lastTheme）のデコのアトラスを作る
        /// </summary>
        /// <param name="_firstTheme"></param>
        /// <param name="_lastTheme"></param>
        private static void Apply(int _firstTheme, int _lastTheme)
        {
            ensureAtlasFolder();

            int count = 0;
            for (int theme = _firstTheme; theme <= _lastTheme; theme++)
            {
                SpriteAtlas atlas = buildAtlas(theme);
                if (atlas == null)
                {
                    continue;
                }
                AssetDatabase.SaveAssets();
                SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget);
                count++;
            }

            AssetDatabase.Refresh();
            Debug.Log($"[ApplySpriteAtlas] アトラスを {count} 個作りました: {AtlasFolder}");
        }

        /// <summary>
        /// 道の画像（Sprites/Path の画像すべて）を1つのアトラスにまとめる
        /// </summary>
        private static void applyPath()
        {
            ensureAtlasFolder();

            var sprites = new List<Object>();
            foreach (string file in Directory.GetFiles(PathFolder, "*.png"))
            {
                Sprite sprite = loadSingleSprite(PathFolder + "/" + Path.GetFileName(file));
                if (sprite != null)
                {
                    sprites.Add(sprite);
                }
            }
            if (sprites.Count == 0)
            {
                Debug.LogWarning($"[ApplySpriteAtlas] 道の画像がありません: {PathFolder}");
                return;
            }

            SpriteAtlas atlas = createAtlas(AtlasFolder + "/" + PathAtlasName + ".spriteatlas", sprites);
            AssetDatabase.SaveAssets();
            SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget);
            AssetDatabase.Refresh();
            Debug.Log($"[ApplySpriteAtlas] 道のアトラスを作りました（{sprites.Count} 枚）: {AtlasFolder}");
        }

        /// <summary>
        /// アトラスの保存先フォルダが無ければ作る
        /// </summary>
        private static void ensureAtlasFolder()
        {
            if (!AssetDatabase.IsValidFolder(AtlasFolder))
            {
                Directory.CreateDirectory(AtlasFolder);
                AssetDatabase.Refresh();
            }
        }

        /// <summary>
        /// 画像を取り込み直して、1枚の静止画の設定になっているか確かめてから返す（違えば null）
        /// </summary>
        /// <param name="_path"></param>
        private static Sprite loadSingleSprite(string _path)
        {
            if (!File.Exists(_path))
            {
                return null;
            }
            AssetDatabase.ImportAsset(_path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(_path) as TextureImporter;
            if (importer == null || importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
            {
                Debug.LogWarning($"[ApplySpriteAtlas] 1枚の静止画になっていないので飛ばします: {_path}");
                return null;
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(_path);
        }

        /// <summary>
        /// 1テーマ分のデコ（_2〜_9）をまとめたアトラスを作る（デコが無ければ null）
        /// </summary>
        /// <param name="_theme"></param>
        private static SpriteAtlas buildAtlas(int _theme)
        {
            string id = _theme.ToString("000000");
            var sprites = new List<Object>();
            for (int slot = DecoFirstSlot; slot <= DecoLastSlot; slot++)
            {
                Sprite sprite = loadSingleSprite(ThemesFolder + "/theme_" + id + "/" + id + "_" + slot + ".png");
                if (sprite != null)
                {
                    sprites.Add(sprite);
                }
            }
            if (sprites.Count == 0)
            {
                return null;
            }
            return createAtlas(AtlasFolder + "/theme_" + id + "_deco.spriteatlas", sprites);
        }

        /// <summary>
        /// 同じ設定でアトラスを作り直して、画像を入れる
        /// </summary>
        /// <param name="_atlasPath"></param>
        /// <param name="_sprites"></param>
        private static SpriteAtlas createAtlas(string _atlasPath, List<Object> _sprites)
        {
            if (AssetDatabase.LoadAssetAtPath<SpriteAtlas>(_atlasPath) != null)
            {
                AssetDatabase.DeleteAsset(_atlasPath);
            }

            var atlas = new SpriteAtlas();
            atlas.SetPackingSettings(new SpriteAtlasPackingSettings
            {
                blockOffset = 1,
                enableRotation = false,
                enableTightPacking = false,
                padding = 8,
            });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings
            {
                readable = false,
                generateMipMaps = false,
                sRGB = true,
                filterMode = FilterMode.Point,
            });
            atlas.SetIncludeInBuild(true);
            AssetDatabase.CreateAsset(atlas, _atlasPath);
            SpriteAtlasExtensions.Add(atlas, _sprites.ToArray());
            return atlas;
        }
    }
}
