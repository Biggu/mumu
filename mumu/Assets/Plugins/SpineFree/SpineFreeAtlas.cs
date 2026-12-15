using System.Collections.Generic;
using System.Globalization;

namespace SpineFreeLib
{
    public class SpineFreeRegion
    {
        public float x, y, w, h;
        public bool rotate;
    }

    public static class SpineFreeAtlas
    {
        public static Dictionary<string, SpineFreeRegion> Parse(string _text)
        {
            var lines = _text.Replace("\r", "").Split('\n');
            var regions = new Dictionary<string, SpineFreeRegion>();
            SpineFreeRegion cur = null;
            for (int i = 0; i < lines.Length; i++)
            {
                var line = lines[i].Trim();
                if (line.Length == 0) continue;
                int colon = line.IndexOf(':');
                if (colon < 0)
                {
                    if (i + 1 < lines.Length && lines[i + 1].Trim().StartsWith("size:")) { cur = null; continue; }
                    cur = new SpineFreeRegion();
                    regions[line] = cur;
                    continue;
                }
                if (cur == null) continue;
                var key = line.Substring(0, colon).Trim();
                var val = line.Substring(colon + 1).Trim();
                switch (key)
                {
                    case "rotate":
                        cur.rotate = val == "true" || val == "90";
                        break;
                    case "xy":
                        var xy = ints(val);
                        cur.x = xy[0];
                        cur.y = xy[1];
                        break;
                    case "size":
                        var sz = ints(val);
                        cur.w = sz[0];
                        cur.h = sz[1];
                        break;
                }
            }
            return regions;
        }

        private static int[] ints(string _s)
        {
            var parts = _s.Split(',');
            var r = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++) r[i] = int.Parse(parts[i].Trim(), CultureInfo.InvariantCulture);
            return r;
        }
    }
}
