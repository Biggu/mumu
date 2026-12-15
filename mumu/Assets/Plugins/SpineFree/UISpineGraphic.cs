using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace SpineFreeLib
{
    [RequireComponent(typeof(CanvasRenderer))]
    public class UISpineGraphic : MaskableGraphic
    {
        private readonly SpineFreePlayer player = new SpineFreePlayer();
        private Texture texture = null;
        private Rect contentBounds = new Rect(0, 0, 1, 1);

        public float PlaybackRate = 1f;

        public float MixDuration
        {
            set { player.MixDuration = value; }
        }

        public override Texture mainTexture => texture;

        public void Setup(Dictionary<string, object> _skeleton, string _atlasText, Texture2D _texture)
        {
            texture = _texture;
            player.Setup(_skeleton, _atlasText, _texture.width, _texture.height, 1f);
            contentBounds = player.ComputeSetupBounds();
            SetAllDirty();
        }

        public void PlayMotion(string _key, bool _loop)
        {
            player.PlayMotion(_key, _loop);
        }

        private void Update()
        {
            if (player.Tick(Time.deltaTime * PlaybackRate, Time.deltaTime)) SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper _vh)
        {
            _vh.Clear();
            var verts = player.Verts;
            var uvs = player.Uvs;
            var cols = player.Cols;

            var bounds = contentBounds;
            if (player.FlipX) bounds = Rect.MinMaxRect(-bounds.xMax, bounds.yMin, -bounds.xMin, bounds.yMax);
            var rect = rectTransform.rect;
            float fit = Mathf.Min(rect.width / Mathf.Max(bounds.width, 0.0001f), rect.height / Mathf.Max(bounds.height, 0.0001f));
            var center = bounds.center;
            var target = rect.center;

            for (int i = 0; i < verts.Count; i++)
            {
                var p = new Vector3((verts[i].x - center.x) * fit + target.x, (verts[i].y - center.y) * fit + target.y, 0);
                _vh.AddVert(p, cols[i], uvs[i]);
            }
            var tris = player.Tris;
            for (int i = 0; i < tris.Count; i += 3) _vh.AddTriangle(tris[i], tris[i + 1], tris[i + 2]);
        }
    }
}
