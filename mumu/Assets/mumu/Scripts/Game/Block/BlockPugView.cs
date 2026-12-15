using System.Threading;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// Goal のパグの見た目。クリア前は待機、近くに来たら座って見る、クリアで喜ぶ
    /// </summary>
    public class BlockPugView
    {
        private const float PugPunchAmount = 0.35f;
        private const float PugPunchDuration = 0.3f;

        private readonly GameObject pug;
        private readonly RectTransform pugRect;
        private readonly CancellationToken destroyToken;
        private CharacterUiSpine spine = null;
        private Vector2 basePosition = Vector2.zero;

        /// <summary>
        /// パグのオブジェクトを受け取る
        /// </summary>
        /// <param name="_pug"></param>
        /// <param name="_destroyToken"></param>
        public BlockPugView(GameObject _pug, CancellationToken _destroyToken)
        {
            pug = _pug;
            pugRect = (RectTransform)_pug.transform;
            destroyToken = _destroyToken;
        }

        /// <summary>
        /// キャラクターの Spine を付けて表示する
        /// </summary>
        /// <param name="_girl"></param>
        public void Setup(CharacterData _girl)
        {
            spine = CharacterUiSpine.Attach(pug, _girl.Id);
            basePosition = pugRect.anchoredPosition;
            PugAura.Attach(pugRect, _girl.Tier, pugRect.sizeDelta.x);

            pug.SetActive(true);
        }

        /// <summary>
        /// 状態に合わせて動きと位置を反映
        /// </summary>
        /// <param name="_isCleared"></param>
        /// <param name="_isNoticed"></param>
        public void Apply(bool _isCleared, bool _isNoticed)
        {
            if (spine == null)
            {
                return;
            }

            if (_isCleared)
            {
                spine.PlayMotion(CommonDefine.Motion.HappyFront);
            }
            else if (_isNoticed)
            {
                spine.PlayMotion(CommonDefine.Motion.SitFront);
            }
            else
            {
                spine.PlayMotion(CommonDefine.Motion.IdleFront);
            }
            pugRect.anchoredPosition = basePosition + new Vector2(_isCleared ? Block.GoalPairOffset : 0f, 0f);
        }

        /// <summary>
        /// パグを跳ねさせる
        /// </summary>
        public void Punch()
        {
            if (spine != null)
            {
                CommonUtility.Punch(pug.transform, PugPunchAmount, PugPunchDuration, destroyToken);
            }
        }
    }
}
