using System.Collections.Generic;
using UnityEngine;

namespace SpineFreeLib
{
    [RequireComponent(typeof(RectTransform))]
    public class UISpineManager : SpineFreeManagerBase
    {
        private UISpineGraphic graphic = null;

        public float PlaybackRate
        {
            set { graphic.PlaybackRate = value; }
        }

        public float MixDuration
        {
            set { graphic.MixDuration = value; }
        }

        protected override void ensureView()
        {
            if (graphic != null) return;
            var go = new GameObject("SpineFreeUI", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            graphic = go.AddComponent<UISpineGraphic>();
        }

        protected override void applySkeleton(Dictionary<string, object> _skeleton, string _atlasText, Texture2D _texture)
        {
            graphic.Setup(_skeleton, _atlasText, _texture);
        }

        protected override void playMotion(string _motion)
        {
            graphic.PlayMotion(_motion, true);
        }
    }
}
