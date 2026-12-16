using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// パグの頭アイコン（64x64、tier の枠つき）を character.csv から作る（メニュー: Tool/Generate Pug Icons）
    /// </summary>
    public static class PugIconGenerator
    {
        /// <summary>キャラクターの CSV</summary>
        private const string CsvPath = "Assets/mumu/Resources/MasterData/character.csv";
        /// <summary>出力先フォルダ</summary>
        private const string OutputFolder = "Assets/mumu/Resources/Sprites/Icons";
        private const int IconSize = 64;
        /// <summary>枠の太さ（px）</summary>
        private const int FrameWidth = 3;
        /// <summary>頭と枠のあいだの余白（px）</summary>
        private const int HeadPadding = 4;
        /// <summary>頭の拡大率（枠に合わせた大きさの 1.4 倍。枠からはみ出してよい）</summary>
        private const float HeadZoom = 1.7f;
        /// <summary>背景を枠の色から薄くする割合（0 = 枠と同じ色、1 = 白）</summary>
        private const float BackgroundPaleRate = 0.6f;

        // TODO: 仮の色（tier 1〜6 = wood, silver, blue, green, red, orange-gold）
        private static readonly Color[] frameColors =
        {
            new Color32(139, 90, 43, 255),
            new Color32(192, 192, 200, 255),
            new Color32(58, 123, 213, 255),
            new Color32(60, 179, 113, 255),
            new Color32(216, 58, 58, 255),
            new Color32(255, 170, 40, 255),
        };

        /// <summary>
        /// 全キャラクターのアイコンを作る（同じ名前の PNG は上書き）
        /// </summary>
        [MenuItem("Tool/Generate Pug Icons")]
        public static void GenerateAll()
        {
            List<(int id, int tier)> rows = readRows();
            EditorAssetUtility.EnsureFolder(OutputFolder);

            try
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    EditorUtility.DisplayProgressBar("Generate Pug Icons", $"{i + 1} / {rows.Count}", (i + 1f) / rows.Count);
                    writePng(rows[i].id, rows[i].tier);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.Refresh();
            for (int i = 0; i < rows.Count; i++)
            {
                applyImporter(assetPath(rows[i].id));
            }
            Debug.Log($"[PugIconGenerator] {rows.Count} icons generated: {OutputFolder}");
        }

        /// <summary>
        /// CSV から id と tier を読む（1行目はヘッダー）
        /// </summary>
        private static List<(int id, int tier)> readRows()
        {
            List<string[]> rows = CsvUtility.Parse(File.ReadAllText(CsvPath));
            string[] header = rows[0];
            int idIndex = System.Array.IndexOf(header, "id");
            int tierIndex = System.Array.IndexOf(header, "tier");

            var result = new List<(int id, int tier)>();
            for (int i = 1; i < rows.Count; i++)
            {
                result.Add((int.Parse(rows[i][idIndex]), int.Parse(rows[i][tierIndex])));
            }
            return result;
        }

        /// <summary>
        /// アイコンを作って PNG に書き出す
        /// </summary>
        /// <param name="_id"></param>
        /// <param name="_tier"></param>
        private static void writePng(int _id, int _tier)
        {
            Texture2D head = CharacterHeadIcon.Get(_id).texture;
            Color frame = frameColors[_tier - CharacterMaster.MinTier];
            Color[] pixels = fillBackground(frame);
            drawHead(pixels, head);
            drawFrame(pixels, frame);

            var icon = new Texture2D(IconSize, IconSize, TextureFormat.RGBA32, false);
            icon.SetPixels(pixels);
            icon.Apply();
            byte[] png = icon.EncodeToPNG();
            Object.DestroyImmediate(icon);

            File.WriteAllBytes(Path.GetFullPath(assetPath(_id)), png);
        }

        /// <summary>
        /// 薄くした背景を塗る
        /// </summary>
        /// <param name="_frame"></param>
        private static Color[] fillBackground(Color _frame)
        {
            Color back = Color.Lerp(_frame, Color.white, BackgroundPaleRate);
            var pixels = new Color[IconSize * IconSize];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = back;
            }
            return pixels;
        }

        /// <summary>
        /// 頭の画像を拡大して中央へアルファ合成する（枠からはみ出しても、キャンバスの外は描かない）
        /// </summary>
        /// <param name="_pixels"></param>
        /// <param name="_head"></param>
        private static void drawHead(Color[] _pixels, Texture2D _head)
        {
            int area = IconSize - (FrameWidth + HeadPadding) * 2;
            float scale = Mathf.Min((float)area / _head.width, (float)area / _head.height) * HeadZoom;
            int drawWidth = Mathf.RoundToInt(_head.width * scale);
            int drawHeight = Mathf.RoundToInt(_head.height * scale);
            int left = (IconSize - drawWidth) / 2;
            int bottom = (IconSize - drawHeight) / 2;

            for (int y = 0; y < drawHeight; y++)
            {
                int py = bottom + y;
                if (py < 0 || py >= IconSize)
                {
                    continue;
                }
                for (int x = 0; x < drawWidth; x++)
                {
                    int px = left + x;
                    if (px < 0 || px >= IconSize)
                    {
                        continue;
                    }
                    Color src = _head.GetPixelBilinear((x + 0.5f) / drawWidth, (y + 0.5f) / drawHeight);
                    int index = py * IconSize + px;
                    Color c = Color.Lerp(_pixels[index], src, src.a);
                    c.a = 1f;
                    _pixels[index] = c;
                }
            }
        }

        /// <summary>
        /// 枠を最後に描く（頭が枠に重なっても、枠は見えるように）
        /// </summary>
        /// <param name="_pixels"></param>
        /// <param name="_frame"></param>
        private static void drawFrame(Color[] _pixels, Color _frame)
        {
            for (int y = 0; y < IconSize; y++)
            {
                for (int x = 0; x < IconSize; x++)
                {
                    bool isFrame = x < FrameWidth || y < FrameWidth || x >= IconSize - FrameWidth || y >= IconSize - FrameWidth;
                    if (isFrame)
                    {
                        _pixels[y * IconSize + x] = _frame;
                    }
                }
            }
        }

        /// <summary>
        /// Unity のアセットパス（例: Assets/.../icon_000001.png）
        /// </summary>
        /// <param name="_id"></param>
        private static string assetPath(int _id)
        {
            return $"{OutputFolder}/icon_{_id:D6}.png";
        }

        /// <summary>
        /// Sprite として読めるように設定する（64x64 のまま、圧縮なし）
        /// </summary>
        /// <param name="_path"></param>
        private static void applyImporter(string _path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(_path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.alphaIsTransparency = true;
            importer.isReadable = false;
            importer.maxTextureSize = IconSize;
            importer.SaveAndReimport();
        }
    }
}
