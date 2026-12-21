using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// 歩き回るパグの動き。ランダムな向きに走り、ほかのパグにぶつかったら揺れて待ち、別の向きへ走り直す（タイトル・おにわで共有）
    /// </summary>
    [RequireComponent(typeof(CharacterUiSpine))]
    public class PugWanderer : MonoBehaviour
    {
        /// <summary>ぶつかった後に待つ時間（秒）の範囲</summary>
        private const float IdleMin = 0.5f;
        private const float IdleMax = 2f;
        /// <summary>ぶつかった時の揺れの大きさ（px）と時間（秒）</summary>
        private const float ShakeAmplitude = 4f;
        private const float ShakeDuration = 0.3f;
        /// <summary>方向を変える時に、今の向きからずらす角度の範囲（度）</summary>
        private const float TurnMin = 120f;
        private const float TurnMax = 240f;

        /// <summary>動いている全パグ（ぶつかり判定に使う）</summary>
        private static readonly List<PugWanderer> wanderers = new List<PugWanderer>();

        private RectTransform rect = null;
        private CharacterUiSpine spine = null;
        /// <summary>その位置に立てるか（盤面の外・水などは false）</summary>
        private Func<Vector2, bool> canStand = null;
        /// <summary>その位置の上のブロック（描画順に使う。null なら描画順は変えない）</summary>
        private Func<Vector2, Block> getBlock = null;
        private Block currentBlock = null;
        private float speed = 0f;
        private float bumpDistance = 0f;
        private Vector2 direction = Vector2.right;
        private bool isIdle = false;
        private float idleTimer = 0f;

        /// <summary>
        /// 動きの設定（まだ動かない。Begin で動き始める）
        /// </summary>
        /// <param name="_canStand"></param>
        /// <param name="_getBlock"></param>
        /// <param name="_speed"></param>
        /// <param name="_bumpDistance"></param>
        public void Setup(Func<Vector2, bool> _canStand, Func<Vector2, Block> _getBlock, float _speed, float _bumpDistance)
        {
            rect = (RectTransform)transform;
            spine = GetComponent<CharacterUiSpine>();
            canStand = _canStand;
            getBlock = _getBlock;
            speed = _speed;
            bumpDistance = _bumpDistance;
            wanderers.Add(this);
            enabled = false;
        }

        /// <summary>
        /// ランダムな向きに走り始める
        /// </summary>
        public void Begin()
        {
            isIdle = false;
            direction = UnityEngine.Random.insideUnitCircle.normalized;
            enabled = true;
        }

        /// <summary>
        /// 止めて、ぶつかり判定の対象から外す
        /// </summary>
        public void End()
        {
            enabled = false;
            isIdle = false;
        }

        /// <summary>
        /// 一覧から外す
        /// </summary>
        private void OnDestroy()
        {
            wanderers.Remove(this);
        }

        /// <summary>
        /// 走る（または、ぶつかって待つ）
        /// </summary>
        private void Update()
        {
            if (isIdle)
            {
                idleTimer -= Time.deltaTime;
                if (idleTimer <= 0f)
                {
                    isIdle = false;
                    direction = turnAway(direction);
                }
                return;
            }

            Vector2 next = rect.anchoredPosition + direction * speed * Time.deltaTime;
            if (!canStand(next))
            {
                // 通れない所へは進まず、別の向きへ走り直す
                direction = turnAway(direction);
                return;
            }

            rect.anchoredPosition = next;
            spine.PlayMotion(runMotionOf(direction));
            applyDepth();

            if (isBumping())
            {
                bump();
            }
        }

        /// <summary>
        /// 今いるブロックのすぐ後ろへ入れる（ブロックが変わった時だけ。PlayerPug と同じ）
        /// </summary>
        private void applyDepth()
        {
            if (getBlock == null)
            {
                return;
            }
            Block block = getBlock(rect.anchoredPosition);
            if (block == null || block == currentBlock)
            {
                return;
            }
            currentBlock = block;
            rect.SetParent(block.transform.parent, false);
            rect.SetSiblingIndex(block.transform.GetSiblingIndex() + 1);
        }

        /// <summary>
        /// ほかの走っているパグとぶつかっているか
        /// </summary>
        private bool isBumping()
        {
            foreach (PugWanderer other in wanderers)
            {
                if (other != this && other.enabled && Vector2.Distance(other.rect.anchoredPosition, rect.anchoredPosition) < bumpDistance)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// ぶつかった：少し揺れて、待機の動きで待つ
        /// </summary>
        private void bump()
        {
            isIdle = true;
            idleTimer = UnityEngine.Random.Range(IdleMin, IdleMax);
            spine.PlayMotion(CommonDefine.Motion.IdleFront);
            UiTween.ShakeX(rect, rect.anchoredPosition.x, ShakeAmplitude, ShakeDuration, destroyCancellationToken).Forget();
        }

        /// <summary>
        /// 今の向きからずらした、別の向きを返す
        /// </summary>
        /// <param name="_current"></param>
        private static Vector2 turnAway(Vector2 _current)
        {
            float angle = Mathf.Atan2(_current.y, _current.x) * Mathf.Rad2Deg + UnityEngine.Random.Range(TurnMin, TurnMax);
            float radian = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(radian), Mathf.Sin(radian));
        }

        /// <summary>
        /// 向きに合わせた走る動き（左右が多ければ左右、そうでなければ背面か正面）
        /// </summary>
        /// <param name="_direction"></param>
        private static string runMotionOf(Vector2 _direction)
        {
            if (Mathf.Abs(_direction.x) >= Mathf.Abs(_direction.y))
            {
                return _direction.x < 0f ? CommonDefine.Motion.RunLeft : CommonDefine.Motion.RunRight;
            }
            return _direction.y > 0f ? CommonDefine.Motion.RunRear : CommonDefine.Motion.RunFront;
        }
    }
}
