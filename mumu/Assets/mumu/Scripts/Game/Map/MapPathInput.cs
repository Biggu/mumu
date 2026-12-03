using System;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// 押した場所の判定（経路の先端・周辺・ブロック・背景）
    /// </summary>
    public class MapPathInput
    {
        /// <summary>経路の先端からこのマス数以内の経路外ブロックは、押すと経路を伸ばす操作を始められる（2 = 5x5）</summary>
        private static int NoDragRange => UserControlSetting.Current.NoDragRange;

        private readonly TilePicker picker;
        private readonly RefusalFeedback refusal;
        private readonly MapData mapData;
        private readonly PuzzlePath path;
        /// <summary>1手進める処理（描画・効果音・クリアを含む）</summary>
        private readonly Func<Vector2Int, eMoveResult> move;

        /// <summary>
        /// 操作に使う判定・演出・経路を受け取る
        /// </summary>
        /// <param name="_picker"></param>
        /// <param name="_refusal"></param>
        /// <param name="_mapData"></param>
        /// <param name="_path"></param>
        /// <param name="_move"></param>
        public MapPathInput(TilePicker _picker, RefusalFeedback _refusal, MapData _mapData, PuzzlePath _path, Func<Vector2Int, eMoveResult> _move)
        {
            picker = _picker;
            refusal = _refusal;
            mapData = _mapData;
            path = _path;
            move = _move;
        }

        /// <summary>
        /// 押した場所の種類（経路on先端なら先端、周辺なら NearHead、ブロックなら Block、背景なら Background）
        /// </summary>
        /// <param name="_screenPosition"></param>
        /// <param name="_camera"></param>
        public ePressTarget GetPressTarget(Vector2 _screenPosition, Camera _camera)
        {
            if (!picker.ToLocal(_screenPosition, _camera, out Vector2 local))
            {
                return ePressTarget.Background;
            }

            // 水・空きマス・盤面の外でも、先端の周辺ならドラッグを始められる（移動はしない）
            if (!picker.TryGetCell(local, out Vector2Int cell))
            {
                return !path.IsCleared && isNearHead(picker.EstimateCell(local))
                    ? ePressTarget.NearHead
                    : ePressTarget.Background;
            }

            refusal.Reset();
            if (path.CanAdvanceTo(cell))
            {
                return ePressTarget.PathHead;
            }
            if (path.CanBeginAt(cell))
            {
                return ePressTarget.PathHead;
            }

            refusal.Check(cell, path, mapData);
            return isNearHead(cell) ? ePressTarget.NearHead : ePressTarget.Block;
        }

        /// <summary>
        /// 経路の先端付近か（クリア後は対象外）。盤面の外のマスも判定できる
        /// </summary>
        /// <param name="_cell"></param>
        private bool isNearHead(Vector2Int _cell)
        {
            Vector2Int head = path.Head;
            return !path.IsCleared
                && Mathf.Abs(_cell.x - head.x) <= NoDragRange
                && Mathf.Abs(_cell.y - head.y) <= NoDragRange;
        }
    }
}
