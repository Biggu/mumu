using System;
using System.Collections.Generic;
using UnityEngine;

namespace SpineFreeLib
{
    public class SpineFreePlayer
    {
        /// <summary>読んだアトラス（同じ文章は一度だけ読む。読むだけで書き換えない）</summary>
        private static readonly Dictionary<string, Dictionary<string, SpineFreeRegion>> atlasCache = new Dictionary<string, Dictionary<string, SpineFreeRegion>>();

        private SpineFreeData data = null;
        private Dictionary<string, SpineFreeRegion> regions = null;
        private SpineFreeClip clip = null;
        private float texW = 0;
        private float texH = 0;
        private float time = 0;
        private bool loop = true;
        private string[] slotAttach = null;
        private Color[] slotColor = null;
        private float[] prevPose = null;
        private string[] prevAttach = null;
        private Color[] prevColor = null;
        private float mixTime = 0;
        private bool mixing = false;
        private readonly List<Vector3> verts = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<Color> cols = new List<Color>();
        private readonly List<int> tris = new List<int>();

        public bool FlipX = false;
        public float MixDuration = 0.15f;
        public List<Vector3> Verts => verts;
        public List<Vector2> Uvs => uvs;
        public List<Color> Cols => cols;
        public List<int> Tris => tris;

        public void Setup(Dictionary<string, object> _skeleton, string _atlasText, float _texW, float _texH, float _scale)
        {
            data = SpineFreeData.Build(_skeleton, _scale);
            regions = atlasRegions(_atlasText);
            texW = _texW;
            texH = _texH;
            slotAttach = new string[data.slots.Count];
            slotColor = new Color[data.slots.Count];
            prevPose = new float[data.bones.Count * 7];
            prevAttach = new string[data.slots.Count];
            prevColor = new Color[data.slots.Count];
            clip = null;
            mixing = false;
        }

        private static Dictionary<string, SpineFreeRegion> atlasRegions(string _atlasText)
        {
            if (!atlasCache.TryGetValue(_atlasText, out var result))
            {
                result = SpineFreeAtlas.Parse(_atlasText);
                atlasCache[_atlasText] = result;
            }
            return result;
        }

        public void Play(string _name, bool _loop)
        {
            startClip(string.IsNullOrEmpty(_name) ? firstClip() : data.clips[_name], _loop, true);
        }

        public void PlayMotion(string _key, bool _loop)
        {
            var motion = data.motions[_key];
            var blend = motion.flipX == FlipX;
            FlipX = motion.flipX;
            startClip(data.clips[motion.animation], _loop, blend);
        }

        public bool Tick(float _dt)
        {
            return Tick(_dt, _dt);
        }

        public bool Tick(float _dt, float _realDt)
        {
            if (clip == null) return false;
            time += _dt;
            if (loop) time = clip.duration > 0 ? time % clip.duration : 0;
            else time = Mathf.Min(time, clip.duration);
            apply();
            if (mixing) blendFromSnapshot(_realDt);
            build();
            return true;
        }

        private void startClip(SpineFreeClip _next, bool _loop, bool _blend)
        {
            mixing = _blend && clip != null && _next != clip && MixDuration > 0f;
            if (mixing)
            {
                snapshot();
                mixTime = 0;
            }
            clip = _next;
            loop = _loop;
            time = 0;
        }

        private void snapshot()
        {
            for (int b = 0; b < data.bones.Count; b++) Array.Copy(data.bones[b].pose, 0, prevPose, b * 7, 7);
            Array.Copy(slotAttach, prevAttach, slotAttach.Length);
            Array.Copy(slotColor, prevColor, slotColor.Length);
        }

        private void blendFromSnapshot(float _dt)
        {
            mixTime += _dt;
            var s = Mathf.Clamp01(mixTime / MixDuration);
            if (s >= 1f)
            {
                mixing = false;
                return;
            }
            var w = s * s * (3f - 2f * s);
            for (int b = 0; b < data.bones.Count; b++)
            {
                var pose = data.bones[b].pose;
                for (int i = 0; i < 7; i++) pose[i] = Mathf.Lerp(prevPose[b * 7 + i], pose[i], w);
            }
            for (int s2 = 0; s2 < slotAttach.Length; s2++)
            {
                if (w < 0.5f) slotAttach[s2] = prevAttach[s2];
                slotColor[s2] = Color.Lerp(prevColor[s2], slotColor[s2], w);
            }
        }

        public Rect ComputeSetupBounds()
        {
            resetSetup();
            build();
            if (verts.Count == 0) return new Rect(0, 0, 1, 1);
            Vector2 min = verts[0], max = verts[0];
            foreach (var v in verts)
            {
                min = Vector2.Min(min, v);
                max = Vector2.Max(max, v);
            }
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private SpineFreeClip firstClip()
        {
            foreach (var c in data.clips.Values) return c;
            return null;
        }

        private void resetSetup()
        {
            for (int b = 0; b < data.bones.Count; b++) Array.Copy(data.bones[b].setup, data.bones[b].pose, 7);
            for (int s = 0; s < data.slots.Count; s++)
            {
                slotAttach[s] = data.slots[s].setupAttachment;
                slotColor[s] = data.slots[s].setupColor;
            }
        }

        private void apply()
        {
            resetSetup();
            foreach (var tl in clip.timelines)
            {
                if (tl.times[0] > time) continue;
                if (tl.field >= 0) applyBone(tl);
                else if (tl.field == -1) slotColor[tl.target] = new Color(sample(tl, 0), sample(tl, 1), sample(tl, 2), sample(tl, 3));
                else slotAttach[tl.target] = tl.names[frameIndex(tl.times, time)];
            }

            if (FlipX)
            {
                foreach (var bone in data.bones)
                {
                    if (bone.parent < 0) bone.pose[3] *= -1;
                }
            }
        }

        private void applyBone(SpineFreeTimeline _tl)
        {
            var bone = data.bones[_tl.target];
            int n = _tl.vals[0].Length;
            for (int k = 0; k < n; k++)
            {
                float v = sample(_tl, k);
                int i = _tl.field + k;
                bone.pose[i] = _tl.field == 3 ? bone.setup[i] * v : bone.setup[i] + v;
            }
        }

        private float sample(SpineFreeTimeline _tl, int _k)
        {
            int i = frameIndex(_tl.times, time);
            float w = weight(_tl, i);
            float v = _tl.vals[i][_k];
            return w == 0 ? v : v + (_tl.vals[i + 1][_k] - v) * w;
        }

        private float weight(SpineFreeTimeline _tl, int _i)
        {
            if (_i + 1 >= _tl.times.Length) return 0;
            var c = _tl.curves[_i];
            if (c != null && c.Length == 1) return 0;
            float x = Mathf.Clamp01((time - _tl.times[_i]) / (_tl.times[_i + 1] - _tl.times[_i]));
            return c == null ? x : bezier(c, x);
        }

        private static int frameIndex(float[] _times, float _t)
        {
            int i = 0;
            while (i + 1 < _times.Length && _times[i + 1] <= _t) i++;
            return i;
        }

        private static float bezier(float[] _c, float _x)
        {
            float lo = 0, hi = 1, s = _x;
            for (int k = 0; k < 12; k++)
            {
                s = (lo + hi) * 0.5f;
                if (cubic(_c[0], _c[2], s) < _x) lo = s;
                else hi = s;
            }
            return cubic(_c[1], _c[3], s);
        }

        private static float cubic(float _p1, float _p2, float _s)
        {
            float u = 1 - _s;
            return 3 * u * u * _s * _p1 + 3 * u * _s * _s * _p2 + _s * _s * _s;
        }

        private void computeWorld()
        {
            for (int b = 0; b < data.bones.Count; b++)
            {
                var bone = data.bones[b];
                var p = bone.pose;
                float rx = (p[2] + p[5]) * Mathf.Deg2Rad;
                float ry = (p[2] + 90 + p[6]) * Mathf.Deg2Rad;
                float la = Mathf.Cos(rx) * p[3], lc = Mathf.Sin(rx) * p[3];
                float lb = Mathf.Cos(ry) * p[4], ld = Mathf.Sin(ry) * p[4];
                if (bone.parent < 0)
                {
                    bone.a = la;
                    bone.b = lb;
                    bone.c = lc;
                    bone.d = ld;
                    bone.wx = p[0];
                    bone.wy = p[1];
                    continue;
                }
                var pb = data.bones[bone.parent];
                bone.a = pb.a * la + pb.b * lc;
                bone.b = pb.a * lb + pb.b * ld;
                bone.c = pb.c * la + pb.d * lc;
                bone.d = pb.c * lb + pb.d * ld;
                bone.wx = pb.a * p[0] + pb.b * p[1] + pb.wx;
                bone.wy = pb.c * p[0] + pb.d * p[1] + pb.wy;
            }
        }

        private void build()
        {
            computeWorld();
            verts.Clear();
            uvs.Clear();
            cols.Clear();
            tris.Clear();

            for (int s = 0; s < data.slots.Count; s++)
            {
                if (slotAttach[s] == null) continue;
                var att = data.skin[s][slotAttach[s]];
                var reg = regions[att.path];
                var bone = data.bones[data.slots[s].bone];

                float hw = att.w * 0.5f, hh = att.h * 0.5f;
                float rad = att.rot * Mathf.Deg2Rad, cs = Mathf.Cos(rad), sn = Mathf.Sin(rad);
                float[] px = { -hw, -hw, hw, hw };
                float[] py = { -hh, hh, hh, -hh };

                float u0 = reg.x / texW, u1 = (reg.x + reg.w) / texW;
                float vt = 1 - reg.y / texH, vb = 1 - (reg.y + reg.h) / texH;
                Vector2[] quad = reg.rotate
                    ? new[] { new Vector2(u0, vt), new Vector2(u1, vt), new Vector2(u1, vb), new Vector2(u0, vb) }
                    : new[] { new Vector2(u0, vb), new Vector2(u0, vt), new Vector2(u1, vt), new Vector2(u1, vb) };

                int bs = verts.Count;
                for (int k = 0; k < 4; k++)
                {
                    float lx = px[k] * att.sx, ly = py[k] * att.sy;
                    float x = att.x + lx * cs - ly * sn;
                    float y = att.y + lx * sn + ly * cs;
                    verts.Add(new Vector3(bone.a * x + bone.b * y + bone.wx, bone.c * x + bone.d * y + bone.wy, 0));
                    uvs.Add(quad[k]);
                    cols.Add(slotColor[s]);
                }
                tris.Add(bs); tris.Add(bs + 1); tris.Add(bs + 2);
                tris.Add(bs); tris.Add(bs + 2); tris.Add(bs + 3);
            }
        }
    }
}
