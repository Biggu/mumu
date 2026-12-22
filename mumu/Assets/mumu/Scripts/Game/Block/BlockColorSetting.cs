using System;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// ブロックの色と見た目（ScriptableObject。Resources/Settings/BlockColorSetting）。種類ごとに分けている。白は色を変えない
    /// </summary>
    [CreateAssetMenu(fileName = "BlockColorSetting", menuName = "mumu/Block Color Setting")]
    public class BlockColorSetting : ScriptableObject
    {
        /// <summary>設定のパス（Resources から）</summary>
        public const string AssetPath = "Settings/BlockColorSetting";

        private static BlockColorSetting current = null;

        /// <summary>今の設定（アセットが無ければエラー）</summary>
        public static BlockColorSetting Current
        {
            get
            {
                if (current != null)
                {
                    return current;
                }
                current = ResourceManager.LoadResource<BlockColorSetting>(AssetPath);
                if (current == null)
                {
                    throw new InvalidOperationException($"[BlockColorSetting] アセットが無い: {AssetPath}");
                }
                return current;
            }
        }

        [Header("■ 通れるブロック（床）")]
        [Tooltip("通れるブロックの色。画像に掛ける")]
        public Color WalkableTint = Color.white;

        [Header("■ 通れないブロック（岩・木など）")]
        [Tooltip("通れないブロックの色。画像に掛ける")]
        public Color ObstructTint = Color.white;
        [Tooltip("通れないブロックと枠どうしをつなぐ経路の色。暗くする")]
        public Color ObstructPathColor = new Color(0.5f, 0.46f, 0.5f, 1f);

        [Header("■ 枠（マップを囲むブロック）")]
        [Tooltip("枠のブロックの色。画像に掛ける")]
        public Color RingTint = Color.white;

        [Header("■ 水")]
        [Tooltip("水の色。画像に掛ける")]
        public Color WaterTint = Color.white;

        [Header("■ 橋")]
        [Tooltip("橋の色。画像に掛ける")]
        public Color BridgeTint = Color.white;

        [Header("■ スタート・ゴール")]
        [Tooltip("スタートとゴールの色。画像に掛ける")]
        public Color StartGoalTint = Color.white;

        [Header("■ こわれた橋")]
        [Tooltip("こわれた橋の色。くすませる")]
        public Color CrumbledTint = new Color(0.55f, 0.5f, 0.5f, 1f);

        [Header("■ ギミックの色（鍵・扉・ワープ）")]
        [Tooltip("赤いギミック（鍵・扉・ワープ）の色")]
        public Color GimmickRedColor = new Color(1f, 0.42f, 0.42f, 1f);
        [Tooltip("青いギミック（鍵・扉・ワープ）の色")]
        public Color GimmickBlueColor = new Color(0.4f, 0.62f, 1f, 1f);
        [Tooltip("黄色いギミック（鍵・扉・ワープ）の色")]
        public Color GimmickYellowColor = new Color(1f, 0.85f, 0.25f, 1f);
        [Tooltip("ギミックがあるマスの床（通れるブロック）に掛ける色。画像に掛ける。白は変えない")]
        public Color GimmickBlockTint = Color.white;

        [Header("■ 進めない時（頭が止まった時）")]
        [Tooltip("進めない時、頭の道を塗る色")]
        public Color StuckPathColor = new Color(0.94f, 0.35f, 0.35f, 1f);
        [Tooltip("進めない時、道以外のブロックと枠の透明度。1 = はっきり、0 = 見えない")]
        [Range(0f, 1f)]
        public float StuckDimAlpha = 0.3f;

        [Header("■ ドラッグ・長押しで道を出したマス")]
        [Tooltip("ドラッグで道を出したマスに掛ける色。白は変えない")]
        public Color DragTint = Color.white;
        [Tooltip("長押しで道を出したマスに掛ける色。白は変えない")]
        public Color LongPressTint = Color.white;

        [Header("■ 次に進めるマスの光る枠")]
        [Tooltip("光る枠が明るさを往復する速さ（1 秒あたりの往復）")]
        [Min(0f)]
        public float HighlightPulseSpeed = 1.5f;
        [Tooltip("光る枠の一番暗い透明度。1 = 暗くしない")]
        [Range(0f, 1f)]
        public float HighlightMinAlpha = 0.45f;

        [Header("■ ドラッグ・長押し中のデコ")]
        [Tooltip("ドラッグ・長押しの目標のマスから、この半径（マス数）の中のデコを薄くする。薄さは進めない時と同じ（StuckDimAlpha）")]
        [Min(0f)]
        public float DecoFadeRadius = 2f;

        /// <summary>
        /// ブロックの種類の色（画像に掛ける）
        /// </summary>
        /// <param name="_type"></param>
        public Color GetTint(eBlockType _type)
        {
            switch (_type)
            {
                case eBlockType.Start:
                case eBlockType.Goal:
                    return StartGoalTint;
                case eBlockType.Water:
                    return WaterTint;
                case eBlockType.Bridge:
                    return BridgeTint;
            }
            return BlockTypeUtility.IsObstruct(_type) ? ObstructTint : WalkableTint;
        }

        /// <summary>
        /// ギミックの色（0 = 赤、1 = 青、2 = 黄）
        /// </summary>
        /// <param name="_index"></param>
        public Color GetGimmickColor(int _index)
        {
            switch (_index)
            {
                case 0:
                    return GimmickRedColor;
                case 1:
                    return GimmickBlueColor;
                case 2:
                    return GimmickYellowColor;
            }
            throw new ArgumentOutOfRangeException(nameof(_index), $"ギミックの色の番号が無い: {_index}");
        }
    }
}
