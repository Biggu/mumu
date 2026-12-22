using UnityEngine;

namespace mumu
{
    /// <summary>
    /// 共通の定数
    /// </summary>
    public static class CommonDefine
    {
        /// <summary>★・王冠・ほねの跳ねる大きさ</summary>
        public const float StarPunchAmount = 0.5f;
        /// <summary>★・王冠・ほねの跳ねる時間（秒）</summary>
        public const float StarPunchDuration = 0.3f;
        /// <summary>★を1つずつ点けるまでの間隔（秒）</summary>
        public const float ClearStarInterval = 0.15f;
        /// <summary>クリア時の紙吹雪の数</summary>
        public const int ConfettiCount = 60;
        /// <summary>クリア時に寄った画面に映るマップの幅（2匹のパグのアップ）</summary>
        public const float ClearZoomWidth = 150f;
        /// <summary>クリア時に寄る時間（秒）</summary>
        public const float ClearZoomDuration = 0.8f;
        /// <summary>クリア時の寄る位置（Goal の上面の中心から男の子の体の中心まで）</summary>
        public const float ClearZoomOffsetY = 18f;
        /// <summary>クリア演出の後、次のステージへ進むまでの時間（秒）</summary>
        public const float NextStageDelay = 2f;
        /// <summary>ステージ札をめくる時間（秒）</summary>
        public const float StampFlipDuration = 0.25f;
        /// <summary>ステージ札が跳ねる大きさ</summary>
        public const float StampPunchAmount = 0.6f;
        /// <summary>ステージ札が跳ねる時間（秒）</summary>
        public const float StampPunchDuration = 0.3f;
        /// <summary>PERFECT の時に出すハートの数</summary>
        public const int PerfectHeartCount = 16;
        /// <summary>PERFECT のハートが飛ぶ距離</summary>
        public const float PerfectHeartRadius = 260f;
        /// <summary>報酬ダイアログを出すまでの時間（秒）</summary>
        public const float RewardDialogDelay = 0.6f;
        /// <summary>もどらずクリアのボーナス（ほね、初めて達成した時だけ）</summary>
        public const int MissionBonusBones = 10;
        /// <summary>ヒント1回分のほね（今回が何回目かを掛けた分がかかる）</summary>
        public const int HintCost = 5;
        /// <summary>大きな★の大きさ（★3つを1つにまとめる時）</summary>
        public const float BigStarSize = 96f;
        /// <summary>このティア以上のパグが仲間になった時は、ファンファーレ</summary>
        public const int RareJoinTier = 4;
        /// <summary>文字の濃い茶色（ステージ番号・回数の文字）</summary>
        public static readonly Color TextBrown = new Color(0.29f, 0.17f, 0.06f);
        /// <summary>金色（今いる場所・選んでいる項目）</summary>
        public static readonly Color GoldColor = new Color(1f, 0.85f, 0.35f);

        /// <summary>
        /// パグの Spine の動きの名前（character_motion.json の動き名）
        /// </summary>
        public static class Motion
        {
            /// <summary>待機（正面）</summary>
            public const string IdleFront = "idle_front";
            /// <summary>待機（背面）</summary>
            public const string IdleRear = "idle_rear";
            /// <summary>待機（左）</summary>
            public const string IdleLeft = "idle_left";
            /// <summary>待機（右）</summary>
            public const string IdleRight = "idle_right";
            /// <summary>座る（正面）</summary>
            public const string SitFront = "sit_front";
            /// <summary>喜ぶ（正面）</summary>
            public const string HappyFront = "happy_front";
            /// <summary>喜んで座る（正面）</summary>
            public const string HappySitFront = "happy_sit_front";
            /// <summary>歩く（正面・背面・左・右）</summary>
            public const string WalkFront = "walk_front";
            public const string WalkRear = "walk_rear";
            public const string WalkLeft = "walk_left";
            public const string WalkRight = "walk_right";
            /// <summary>走る（正面・背面・左・右）</summary>
            public const string RunFront = "run_front";
            public const string RunRear = "run_rear";
            public const string RunLeft = "run_left";
            public const string RunRight = "run_right";
            /// <summary>向き（歩き・走りの向き、左右は Spine の左右）</summary>
            public const string Front = "front";
            public const string Rear = "rear";
            public const string Left = "left";
            public const string Right = "right";
        }
    }
}
