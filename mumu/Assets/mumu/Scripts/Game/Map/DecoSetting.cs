using System;
using System.Collections.Generic;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// 枠のデコの位置と大きさの設定（ScriptableObject。Resources/Settings/DecoSetting）。テーマごとに 8 つのデコ。テーマが無ければ ThemeId -1 を使う
    /// </summary>
    [CreateAssetMenu(fileName = "DecoSetting", menuName = "mumu/Deco Setting")]
    public class DecoSetting : ScriptableObject
    {
        /// <summary>設定のパス（Resources から）</summary>
        public const string AssetPath = "Settings/DecoSetting";
        /// <summary>テーマごとの設定が無い時に使う番号</summary>
        public const int DefaultThemeId = -1;
        /// <summary>1テーマのデコの数（デコの番号 0〜7）</summary>
        public const int DecoCount = 8;

        private static DecoSetting current = null;

        /// <summary>今の設定（アセットが無ければエラー）</summary>
        public static DecoSetting Current
        {
            get
            {
                if (current != null)
                {
                    return current;
                }
                current = ResourceManager.LoadResource<DecoSetting>(AssetPath);
                if (current == null)
                {
                    throw new InvalidOperationException($"[DecoSetting] アセットが無い: {AssetPath}");
                }
                return current;
            }
        }

        /// <summary>テーマごとの設定（ThemeId -1 が既定）</summary>
        [SerializeField]
        private List<ThemeDecoSet> themes = new List<ThemeDecoSet>();

        /// <summary>
        /// テーマのデコの設定を返す（テーマが無ければ -1、それも無ければエラー）
        /// </summary>
        /// <param name="_themeId"></param>
        /// <param name="_decoIndex"></param>
        public DecoEntry Get(int _themeId, int _decoIndex)
        {
            ThemeDecoSet set = findSet(_themeId) ?? findSet(DefaultThemeId);
            if (set == null)
            {
                throw new InvalidOperationException($"[DecoSetting] テーマ {_themeId} も既定 {DefaultThemeId} も無い");
            }
            if (_decoIndex < 0 || _decoIndex >= set.Decos.Count)
            {
                throw new InvalidOperationException($"[DecoSetting] テーマ {set.ThemeId} のデコ番号 {_decoIndex} が無い（{set.Decos.Count} 個）");
            }
            return set.Decos[_decoIndex];
        }

        /// <summary>
        /// テーマの設定を探す（無ければ null）
        /// </summary>
        /// <param name="_themeId"></param>
        private ThemeDecoSet findSet(int _themeId)
        {
            foreach (ThemeDecoSet set in themes)
            {
                if (set.ThemeId == _themeId)
                {
                    return set;
                }
            }
            return null;
        }
    }

    /// <summary>
    /// 1テーマ分のデコ（8 個。番号 0〜7 の順）
    /// </summary>
    [Serializable]
    public class ThemeDecoSet
    {
        /// <summary>テーマの番号（-1 は既定）</summary>
        public int ThemeId = DecoSetting.DefaultThemeId;
        /// <summary>デコ 8 個（番号 0〜7）</summary>
        public List<DecoEntry> Decos = new List<DecoEntry>();
    }

    /// <summary>
    /// 1つのデコ：デコ本体と影（それぞれ位置と大きさ）
    /// </summary>
    [Serializable]
    public class DecoEntry
    {
        /// <summary>デコ本体の位置と大きさ</summary>
        public DecoTransform Deco = new DecoTransform();
        /// <summary>影の位置と大きさ</summary>
        public DecoTransform Shadow = new DecoTransform();
    }

    /// <summary>
    /// 位置（マップの単位）と大きさ（元の画像に掛ける倍率）
    /// </summary>
    [Serializable]
    public class DecoTransform
    {
        /// <summary>位置（マップの単位）</summary>
        public Vector2 Position = new Vector2(0f, 30f);
        /// <summary>大きさ（倍率）</summary>
        public Vector2 Scale = Vector2.one;
    }
}
