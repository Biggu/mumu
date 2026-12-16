using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// クリア演出（走るパグが着いたら、男の子が喜ぶ）
    /// </summary>
    public class MapClearSequence
    {
        /// <summary>クリア時、走るパグの到着を待つ最大時間（秒）</summary>
        private const float ArriveTimeout = 3f;

        /// <summary>
        /// クリア演出を再生
        /// </summary>
        /// <param name="_playerPug"></param>
        /// <param name="_token"></param>
        public async UniTask PlayAsync(PlayerPug _playerPug, CancellationToken _token)
        {
            if (_playerPug != null)
            {
                float waited = 0f;
                while (!_playerPug.IsArrived && waited < ArriveTimeout)
                {
                    if (await UniTask.Yield(PlayerLoopTiming.Update, _token).SuppressCancellationThrow())
                    {
                        return;
                    }
                    waited += Time.unscaledDeltaTime;
                }
                _playerPug.SetHappy(true);
            }
        }
    }
}
