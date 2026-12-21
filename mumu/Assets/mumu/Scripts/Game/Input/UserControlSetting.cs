using UnityEngine;

namespace mumu
{
    /// <summary>
    /// ユーザーの操作の設定（ScriptableObject。Resources/Settings/UserControlSetting）。
    /// ドラッグ・拡大縮小・長押し・タッチパッドと、その見た目の数値をここで変える
    /// </summary>
    [CreateAssetMenu(fileName = "UserControlSetting", menuName = "mumu/User Control Setting")]
    public class UserControlSetting : ScriptableObject
    {
        /// <summary>設定のパス（Resources から）</summary>
        public const string AssetPath = "Settings/UserControlSetting";

        private static UserControlSetting current = null;

        /// <summary>今の設定（アセットが無ければ既定の値）</summary>
        public static UserControlSetting Current
        {
            get
            {
                if (current != null)
                {
                    return current;
                }
                current = ResourceManager.LoadResource<UserControlSetting>(AssetPath, false);
                if (current != null)
                {
                    return current;
                }
                current = CreateInstance<UserControlSetting>();
                return current;
            }
        }

        [Header("ドラッグ")]
        [Tooltip("先端からこのマス数以内なら、押してもドラッグを始められる")]
        public int NoDragRange = 2;
        [Tooltip("ドラッグの操作：先端からこの範囲を押すと、指で道を描き始める（1 = 先端のマスだけ）")]
        public int DragStartRange = 1;
        [Tooltip("ドラッグで隣のマスへ進む割合（0.5 = 中間線）。隣の中心へ向かってこの割合を越えると進み、戻る時も反対側から同じ割合で戻る。間は動かない")]
        [Range(0.5f, 1f)]
        public float DragStepThreshold = 0.6f;
        [Header("ドラッグの線（先端から指まで）")]
        [Tooltip("ドラッグで描く線の色")]
        public Color DragLineColor = new Color(1f, 1f, 1f, 0.8f);
        [Tooltip("ドラッグで描く線の太さ（px）")]
        [Min(0f)]
        public float DragLineThickness = 6f;

        [Header("操作の範囲（ドラッグ・Long Press はマップの中心から円の中だけで有効）")]
        [Tooltip("操作の円の大きさの倍率（1 = マップの中心から角までの距離＋余白）。大きくすると円も大きくなる")]
        [Min(0f)]
        public float DragAreaScale = 1f;
        [Tooltip("操作の円の余白（マス数）。マップの角から円の端までの余り")]
        [Min(0f)]
        public float DragAreaMarginCells = 1.2f;
        [Tooltip("この数より多く戻る時は、先に確認する（マス数）")]
        [Min(0)]
        public int RewindConfirmCount = 10;
        [Tooltip("これより少ない巻き戻しは確認せずに戻す（マス数）")]
        [Min(0)]
        public int LongRewindNoConfirmCount = 3;
        [Tooltip("目標の印の色（進む目標）")]
        public Color TargetMarkerColor = new Color(0.35f, 0.85f, 0.35f, 1f);
        [Tooltip("目標の印の色（戻す目標）")]
        public Color RewindTargetMarkerColor = new Color(0.95f, 0.35f, 0.35f, 1f);
        [Tooltip("経路の色（歩いた道・進める道）")]
        public Color PathColor = new Color(0.43f, 0.78f, 0.43f, 1f);
        [Tooltip("進めない道の色（止まった所から目標まで。目標のマスも含む）")]
        public Color BlockedColor = new Color(0.96f, 0.82f, 0.24f, 1f);
        [Tooltip("戻せる道の色（これから消える道）")]
        public Color RewindColor = new Color(0.94f, 0.35f, 0.35f, 1f);
        [Tooltip("ヒントの線の色（隠れた道を示す。通ると普通の経路の色に戻る）")]
        public Color HintLineColor = new Color(0.55f, 0.85f, 1f, 1f);
        [Tooltip("仕掛けの枠の色（鍵・スイッチ・ワープの入口。ゆっくり明るさが往復する）")]
        public Color InteractableColor = new Color(0.35f, 0.85f, 0.35f, 1f);
        [Tooltip("次に進めるマスの枠の色（頭の隣に進めるマス）")]
        public Color NextStepColor = new Color(0.96f, 0.82f, 0.24f, 1f);
        [Tooltip("次に進めないマスの枠の色（頭の隣の壁・閉じた扉・向きが違うやじるしなど）")]
        public Color NextStepBlockedColor = new Color(0.94f, 0.35f, 0.35f, 1f);

        [Header("ヒント")]
        [Tooltip("1 回のヒントで必ず見せるマスの最小数（両端の合計。Start 側と Goal 側に半分ずつ）")]
        [Min(0)]
        public int HintMinRevealCells = 10;
        [Tooltip("隠れているマスがこの数より多い時、もう一度ヒントを使える")]
        [Min(0)]
        public int HintMinHiddenToUse = 10;

        [Header("パグの動き（ゲーム中に経路を走る速さ。1 = 1マス/秒）")]
        [Tooltip("基本の速さ（マス/秒）")]
        [Min(0.1f)]
        public float PugBaseSpeed = 3f;
        [Tooltip("遅れているマス1つごとに足す速さ（マス/秒）。遅れるほど速く走る")]
        [Min(0f)]
        public float PugCatchUpSpeed = 3f;
        [Tooltip("最高速度（マス/秒）")]
        [Min(0.1f)]
        public float PugMaxSpeed = 6f;
        [Header("パグの動き（クリア時、Goal へ走る速さ。1 = 1マス/秒）")]
        [Tooltip("基本の速さ（マス/秒）")]
        [Min(0.1f)]
        public float GoalPugBaseSpeed = 6f;
        [Tooltip("遅れているマス1つごとに足す速さ（マス/秒）。遅れるほど速く走る")]
        [Min(0f)]
        public float GoalPugCatchUpSpeed = 3f;
        [Tooltip("最高速度（マス/秒）")]
        [Min(0.1f)]
        public float GoalPugMaxSpeed = 16f;
        [Header("タッチパッド（通常のドラッグを始めた場所に出る丸）")]
        [Tooltip("丸の大きさ（ピクセル）")]
        public float TouchPadSize = 60f;
        [Tooltip("つまみが、押した場所（輪の中心）から動ける最大の距離（ピクセル）。輪の半径と同じにする")]
        public float TouchPadMaxDistance = 30f;
        [Tooltip("丸の透明度（0 = 見えない、1 = はっきり）")]
        [Range(0f, 1f)]
        public float TouchPadAlpha = 0.25f;
        [Tooltip("タッチパッドを出すか（オフにすると何も出ない）")]
        public bool TouchPadEnabled = true;
        [Tooltip("触った場所が先端のブロックからこの距離（ピクセル）以内なら丸を出さない")]
        public float TouchPadHideNearHead = 120f;
        [Tooltip("つまみの大きさ（輪の大きさに対する割合）")]
        [Min(0f)]
        public float TouchPadKnobSizeRate = 0.5f;
        [Tooltip("つまみの濃さ（輪の透明度に対する倍率。1 を超えたら 1 まで）")]
        [Min(0f)]
        public float TouchPadKnobAlphaRate = 2f;
    }
}
