using System.Collections.Generic;
using UnityEngine;

namespace SpineFreeLib
{
    public class SpineManager : SpineFreeManagerBase
    {
        [SerializeField] private float scale = 0.00390625f;

        private SpineFreeAnimation anim = null;
        private float appliedScale = 0;

        protected override void OnValidate()
        {
            if (Application.isPlaying && scale != appliedScale) currentRig = null;
            base.OnValidate();
        }

        protected override void ensureView()
        {
            if (anim != null) return;
            anim = new GameObject("SpineFree").AddComponent<SpineFreeAnimation>();
            anim.transform.SetParent(transform, false);
        }

        protected override void applySkeleton(Dictionary<string, object> _skeleton, string _atlasText, Texture2D _texture)
        {
            anim.Setup(_skeleton, _atlasText, _texture, scale);
            appliedScale = scale;
        }

        protected override void playMotion(string _motion)
        {
            anim.PlayMotion(_motion, true);
        }
    }
}
