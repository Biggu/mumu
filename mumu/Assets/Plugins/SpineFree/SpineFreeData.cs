using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace SpineFreeLib
{
    public class SpineFreeBone
    {
        public int parent;
        public float[] setup = new float[7];
        public float[] pose = new float[7];
        public float a, b, c, d, wx, wy;
    }

    public class SpineFreeSlot
    {
        public int bone;
        public string setupAttachment;
        public Color setupColor;
    }

    public class SpineFreeAttachment
    {
        public string path;
        public float x, y, rot, sx, sy, w, h;
    }

    public class SpineFreeTimeline
    {
        public int target;
        public int field;
        public float[] times;
        public float[][] vals;
        public string[] names;
        public float[][] curves;
    }

    public class SpineFreeClip
    {
        public float duration;
        public List<SpineFreeTimeline> timelines = new List<SpineFreeTimeline>();
    }

    public class SpineFreeMotion
    {
        public string animation;
        public bool flipX;
    }

    public class SpineFreeData
    {
        public List<SpineFreeBone> bones = new List<SpineFreeBone>();
        public List<SpineFreeSlot> slots = new List<SpineFreeSlot>();
        public List<Dictionary<string, SpineFreeAttachment>> skin = new List<Dictionary<string, SpineFreeAttachment>>();
        public Dictionary<string, SpineFreeClip> clips = new Dictionary<string, SpineFreeClip>();
        public Dictionary<string, SpineFreeMotion> motions = new Dictionary<string, SpineFreeMotion>();

        public static SpineFreeData Build(string _jsonText, float _scale)
        {
            return Build(SpineFreeJson.Parse(_jsonText), _scale);
        }

        public static SpineFreeData Build(Dictionary<string, object> _root, float _scale)
        {
            var data = new SpineFreeData();
            var boneIndex = new Dictionary<string, int>();
            var slotIndex = new Dictionary<string, int>();

            foreach (Dictionary<string, object> jb in (List<object>)_root["bones"])
            {
                var bone = new SpineFreeBone();
                bone.parent = jb.ContainsKey("parent") ? boneIndex[(string)jb["parent"]] : -1;
                bone.setup[0] = (float)num(jb, "x") * _scale;
                bone.setup[1] = (float)num(jb, "y") * _scale;
                bone.setup[2] = (float)num(jb, "rotation");
                bone.setup[3] = (float)num(jb, "scaleX", 1);
                bone.setup[4] = (float)num(jb, "scaleY", 1);
                bone.setup[5] = (float)num(jb, "shearX");
                bone.setup[6] = (float)num(jb, "shearY");
                boneIndex[(string)jb["name"]] = data.bones.Count;
                data.bones.Add(bone);
            }

            foreach (Dictionary<string, object> js in (List<object>)_root["slots"])
            {
                var slot = new SpineFreeSlot();
                slot.bone = boneIndex[(string)js["bone"]];
                slot.setupAttachment = js.ContainsKey("attachment") ? (string)js["attachment"] : null;
                slot.setupColor = js.ContainsKey("color") ? hexColor((string)js["color"]) : Color.white;
                slotIndex[(string)js["name"]] = data.slots.Count;
                data.slots.Add(slot);
                data.skin.Add(new Dictionary<string, SpineFreeAttachment>());
            }

            var skins = _root["skins"];
            if (skins is List<object>)
            {
                foreach (Dictionary<string, object> js in (List<object>)skins)
                {
                    if ((string)js["name"] == "default") addSkin(data, slotIndex, (Dictionary<string, object>)js["attachments"], _scale);
                }
            }
            else
            {
                addSkin(data, slotIndex, (Dictionary<string, object>)((Dictionary<string, object>)skins)["default"], _scale);
            }

            foreach (var pair in (Dictionary<string, object>)_root["animations"])
            {
                var anim = (Dictionary<string, object>)pair.Value;
                var clip = new SpineFreeClip();

                if (anim.ContainsKey("bones"))
                {
                    foreach (var bp in (Dictionary<string, object>)anim["bones"])
                    {
                        var tl = (Dictionary<string, object>)bp.Value;
                        int bi = boneIndex[bp.Key];
                        if (tl.ContainsKey("rotate")) addTimeline(clip, bi, 2, (List<object>)tl["rotate"], new[] { "angle" }, _scale);
                        if (tl.ContainsKey("translate")) addTimeline(clip, bi, 0, (List<object>)tl["translate"], new[] { "x", "y" }, _scale);
                        if (tl.ContainsKey("scale")) addTimeline(clip, bi, 3, (List<object>)tl["scale"], new[] { "x", "y" }, _scale);
                        if (tl.ContainsKey("shear")) addTimeline(clip, bi, 5, (List<object>)tl["shear"], new[] { "x", "y" }, _scale);
                    }
                }

                if (anim.ContainsKey("slots"))
                {
                    foreach (var sp in (Dictionary<string, object>)anim["slots"])
                    {
                        var tl = (Dictionary<string, object>)sp.Value;
                        int si = slotIndex[sp.Key];
                        if (tl.ContainsKey("color")) addColorTimeline(clip, si, (List<object>)tl["color"]);
                        if (tl.ContainsKey("attachment")) addAttachTimeline(clip, si, (List<object>)tl["attachment"]);
                    }
                }

                foreach (var t in clip.timelines) clip.duration = Mathf.Max(clip.duration, t.times[t.times.Length - 1]);
                data.clips[pair.Key] = clip;
            }

            if (_root.ContainsKey("motions"))
            {
                foreach (var pair in (Dictionary<string, object>)_root["motions"])
                {
                    var mo = (Dictionary<string, object>)pair.Value;
                    data.motions[pair.Key] = new SpineFreeMotion { animation = (string)mo["animation"], flipX = mo.ContainsKey("flipX") && (bool)mo["flipX"] };
                }
            }

            return data;
        }

        private static void addSkin(SpineFreeData _data, Dictionary<string, int> _slotIndex, Dictionary<string, object> _slots, float _scale)
        {
            foreach (var sp in _slots)
            {
                var dict = _data.skin[_slotIndex[sp.Key]];
                foreach (var ap in (Dictionary<string, object>)sp.Value)
                {
                    var a = (Dictionary<string, object>)ap.Value;
                    if (a.ContainsKey("type") && (string)a["type"] != "region") continue;
                    var att = new SpineFreeAttachment();
                    att.path = a.ContainsKey("path") ? (string)a["path"] : ap.Key;
                    att.x = (float)num(a, "x") * _scale;
                    att.y = (float)num(a, "y") * _scale;
                    att.rot = (float)num(a, "rotation");
                    att.sx = (float)num(a, "scaleX", 1);
                    att.sy = (float)num(a, "scaleY", 1);
                    att.w = (float)num(a, "width") * _scale;
                    att.h = (float)num(a, "height") * _scale;
                    dict[ap.Key] = att;
                }
            }
        }

        private static void addTimeline(SpineFreeClip _clip, int _target, int _field, List<object> _frames, string[] _keys, float _scale)
        {
            var tl = newTimeline(_target, _field, _frames);
            float m = _field == 0 ? _scale : 1f;
            for (int i = 0; i < _frames.Count; i++)
            {
                var f = (Dictionary<string, object>)_frames[i];
                readFrame(tl, i, f);
                tl.vals[i] = new float[_keys.Length];
                for (int k = 0; k < _keys.Length; k++) tl.vals[i][k] = (float)num(f, _keys[k], _field == 3 ? 1 : 0) * m;
            }
            _clip.timelines.Add(tl);
        }

        private static void addColorTimeline(SpineFreeClip _clip, int _slot, List<object> _frames)
        {
            var tl = newTimeline(_slot, -1, _frames);
            for (int i = 0; i < _frames.Count; i++)
            {
                var f = (Dictionary<string, object>)_frames[i];
                readFrame(tl, i, f);
                var c = hexColor((string)f["color"]);
                tl.vals[i] = new float[] { c.r, c.g, c.b, c.a };
            }
            _clip.timelines.Add(tl);
        }

        private static void addAttachTimeline(SpineFreeClip _clip, int _slot, List<object> _frames)
        {
            var tl = newTimeline(_slot, -2, _frames);
            for (int i = 0; i < _frames.Count; i++)
            {
                var f = (Dictionary<string, object>)_frames[i];
                readFrame(tl, i, f);
                tl.names[i] = f.ContainsKey("name") ? (string)f["name"] : null;
            }
            _clip.timelines.Add(tl);
        }

        private static SpineFreeTimeline newTimeline(int _target, int _field, List<object> _frames)
        {
            return new SpineFreeTimeline
            {
                target = _target,
                field = _field,
                times = new float[_frames.Count],
                vals = new float[_frames.Count][],
                names = new string[_frames.Count],
                curves = new float[_frames.Count][],
            };
        }

        private static void readFrame(SpineFreeTimeline _tl, int _i, Dictionary<string, object> _f)
        {
            _tl.times[_i] = (float)num(_f, "time");
            if (!_f.ContainsKey("curve")) return;
            if (_f["curve"] is string)
            {
                _tl.curves[_i] = new float[] { -1 };
                return;
            }
            var c = (List<object>)_f["curve"];
            _tl.curves[_i] = new float[4];
            for (int k = 0; k < 4; k++) _tl.curves[_i][k] = (float)(double)c[k];
        }

        private static Color hexColor(string _hex)
        {
            if (_hex.Length == 6) _hex += "ff";
            return new Color(hexByte(_hex, 0), hexByte(_hex, 2), hexByte(_hex, 4), hexByte(_hex, 6));
        }

        private static float hexByte(string _hex, int _i)
        {
            return int.Parse(_hex.Substring(_i, 2), NumberStyles.HexNumber) / 255f;
        }

        private static double num(Dictionary<string, object> _d, string _key, double _def = 0)
        {
            return _d.ContainsKey(_key) ? (double)_d[_key] : _def;
        }
    }
}
