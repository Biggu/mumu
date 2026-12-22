using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace mumu
{
    /// <summary>
    /// 共通処理（コンポーネント取得・効果音・打ち上げ）
    /// </summary>
    public static class CommonUtility
    {
        /// <summary>
        /// 色の透明度だけ変えた色を返す
        /// </summary>
        /// <param name="_color"></param>
        /// <param name="_alpha"></param>
        public static Color WithAlpha(Color _color, float _alpha)
        {
            _color.a = _alpha;
            return _color;
        }

        /// <summary>
        /// 色はそのままで透明度だけ変える
        /// </summary>
        /// <param name="_graphic"></param>
        /// <param name="_alpha"></param>
        public static void SetGraphicAlpha(Graphic _graphic, float _alpha)
        {
            _graphic.color = WithAlpha(_graphic.color, _alpha);
        }

        /// <summary>
        /// 最初が速く、後半がゆっくり動く曲線（0 から 1）
        /// </summary>
        /// <param name="_t"></param>
        public static float EaseOutCubic(float _t)
        {
            return 1f - Mathf.Pow(1f - _t, 3f);
        }

        /// <summary>
        /// 大きさを一度跳ねさせる（基準の大きさは 1）
        /// </summary>
        /// <param name="_target"></param>
        /// <param name="_amount"></param>
        /// <param name="_duration"></param>
        /// <param name="_token"></param>
        public static void Punch(Transform _target, float _amount, float _duration, CancellationToken _token)
        {
            Punch(_target, Vector3.one, _amount, _duration, _token);
        }


        /// <summary>
        /// 基準の大きさから一度跳ねさせる
        /// </summary>
        /// <param name="_target"></param>
        /// <param name="_baseScale"></param>
        /// <param name="_amount"></param>
        /// <param name="_duration"></param>
        /// <param name="_token"></param>
        public static void Punch(Transform _target, Vector3 _baseScale, float _amount, float _duration, CancellationToken _token)
        {
            UiTween.PunchScale(_target, _baseScale, _amount, _duration, _token).Forget();
        }



        /// <summary>
        /// 効果音を鳴らす（SoundManager がなければ何もしない）
        /// </summary>
        /// <param name="_se"></param>
        /// <param name="_pitch"></param>
        public static void PlaySe(eSe _se, float _pitch = 1f)
        {
            SoundManager sound = SoundManager.Instance;
            if (sound != null)
            {
                sound.PlaySe(_se, _pitch);
            }
        }

        /// <summary>
        /// 指定の秒数待つ。途中で _isSkipRequested が true になったら止める。破棄されたら true
        /// </summary>
        /// <param name="_seconds"></param>
        /// <param name="_isSkipRequested"></param>
        /// <param name="_token"></param>
        public static async UniTask<bool> WaitOrSkipAsync(float _seconds, Func<bool> _isSkipRequested, CancellationToken _token)
        {
            for (float time = 0f; time < _seconds; time += Time.unscaledDeltaTime)
            {
                if (_isSkipRequested())
                {
                    return false;
                }
                if (await UniTask.Yield(PlayerLoopTiming.Update, _token).SuppressCancellationThrow())
                {
                    return true;
                }
            }
            return false;
        }

    }
}
