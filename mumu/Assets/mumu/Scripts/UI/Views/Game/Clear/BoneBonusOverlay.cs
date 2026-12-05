using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// ボーナスのお知らせ（Resources/Prefabs/Popup/bone_bonus：ほねの絵と文字を上に出す）。
    /// 少し見せてからフェードして消す
    /// </summary>
    public static class BoneBonusOverlay
    {
        /// <summary>プレハブの名前（Resources/Prefabs/Popup）</summary>
        public const string PrefabName = "bone_bonus";
        private const string PrefabPath = "Prefabs/Popup/" + PrefabName;
        /// <summary>見せている時間（秒）</summary>
        private const float ShowSeconds = 1.6f;
        /// <summary>消える時間（秒）</summary>
        private const float FadeSeconds = 0.4f;
        /// <summary>出てくる時に跳ねる量と時間</summary>
        private const float PunchAmount = 0.15f;
        private const float PunchDuration = 0.25f;
        /// <summary>文字の子の名前</summary>
        private const string TextName = "text";
        /// <summary>詳しい説明の子の名前（ボーナスの下に出す）</summary>
        private const string DetailName = "detail";

        /// <summary>
        /// 文字を上に出して、消えるまで待つ
        /// </summary>
        /// <param name="_parent"></param>
        /// <param name="_message"></param>
        /// <param name="_token"></param>
        public static async UniTask ShowAsync(Transform _parent, string _message, string _detail, Func<bool> _isSkipRequested, CancellationToken _token)
        {
            RectTransform prefab = await ResourceManager.Instance.LoadAsync<RectTransform>(PrefabPath, _token);
            if (prefab == null || _parent == null || _token.IsCancellationRequested)
            {
                return;
            }

            RectTransform overlay = UnityEngine.Object.Instantiate(prefab, _parent);
            overlay.SetAsLastSibling();
            CommonUtility.PlaySe(eSe.BonusCoin);
            UiFactory.SetChildText(overlay, TextName, _message);
            UiFactory.SetChildText(overlay, DetailName, _detail);

            CanvasGroup group = CommonUtility.GetOrAddComponent<CanvasGroup>(overlay.gameObject);
            group.alpha = 1f;
            UiTween.PunchScale(overlay, Vector3.one, PunchAmount, PunchDuration, _token).Forget();

            await UniTask.WhenAny(UniTask.Delay(TimeSpan.FromSeconds(ShowSeconds), cancellationToken: _token), UniTask.WaitUntil(_isSkipRequested, cancellationToken: _token)).SuppressCancellationThrow();
            if (_token.IsCancellationRequested || _isSkipRequested())
            {
                UnityEngine.Object.Destroy(overlay.gameObject);
                return;
            }

            await UiTween.FadeOutGroupAsync(group, overlay, FadeSeconds, _token);

            if (overlay != null)
            {
                UnityEngine.Object.Destroy(overlay.gameObject);
            }
        }
    }
}
