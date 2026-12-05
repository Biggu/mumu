using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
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
        /// コンポーネントを取得し、無ければ追加する
        /// </summary>
        /// <param name="_gameObject"></param>
        public static T GetOrAddComponent<T>(GameObject _gameObject) where T : Component
        {
            T component = _gameObject.GetComponent<T>();
            if (component == null)
            {
                component = _gameObject.AddComponent<T>();
            }
            return component;
        }

        /// <summary>
        /// 表示が違う時だけ、オブジェクトの表示・非表示を切り替える
        /// </summary>
        /// <param name="_gameObject"></param>
        /// <param name="_isActive"></param>
        public static void SetActiveIfChanged(GameObject _gameObject, bool _isActive)
        {
            if (_gameObject.activeSelf != _isActive)
            {
                _gameObject.SetActive(_isActive);
            }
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
