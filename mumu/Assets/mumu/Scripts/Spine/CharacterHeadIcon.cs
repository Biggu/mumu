using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// キャラクターの頭だけを切り出したアイコン（Spine の正面の頭の領域を Texture2D に書き出す）
    /// </summary>
    public static class CharacterHeadIcon
    {
        /// <summary>Spine のアトラス（Resources から）</summary>
        private const string AtlasPath = "Spine/data/character.atlas";
        /// <summary>キャラクター画像のパス（Resources から、{id} は 6 桁）</summary>
        private const string TexturePattern = "Spine/{id}/c_{id}";
        /// <summary>正面で待機している時の頭の領域名</summary>
        private const string HeadRegion = "front_idle_head";

        private static readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();
        /// <summary>頭の領域（アトラスは一度だけ読む）</summary>
        private static Rect? headRegion = null;

        /// <summary>
        /// 頭のアイコン（初回のみ作る）
        /// </summary>
        /// <param name="_id"></param>
        public static Sprite Get(int _id)
        {
            if (cache.TryGetValue(_id, out Sprite cached))
            {
                return cached;
            }

            Texture2D source = Resources.Load<Texture2D>(TexturePattern.Replace("{id}", _id.ToString("D6")));
            Texture2D head = copyRegion(source, getHeadRegion());

            var sprite = Sprite.Create(head, new Rect(0f, 0f, head.width, head.height), new Vector2(0.5f, 0.5f));
            cache[_id] = sprite;
            return sprite;
        }

        /// <summary>
        /// 頭の領域（左上が原点の矩形。初回だけアトラスを読む）
        /// </summary>
        private static Rect getHeadRegion()
        {
            if (headRegion == null)
            {
                headRegion = readRegion(Resources.Load<TextAsset>(AtlasPath).text);
            }
            return headRegion.Value;
        }

        /// <summary>
        /// アトラスの文章から頭の領域（左上が原点の矩形）を読む（無ければ例外）
        /// </summary>
        /// <param name="_atlasText"></param>
        private static Rect readRegion(string _atlasText)
        {
            string[] lines = _atlasText.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Trim() != HeadRegion)
                {
                    continue;
                }

                int x = 0, y = 0, width = 0, height = 0;
                for (int j = i + 1; j < lines.Length && j <= i + 6; j++)
                {
                    string line = lines[j].Trim();
                    if (line.StartsWith("xy:"))
                    {
                        parsePair(line.Substring(3), out x, out y);
                    }
                    else if (line.StartsWith("size:"))
                    {
                        parsePair(line.Substring(5), out width, out height);
                    }
                }
                return new Rect(x, y, width, height);
            }
            throw new System.InvalidOperationException($"[CharacterHeadIcon] Region not found in atlas: {HeadRegion}");
        }

        /// <summary>
        /// "a, b" の形の 2 つの整数を読む
        /// </summary>
        /// <param name="_text"></param>
        /// <param name="_first"></param>
        /// <param name="_second"></param>
        private static void parsePair(string _text, out int _first, out int _second)
        {
            string[] parts = _text.Split(',');
            _first = int.Parse(parts[0].Trim(), CultureInfo.InvariantCulture);
            _second = int.Parse(parts[1].Trim(), CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 元の画像の領域を読み取り可能な Texture2D に書き出す（Spine のテクスチャは読み取り不可のため、RenderTexture 経由）
        /// </summary>
        /// <param name="_source"></param>
        /// <param name="_region"></param>
        private static Texture2D copyRegion(Texture2D _source, Rect _region)
        {
            int width = (int)_region.width;
            int height = (int)_region.height;
            float sourceWidth = _source.width;
            float sourceHeight = _source.height;

            // 左上が原点の領域を、テクスチャの UV（左下が原点）に直す
            var scale = new Vector2(_region.width / sourceWidth, _region.height / sourceHeight);
            var offset = new Vector2(_region.x / sourceWidth, 1f - (_region.y + _region.height) / sourceHeight);

            var target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
            RenderTexture previous = RenderTexture.active;
            Graphics.Blit(_source, target, scale, offset);

            RenderTexture.active = target;
            var head = new Texture2D(width, height, TextureFormat.RGBA32, false);
            head.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            head.Apply();

            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            head.filterMode = FilterMode.Bilinear;
            return head;
        }
    }
}
