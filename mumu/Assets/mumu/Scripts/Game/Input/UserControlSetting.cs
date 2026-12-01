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
        [Tooltip("ドラッグで1マス進むごとの待ち時間（秒）。0 で待たない（速い）")]
        public float DragDelayPerBlock = 0.2f;
        [Tooltip("ドラッグで経路を1マス戻るごとの待ち時間（秒）。進む時の待ち時間とは別。0 で待たない")]
        public float DragRewindDelayPerBlock = 0.35f;
        [Tooltip("先端からこのマス数以内なら、押してもドラッグを始められる")]
        public int NoDragRange = 2;
        [Tooltip("ドラッグで1マス進むのに必要な指の移動（マス幅に対する割合）")]
        public float DragStepRate = 0.5f;
        [Tooltip("ドラッグ中の線の太さ（ピクセル）")]
        public float DragPreviewThickness = 8f;
        [Tooltip("指がこれより動いていない時は、線を小さな点として出す（ピクセル）")]
        [Min(0f)]
        public float DragPreviewMinLength = 0.5f;
        [Tooltip("ドラッグ中の線の色")]
        public Color DragPreviewColor = new Color(1f, 0.82f, 0.25f, 0.9f);

        [Header("拡大・移動")]
        [Tooltip("初期表示の倍率。FitScale に対する倍率（1 = FitScale、1.2 = 20% 拡大）")]
        [Min(0.01f)]
        public float DefaultZoomRate = 1f;
        [Tooltip("初めて表示した時、マップが画面に占める割合（横）")]
        public float FitRateX = 0.85f;
        [Tooltip("初めて表示した時、マップが画面に占める割合（縦）")]
        public float FitRateY = 0.75f;
        [Tooltip("初期倍率に対する最小倍率")]
        public float MinZoomRate = 0.6f;
        [Tooltip("初期倍率に対する最大倍率")]
        public float MaxZoomRate = 2.5f;
        [Tooltip("拡大の上限（絶対値）")]
        public float MaxScaleAbsolute = 7f;
        [Tooltip("マップが画面より小さい時、中心を画面端の何割まで動かせるか")]
        public float PanLimitRate = 0.8f;
        [Tooltip("先端へ寄る時の移動時間（秒）")]
        public float FocusDuration = 0.35f;

        [Header("自動フォーカス")]
        [Tooltip("先端が画面端に近づき、さらに端方向へ動いている時、自動で先端を中央へ寄せる")]
        public bool AutoFocusNearEdge = true;
        [Tooltip("画面の各端から何割以内を端付近と判定するか（0.18 = 画面の18%）")]
        [Range(0f, 0.49f)]
        public float AutoFocusEdgeMarginRate = 0.18f;
        [Tooltip("自動フォーカスの連続発生を防ぐ待ち時間（秒）")]
        [Min(0f)]
        public float AutoFocusCooldown = 0.75f;
        [Tooltip("ホイール1段あたりの拡大率")]
        public float ScrollZoomStep = 1.1f;
        [Tooltip("ホイール1回で拡大縮小に使う上限")]
        public float MaxScrollDelta = 3f;

        [Header("ダブルタップ")]
        [Tooltip("ダブルタップと見なす指の移動の上限（ピクセル）")]
        public float DoubleTapMoveThreshold = 20f;
        [Tooltip("ダブルタップと見なす押下時間の上限（秒）")]
        public float DoubleTapMaxDuration = 0.3f;
        [Tooltip("ダブルタップと見なす間隔（秒）")]
        public float DoubleTapInterval = 0.35f;
        [Tooltip("ダブルタップと見なす2回の距離（ピクセル）")]
        public float DoubleTapDistance = 80f;

        [Header("Long Press（範囲内のタッチ開始時に即座に目標選択を開始）")]
        [Tooltip("タッチ開始時に Long Press と Drag を分ける範囲（マス数）。範囲内で開始した操作は、指を動かしても Long Press のまま")]
        [Min(0f)]
        public float LongPressCancelRange = 2f;
        [Tooltip("指を動かさずに長押しして、目標を確定するまでの時間（秒）")]
        [Min(0f)]
        public float LongPressCommitDelay = 0.2f;
        [Tooltip("長押しの目標で、マップを動かした後に指がこれだけ動くまで、目標と動かす両方を止める（ピクセル）")]
        [Min(0f)]
        public float LongPressPanThreshold = 15f;
        [Tooltip("長押しで指が画面の端にある時、一度に動かすマップの量（ピクセル）")]
        [Min(0f)]
        public float LongPressPanStep = 40f;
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

        [Header("パグの動き（経路を走る速さ。1 = 1マス/秒）")]
        [Tooltip("基本の速さ（マス/秒）")]
        [Min(0.1f)]
        public float PugBaseSpeed = 8f;
        [Tooltip("遅れているマス1つごとに足す速さ（マス/秒）。遅れるほど速く走る")]
        [Min(0f)]
        public float PugCatchUpSpeed = 3f;
        [Tooltip("最高速度（マス/秒）")]
        [Min(0.1f)]
        public float PugMaxSpeed = 30f;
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
