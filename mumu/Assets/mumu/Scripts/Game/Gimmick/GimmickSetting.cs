using System;
using System.Collections.Generic;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// ギミックの見た目の設定（ScriptableObject。Resources/Settings/GimmickSetting）。
    /// 大きさ・位置・倍率はギミックの種類ごとに Icons で決め、動きの数値は下の項目で決める
    /// </summary>
    [CreateAssetMenu(fileName = "GimmickSetting", menuName = "mumu/Gimmick Setting")]
    public class GimmickSetting : ScriptableObject
    {
        /// <summary>設定のパス（Resources から）</summary>
        public const string AssetPath = "Settings/GimmickSetting";

        private static GimmickSetting current = null;

        /// <summary>今の設定（アセットが無ければ既定の値）</summary>
        public static GimmickSetting Current
        {
            get
            {
                if (current != null)
                {
                    return current;
                }
                current = ResourceManager.LoadResource<GimmickSetting>(AssetPath, false);
                if (current != null)
                {
                    return current;
                }
                current = CreateInstance<GimmickSetting>();
                return current;
            }
        }

        [Header("ギミックの種類ごとの大きさ・位置（Icons）")]
        /// <summary>ギミックの種類ごとの設定（種類が無ければ初期値の大きさ・位置を使う）</summary>
        [SerializeField]
        private List<GimmickIconEntry> icons = new List<GimmickIconEntry>();

        /// <summary>ほねの高さ（ブロックの中心から）</summary>
        [Header("ほね・カギ・スイッチ（浮かぶもの）")]
        [Tooltip("ほねの中心からブロックの中心までの高さ")]
        public float BoneY = 28f;
        /// <summary>ふわふわの上下の幅</summary>
        [Tooltip("ふわふわの上下の幅")]
        public float BoneBob = 2.5f;
        /// <summary>ふわふわの速さ</summary>
        [Tooltip("ふわふわの速さ")]
        public float BoneBobSpeed = 4f;
        /// <summary>拾ってから消えるまでの時間</summary>
        [Tooltip("拾った時に消えるまでの時間（秒）")]
        public float BonePickDuration = 0.35f;
        /// <summary>拾った時に上へ飛ぶ距離</summary>
        [Tooltip("拾った時に上へ飛ぶ距離")]
        public float BonePickRise = 30f;
        /// <summary>ほねとカギが同じマスの時のずれ</summary>
        [Tooltip("ほねとカギが同じマスにある時の左右のずれ")]
        public float FloatingSpacing = 30f;

        /// <summary>開いた扉の縦の倍率</summary>
        [Header("扉")]
        [Tooltip("開いた扉の縦の大きさ（倍率）")]
        public float GateOpenScaleY = 0.3f;
        /// <summary>開いた扉の濃さ</summary>
        [Tooltip("開いた扉の濃さ")]
        public float GateOpenAlpha = 0.45f;
        /// <summary>扉が倒れる時間</summary>
        [Tooltip("扉が倒れる（起きる）時間（秒）")]
        public float GateFallDuration = 0.3f;

        /// <summary>ワープの出口の濃さ</summary>
        [Header("ワープ・こわれる橋・霧")]
        [Tooltip("ワープの出口の濃さ")]
        public float WarpOutAlpha = 0.3f;
        /// <summary>こわれる橋の板が落ちる距離</summary>
        [Tooltip("こわれる橋の板が落ちる距離")]
        public float CrumbleFall = 30f;
        /// <summary>こわれる橋が落ちる時間</summary>
        [Tooltip("こわれる橋が落ちる時間（秒）")]
        public float CrumbleDuration = 0.5f;

        /// <summary>跳ねる大きさ（倍率）</summary>
        [Header("跳ねる・ギミックの絵のコマ送り")]
        [Tooltip("進めなかった時に跳ねる大きさ（倍率）")]
        public float GimmickPunchAmount = 0.4f;
        /// <summary>跳ねる時間</summary>
        [Tooltip("跳ねる時間（秒）")]
        public float GimmickPunchDuration = 0.25f;
        /// <summary>コマ送りの速さ（秒あたりのコマ数）</summary>
        [Tooltip("ギミックの絵のコマ送りの速さ（秒あたりのコマ数）")]
        public float FrameFps = 6f;

        /// <summary>
        /// ギミックの種類の設定を探す（無ければ大きさ 30、倍率 1、位置 0）
        /// </summary>
        /// <param name="_type"></param>
        public GimmickIconEntry Find(eBlockSubType _type)
        {
            foreach (GimmickIconEntry entry in icons)
            {
                if (entry.Type == _type)
                {
                    return entry;
                }
            }
            return new GimmickIconEntry { Type = _type };
        }
    }

    /// <summary>
    /// ギミックの種類ごとの大きさ・倍率・位置
    /// </summary>
    [Serializable]
    public class GimmickIconEntry
    {
        /// <summary>ギミックの種類</summary>
        public eBlockSubType Type = eBlockSubType.None;
        /// <summary>絵の大きさ（ピクセル）</summary>
        public float Size = 30f;
        /// <summary>大きさの倍率（x と y）</summary>
        public Vector2 Scale = Vector2.one;
        /// <summary>ローカル座標の位置</summary>
        public Vector2 LocalPosition = Vector2.zero;

        /// <summary>
        /// 倍率と位置をアイコンに当てる（大きさは作る時に Size を使う）
        /// </summary>
        /// <param name="_rect"></param>
        public void ApplyTransform(RectTransform _rect)
        {
            _rect.localScale = new Vector3(Scale.x, Scale.y, 1f);
            _rect.anchoredPosition = LocalPosition;
        }
    }
}
