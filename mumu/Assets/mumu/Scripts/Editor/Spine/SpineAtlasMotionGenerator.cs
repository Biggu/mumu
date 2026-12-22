using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SpineFreeLib;
using UnityEditor;
using UnityEngine;

public class SpineAtlasMotionGenerator : EditorWindow
{
    private const string ResourcesRoot = "Assets/WaitForMove/Resources/Spine/";
    private const string DefaultManifest = "Assets/WaitForMove/Resources/Spine/character_atlas.json";
    private const string SharedRoot = "Assets/WaitForMove/Resources/Spine/data/";
    private const string SharedAtlasName = "character.atlas.txt";
    private const string SharedMotionName = "character_motion.json";

    private TextAsset manifest = null;
    private Texture2D texture = null;
    private string status = "";
    private MessageType statusType = MessageType.Info;

    /// <summary>
    /// ウィンドウを開く
    /// </summary>
    [MenuItem("Tools/Spine/Atlas and Motion Generator")]
    private static void Open()
    {
        GetWindow<SpineAtlasMotionGenerator>("Spine Generator");
    }

    /// <summary>
    /// 開いた時、前回の入力を読み直す
    /// </summary>
    private void OnEnable()
    {
        if (manifest == null) manifest = AssetDatabase.LoadAssetAtPath<TextAsset>(DefaultManifest);
    }

    /// <summary>
    /// 入力欄と生成ボタンを描く
    /// </summary>
    private void OnGUI()
    {
        manifest = (TextAsset)EditorGUILayout.ObjectField("Manifest", manifest, typeof(TextAsset), false);
        texture = (Texture2D)EditorGUILayout.ObjectField("Texture", texture, typeof(Texture2D), false);
        EditorGUILayout.LabelField("Output", SharedRoot + SharedAtlasName + " / " + SharedMotionName);

        using (new EditorGUI.DisabledScope(manifest == null || texture == null))
        {
            if (GUILayout.Button("Generate Atlas and Motions")) Generate(texture);
        }
        if (status.Length > 0) EditorGUILayout.HelpBox(status, statusType);
    }

    /// <summary>
    /// 画像から atlas と motion のファイルを作る
    /// </summary>
    /// <param name="_texture"></param>
    private void Generate(Texture2D _texture)
    {
        try
        {
            var _characterId = _texture.name;
            var _folder = Path.GetDirectoryName(AssetDatabase.GetAssetPath(_texture)).Replace('\\', '/');
            var root = SpineFreeJson.Parse(manifest.text);
            var atlas = D(root["atlas"]);
            var parts = D(root["parts"]);
            var rigs = D(root["rigs"]);
            var clips = D(root["clips"]);
            var playback = D(root["playback"]);
            int atlasW = (int)Num(atlas, "width");
            int atlasH = (int)Num(atlas, "height");

            if (_texture.width != atlasW || _texture.height != atlasH)
                throw new Exception(string.Format("Texture is {0}x{1} but manifest atlas is {2}x{3}", _texture.width, _texture.height, atlasW, atlasH));

            var outputs = new Dictionary<string, string>();
            outputs[SharedAtlasName] = buildAtlas(_characterId, atlasW, atlasH, parts);

            var skeletons = new Dictionary<string, object>();
            foreach (var rigPair in rigs)
            {
                var clipNames = clips.Where(c => S(D(c.Value)["rig"]) == rigPair.Key).Select(c => c.Key).ToList();
                var motions = new Dictionary<string, object>();
                foreach (var pb in playback)
                {
                    var pbd = D(pb.Value);
                    var clipName = S(pbd["clip"]);
                    if (S(D(clips[clipName])["rig"]) != rigPair.Key) continue;
                    bool flip = pbd.ContainsKey("flipX") && (bool)pbd["flipX"];
                    motions[pb.Key] = new Dictionary<string, object> { { "animation", clipName }, { "flipX", flip } };
                }

                skeletons[rigPair.Key] = buildSkeleton(D(rigPair.Value), parts, clips, clipNames, motions, atlasW, atlasH);
            }

            var motionSb = new StringBuilder();
            writeValue(motionSb, new Dictionary<string, object> { { "skeletons", skeletons } });
            outputs[SharedMotionName] = motionSb.ToString();

            var sharedDir = Path.Combine(Directory.GetCurrentDirectory(), SharedRoot);
            Directory.CreateDirectory(sharedDir);
            var idDir = Path.Combine(Directory.GetCurrentDirectory(), _folder);
            var stale = Directory.GetFiles(idDir, _characterId + "_*.json").Select(f => Path.GetFileName(f)).Where(n => !outputs.ContainsKey(n)).ToList();
            if (stale.Count > 0 && EditorUtility.DisplayDialog("Remove old skeletons?", string.Join("\n", stale), "Remove", "Keep"))
            {
                foreach (var name in stale) AssetDatabase.DeleteAsset(_folder + "/" + name);
            }

            foreach (var output in outputs) File.WriteAllText(Path.Combine(sharedDir, output.Key), output.Value, new UTF8Encoding(false));
            AssetDatabase.Refresh();

            status = string.Format("Wrote shared atlas and motion file with {0} skeletons to {1}", skeletons.Count, SharedRoot);
            statusType = MessageType.Info;
        }
        catch (Exception e)
        {
            status = e.Message;
            statusType = MessageType.Error;
            Debug.LogException(e);
        }
    }

    /// <summary>
    /// atlas の文字を作る
    /// </summary>
    /// <param name="_characterId"></param>
    /// <param name="_w"></param>
    /// <param name="_h"></param>
    /// <param name="_parts"></param>
    private static string buildAtlas(string _characterId, int _w, int _h, Dictionary<string, object> _parts)
    {
        var sb = new StringBuilder();
        sb.Append(_characterId).Append(".png\n");
        sb.Append("size: ").Append(_w).Append(", ").Append(_h).Append('\n');
        sb.Append("format: RGBA8888\nfilter: Linear,Linear\nrepeat: none\n");
        foreach (var p in _parts)
        {
            var r = D(D(p.Value)["rect"]);
            int x = (int)Num(r, "x"), y = (int)Num(r, "y"), w = (int)Num(r, "width"), h = (int)Num(r, "height");
            sb.Append(p.Key.Replace('/', '_')).Append('\n');
            sb.Append("  rotate: false\n");
            sb.Append("  xy: ").Append(x).Append(", ").Append(y).Append('\n');
            sb.Append("  size: ").Append(w).Append(", ").Append(h).Append('\n');
            sb.Append("  orig: ").Append(w).Append(", ").Append(h).Append('\n');
            sb.Append("  offset: 0, 0\n");
            sb.Append("  index: -1\n");
        }
        return sb.ToString();
    }

    /// <summary>
    /// skeleton の辞書を作る
    /// </summary>
    /// <param name="_rig"></param>
    /// <param name="_parts"></param>
    /// <param name="_clips"></param>
    /// <param name="_clipNames"></param>
    /// <param name="_motions"></param>
    /// <param name="_w"></param>
    /// <param name="_h"></param>
    private static Dictionary<string, object> buildSkeleton(Dictionary<string, object> _rig, Dictionary<string, object> _parts, Dictionary<string, object> _clips, List<string> _clipNames, Dictionary<string, object> _motions, int _w, int _h)
    {
        var bones = new List<object>();
        foreach (var b in L(_rig["bones"]))
        {
            var bd = D(b);
            var o = new Dictionary<string, object> { { "name", S(bd["id"]) } };
            if (bd["parent"] != null) o["parent"] = S(bd["parent"]);
            o["x"] = Num(bd, "x");
            o["y"] = -Num(bd, "y");
            o["rotation"] = -Num(bd, "rotation");
            bones.Add(o);
        }

        var slots = new List<object>();
        var skinSlots = new Dictionary<string, object>();
        foreach (var s in L(_rig["slotsBackToFront"]))
        {
            var sd = D(s);
            var slotId = S(sd["id"]);
            var part = D(_parts[S(sd["part"])]);
            double w = Num(part, "width"), h = Num(part, "height");
            double sx = Num(sd, "scaleX", 1), sy = Num(sd, "scaleY", 1), rot = Num(sd, "rotation");
            double cx = (w / 2 - Num(sd, "pivotX")) * sx, cy = (h / 2 - Num(sd, "pivotY")) * sy;
            double rad = rot * Math.PI / 180;
            double vx = Num(sd, "x") + cx * Math.Cos(rad) - cy * Math.Sin(rad);
            double vy = Num(sd, "y") + cx * Math.Sin(rad) + cy * Math.Cos(rad);

            var tint = sd.ContainsKey("tint") && sd["tint"] != null ? (string)sd["tint"] : "#FFFFFF";
            slots.Add(new Dictionary<string, object> { { "name", slotId }, { "bone", S(sd["bone"]) }, { "attachment", slotId }, { "color", tint.TrimStart('#').ToLowerInvariant() + "ff" } });

            var attachment = new Dictionary<string, object>
            {
                { "type", "region" },
                { "path", S(sd["part"]).Replace('/', '_') },
                { "x", vx }, { "y", -vy }, { "rotation", -rot },
                { "scaleX", sx }, { "scaleY", sy }, { "width", w }, { "height", h }
            };
            skinSlots[slotId] = new Dictionary<string, object> { { slotId, attachment } };
        }

        var anims = new Dictionary<string, object>();
        foreach (var clipName in _clipNames)
        {
            var tracks = D(D(_clips[clipName])["tracks"]);
            var boneTl = new Dictionary<string, object>();
            foreach (var t in tracks)
            {
                var td = D(t.Value);
                var tl = new Dictionary<string, object>();
                if (td.ContainsKey("rotation") && td["rotation"] != null)
                {
                    tl["rotate"] = L(td["rotation"]).Select(k => (object)new Dictionary<string, object> { { "time", Num(D(k), "time") }, { "angle", -Num(D(k), "delta") } }).ToList();
                }
                if (td.ContainsKey("position") && td["position"] != null)
                {
                    tl["translate"] = L(td["position"]).Select(k => (object)new Dictionary<string, object> { { "time", Num(D(k), "time") }, { "x", Num(D(k), "x") }, { "y", -Num(D(k), "y") } }).ToList();
                }
                boneTl[t.Key] = tl;
            }
            anims[clipName] = new Dictionary<string, object> { { "bones", boneTl } };
        }

        return new Dictionary<string, object>
        {
            { "skeleton", new Dictionary<string, object> { { "spine", "3.8.99" }, { "width", _w }, { "height", _h } } },
            { "bones", bones },
            { "slots", slots },
            { "skins", new Dictionary<string, object> { { "default", skinSlots } } },
            { "animations", anims },
            { "motions", _motions }
        };
    }

    /// <summary>
    /// 値を JSON の文字にして追加する
    /// </summary>
    /// <param name="_sb"></param>
    /// <param name="_v"></param>
    private static void writeValue(StringBuilder _sb, object _v)
    {
        switch (_v)
        {
            case null:
                _sb.Append("null");
                break;
            case string s:
                _sb.Append('"').Append(s.Replace("\\", "\\\\").Replace("\"", "\\\"")).Append('"');
                break;
            case bool b:
                _sb.Append(b ? "true" : "false");
                break;
            case int i:
                _sb.Append(i.ToString(CultureInfo.InvariantCulture));
                break;
            case double d:
                _sb.Append(d.ToString("R", CultureInfo.InvariantCulture));
                break;
            case Dictionary<string, object> dict:
                _sb.Append('{');
                bool first = true;
                foreach (var kv in dict)
                {
                    if (!first) _sb.Append(',');
                    first = false;
                    writeValue(_sb, kv.Key);
                    _sb.Append(':');
                    writeValue(_sb, kv.Value);
                }
                _sb.Append('}');
                break;
            case List<object> list:
                _sb.Append('[');
                for (int k = 0; k < list.Count; k++)
                {
                    if (k > 0) _sb.Append(',');
                    writeValue(_sb, list[k]);
                }
                _sb.Append(']');
                break;
            default:
                throw new Exception("Unsupported value type: " + _v.GetType());
        }
    }

    /// <summary>
    /// JSON の値を辞書として取り出す
    /// </summary>
    /// <param name="_o"></param>
    private static Dictionary<string, object> D(object _o) => (Dictionary<string, object>)_o;

    /// <summary>
    /// JSON の値を配列として取り出す
    /// </summary>
    /// <param name="_o"></param>
    private static List<object> L(object _o) => (List<object>)_o;

    /// <summary>
    /// JSON の値を文字として取り出す
    /// </summary>
    /// <param name="_o"></param>
    private static string S(object _o) => (string)_o;

    /// <summary>
    /// 数値を取り出す（無ければ _def）
    /// </summary>
    /// <param name="_d"></param>
    /// <param name="_key"></param>
    /// <param name="_def"></param>
    private static double Num(Dictionary<string, object> _d, string _key, double _def = 0)
    {
        return _d.ContainsKey(_key) && _d[_key] != null ? (double)_d[_key] : _def;
    }
}
