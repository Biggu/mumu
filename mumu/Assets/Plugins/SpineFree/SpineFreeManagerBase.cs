using System.Collections.Generic;
using UnityEngine;

namespace SpineFreeLib
{
    public abstract class SpineFreeManagerBase : MonoBehaviour
    {
        [SerializeField] protected TextAsset atlas = null;
        [SerializeField] protected Texture2D texture = null;
        [SerializeField] protected TextAsset motionFile = null;
        [SerializeField] protected string motion = "idle_left";
        [SerializeField] protected List<string> motionNames = new List<string>();

        /// <summary>読んだモーションファイル（同じファイルは一度だけ読む。読むだけで書き換えない）</summary>
        private static readonly Dictionary<TextAsset, Dictionary<string, object>> motionRoots = new Dictionary<TextAsset, Dictionary<string, object>>();

        private readonly Dictionary<string, Dictionary<string, object>> skeletons = new Dictionary<string, Dictionary<string, object>>();
        private readonly Dictionary<string, string> rigByMotion = new Dictionary<string, string>();
        private bool shown = false;

        protected string currentRig = null;

        public List<string> MotionNames => motionNames;

        private void Start()
        {
            if (!shown) Show();
        }

        public void SetAssets(TextAsset _atlas, Texture2D _texture, TextAsset _motionFile)
        {
            atlas = _atlas;
            texture = _texture;
            motionFile = _motionFile;
        }

        public void Load()
        {
            readMotionFile();
            if (!motionNames.Contains(motion)) motion = motionNames.Count > 0 ? motionNames[0] : "";
        }

        public void Show()
        {
            readMotionFile();
            ensureView();
            currentRig = null;
            shown = true;
            Play(motion);
        }

        public void Play(string _motion)
        {
            motion = _motion;
            var rig = rigByMotion[_motion];
            if (rig != currentRig)
            {
                applySkeleton(skeletons[rig], atlas.text, texture);
                currentRig = rig;
            }
            playMotion(_motion);
        }

        protected virtual void OnValidate()
        {
            if (Application.isPlaying && shown && rigByMotion.ContainsKey(motion)) Play(motion);
        }

        protected abstract void ensureView();

        protected abstract void applySkeleton(Dictionary<string, object> _skeleton, string _atlasText, Texture2D _texture);

        protected abstract void playMotion(string _motion);

        private Dictionary<string, object> motionRoot()
        {
            if (!motionRoots.TryGetValue(motionFile, out var root))
            {
                root = SpineFreeJson.Parse(motionFile.text);
                motionRoots[motionFile] = root;
            }
            return root;
        }

        private void readMotionFile()
        {
            skeletons.Clear();
            rigByMotion.Clear();
            motionNames.Clear();
            var root = motionRoot();
            foreach (var pair in (Dictionary<string, object>)root["skeletons"])
            {
                var skeleton = (Dictionary<string, object>)pair.Value;
                skeletons[pair.Key] = skeleton;
                if (!skeleton.ContainsKey("motions")) continue;
                foreach (var key in ((Dictionary<string, object>)skeleton["motions"]).Keys)
                {
                    rigByMotion[key] = pair.Key;
                    motionNames.Add(key);
                }
            }
        }
    }
}
