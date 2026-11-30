using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// 長押しの円・印・巻き戻しボタンのプレハブを作る（メニューから実行。作成済みのものは残す）
    /// </summary>
    public static class Generate1130Prefabs
    {
        private const string Folder = "Assets/mumu/Resources/Prefabs/InGame";
        private const string RingPath = Folder + "/long_press_ring.prefab";
        private const string ToggleButtonPath = Folder + "/rewind_toggle_button.prefab";
        private const string TouchTargetPath = Folder + "/long_touch_target_iso.prefab";

        /// <summary>
        /// プレハブを作る（mumu/generate1130prefabs から実行）
        /// </summary>
        [MenuItem("mumu/generate1130prefabs")]
        public static void Build()
        {
            EditorAssetUtility.EnsureFolder(Folder);
            if (AssetDatabase.LoadAssetAtPath<GameObject>(RingPath) == null)
            {
                buildRing();
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ToggleButtonPath) == null)
            {
                buildToggleButton();
            }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(TouchTargetPath) == null)
            {
                buildTouchTarget();
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// 長押しの円（Radial 360 の Filled。fillAmount で進み具合を出す）
        /// </summary>
        private static void buildRing()
        {
            var root = new GameObject("long_press_ring", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(64f, 64f);

            var image = root.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Radial360;
            image.fillAmount = 0f;
            image.raycastTarget = false;

            PrefabUtility.SaveAsPrefabAsset(root, RingPath);
            Object.DestroyImmediate(root);
        }

        /// <summary>
        /// 長押しの目標の印（アイソメの上面と同じ 2:1 の楕円。60×30 は1マスの上面と同じ大きさ）
        /// </summary>
        private static void buildTouchTarget()
        {
            var root = new GameObject("long_touch_target_iso", typeof(RectTransform), typeof(Image));
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(60f, 30f);

            var image = root.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            image.raycastTarget = false;

            PrefabUtility.SaveAsPrefabAsset(root, TouchTargetPath);
            Object.DestroyImmediate(root);
        }

        /// <summary>
        /// 巻き戻しの on/off ボタン（MumuButton。ラベルは GameView が切り替える）
        /// </summary>
        private static void buildToggleButton()
        {
            var root = new GameObject("rewind_toggle_button", typeof(RectTransform), typeof(Image), typeof(MumuButton));
            var rect = (RectTransform)root.transform;
            rect.sizeDelta = new Vector2(200f, 64f);

            var image = root.GetComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;

            var label = new GameObject("label", typeof(RectTransform), typeof(TextMeshProUGUI));
            label.transform.SetParent(root.transform, false);
            var labelRect = (RectTransform)label.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            var text = label.GetComponent<TextMeshProUGUI>();
            text.text = "巻き戻し：OFF";
            text.fontSize = 32f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = new Color(0.25f, 0.18f, 0.1f, 1f);
            text.raycastTarget = false;
            // TODO: 日本語のフォントアセットを割り当てる（プロジェクトにまだ無いため既定のフォント）

            var button = root.GetComponent<MumuButton>();
            var serialized = new SerializedObject(button);
            serialized.FindProperty("textComponent").objectReferenceValue = text;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, ToggleButtonPath);
            Object.DestroyImmediate(root);
        }
    }
}
