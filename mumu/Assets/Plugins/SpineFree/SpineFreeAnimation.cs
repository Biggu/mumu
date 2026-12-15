using System.Collections.Generic;
using UnityEngine;

namespace SpineFreeLib
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class SpineFreeAnimation : MonoBehaviour
    {
        private readonly SpineFreePlayer player = new SpineFreePlayer();
        private Mesh mesh = null;

        public bool flipX
        {
            get => player.FlipX;
            set => player.FlipX = value;
        }

        public void Setup(Dictionary<string, object> _skeleton, string _atlasText, Texture2D _texture, float _scale)
        {
            player.Setup(_skeleton, _atlasText, _texture.width, _texture.height, _scale);
            var meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer.sharedMaterial == null) meshRenderer.sharedMaterial = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            meshRenderer.sharedMaterial.mainTexture = _texture;
            mesh = GetComponent<MeshFilter>().mesh;
        }

        public void Play(string _name, bool _loop)
        {
            player.Play(_name, _loop);
        }

        public void PlayMotion(string _key, bool _loop)
        {
            player.PlayMotion(_key, _loop);
        }

        private void Update()
        {
            if (!player.Tick(Time.deltaTime)) return;
            mesh.Clear();
            mesh.SetVertices(player.Verts);
            mesh.SetUVs(0, player.Uvs);
            mesh.SetColors(player.Cols);
            mesh.SetTriangles(player.Tris, 0);
            mesh.RecalculateBounds();
        }
    }
}
