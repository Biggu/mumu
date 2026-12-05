using System;
using System.Collections.Generic;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// 自動生成で使うギミック（数はマップの経路の長さから決める）
    /// </summary>
    public struct GimmickSettings
    {
        /// <summary>やじるしを使うか</summary>
        public bool Arrow;
        /// <summary>まがるを使うか</summary>
        public bool Turn;
        /// <summary>まっすぐを使うか</summary>
        public bool Straight;
        /// <summary>カギと扉を使うか</summary>
        public bool Key;
        /// <summary>ワープを使うか</summary>
        public bool Warp;
        /// <summary>こわれる橋を使うか</summary>
        public bool Crumble;
        /// <summary>一方通行を使うか</summary>
        public bool OneWay;
        /// <summary>スイッチを使うか</summary>
        public bool Switch;
        /// <summary>霧を使うか</summary>
        public bool Fog;

        /// <summary>どれか使うか（宝箱は指定がなくても必ず1つ置く）</summary>
        public bool IsAny => Arrow || Turn || Straight || Key || Warp || Crumble || OneWay || Switch || Fog;
    }

    /// <summary>
    /// ギミックの数
    /// </summary>
    public struct GimmickCounts
    {
        /// <summary>経路の長さに対するやじるしの割合</summary>
        private const float ArrowRate = 0.06f;
        private const float TurnRate = 0.05f;
        private const float StraightRate = 0.04f;
        private const float OneWayRate = 0.04f;
        private const float FogRate = 0.05f;
        /// <summary>自動生成で置く宝箱の数（必ず1つ）</summary>
        private const int TreasuresPerMap = 1;

        /// <summary>やじるしの数</summary>
        public int Arrows;
        /// <summary>まがるの数</summary>
        public int Turns;
        /// <summary>まっすぐの数</summary>
        public int Straights;
        /// <summary>宝箱の数（種類は置く時に選ぶ）</summary>
        public int Treasures;
        /// <summary>カギと扉の組の数（最大3色）</summary>
        public int Keys;
        /// <summary>ワープの組の数（最大3色）</summary>
        public int Warps;
        /// <summary>こわれる橋の数</summary>
        public int Crumbles;
        /// <summary>一方通行の数</summary>
        public int OneWays;
        /// <summary>カギの代わりにスイッチで開ける組の数（Keys の中から選ぶ）</summary>
        public int Switches;
        /// <summary>霧の数</summary>
        public int Fogs;

        /// <summary>合計</summary>
        public int Total => Arrows + Turns + Straights + Treasures + Keys + Warps + Crumbles + OneWays + Fogs;

        /// <summary>
        /// 経路の長さに合わせた数
        /// </summary>
        /// <param name="_waypoints"></param>
        /// <param name="_settings"></param>
        public static GimmickCounts FromPath(int _waypoints, GimmickSettings _settings)
        {
            // カギと扉の組（スイッチだけの時は1組。スイッチは組の中で、カギの代わりに置く）
            int pairs = _settings.Key ? (_waypoints >= 30 ? 2 : 1) : (_settings.Switch ? 1 : 0);
            return new GimmickCounts
            {
                Arrows = _settings.Arrow ? Mathf.Max(1, Mathf.RoundToInt(_waypoints * ArrowRate)) : 0,
                Turns = _settings.Turn ? Mathf.Max(1, Mathf.RoundToInt(_waypoints * TurnRate)) : 0,
                Straights = _settings.Straight ? Mathf.Max(1, Mathf.RoundToInt(_waypoints * StraightRate)) : 0,
                Treasures = TreasuresPerMap,
                Keys = pairs,
                Warps = _settings.Warp ? (_waypoints >= 40 ? 2 : 1) : 0,
                Crumbles = _settings.Crumble ? Mathf.Clamp(_waypoints / 25, 1, 2) : 0,
                OneWays = _settings.OneWay ? Mathf.Max(1, Mathf.RoundToInt(_waypoints * OneWayRate)) : 0,
                Switches = _settings.Switch ? 1 : 0,
                Fogs = _settings.Fog ? Mathf.Max(1, Mathf.RoundToInt(_waypoints * FogRate)) : 0,
            };
        }

        /// <summary>
        /// 表示用
        /// </summary>
        public override string ToString()
        {
            return $"arrow {Arrows}, turn {Turns}, straight {Straights}, treasure {Treasures}, key {Keys}, switch {Switches}, warp {Warps}, crumble {Crumbles}, oneway {OneWays}, fog {Fogs}";
        }
    }
}
