using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace mumu
{
    /// <summary>
    /// テーマのおはなし（Resources/Prefabs/Popup/theme_story：真ん中に一行出して、しばらくしてフェードして消す）
    /// </summary>
    public static class ThemeStory
    {
        /// <summary>プレハブの名前（Resources/Prefabs/Popup）</summary>
        public const string PrefabName = "theme_story";
        private const string PrefabPath = "Prefabs/Popup/" + PrefabName;
        /// <summary>見せている時間（秒）</summary>
        private const float ShowSeconds = 3.5f;
        /// <summary>消える時間（秒）</summary>
        private const float FadeSeconds = 0.4f;
        /// <summary>文字の子の名前</summary>
        private const string TextName = "text";

        /// <summary>
        /// 一行出して、消えるまで待つ
        /// </summary>
        /// <param name="_parent"></param>
        /// <param name="_message"></param>
        /// <param name="_token"></param>
        public static async UniTask ShowAsync(Transform _parent, string _message, CancellationToken _token)
        {
            RectTransform prefab = await ResourceManager.Instance.LoadAsync<RectTransform>(PrefabPath, _token);
            if (prefab == null || _parent == null || _token.IsCancellationRequested)
            {
                return;
            }

            RectTransform story = UnityEngine.Object.Instantiate(prefab, _parent);
            story.SetAsLastSibling();
            CommonUtility.PlaySe(eSe.Chime);
            UiFactory.SetChildText(story, TextName, _message);

            CanvasGroup group = CommonUtility.GetOrAddComponent<CanvasGroup>(story.gameObject);
            group.alpha = 1f;

            if (await UniTask.Delay(TimeSpan.FromSeconds(ShowSeconds), cancellationToken: _token).SuppressCancellationThrow())
            {
                UnityEngine.Object.Destroy(story.gameObject);
                return;
            }

            await UiTween.FadeOutGroupAsync(group, story, FadeSeconds, _token);

            if (story != null)
            {
                UnityEngine.Object.Destroy(story.gameObject);
            }
        }
    }
}
