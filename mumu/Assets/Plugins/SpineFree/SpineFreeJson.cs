using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SpineFreeLib
{
    public static class SpineFreeJson
    {
        public static Dictionary<string, object> Parse(string _text)
        {
            int p = 0;
            return (Dictionary<string, object>)value(_text.TrimStart('﻿'), ref p);
        }

        private static object value(string _s, ref int _p)
        {
            skip(_s, ref _p);
            char c = _s[_p];
            if (c == '{') return obj(_s, ref _p);
            if (c == '[') return arr(_s, ref _p);
            if (c == '"') return str(_s, ref _p);
            if (c == 't') { _p += 4; return true; }
            if (c == 'f') { _p += 5; return false; }
            if (c == 'n') { _p += 4; return null; }
            int start = _p;
            while (_p < _s.Length && "+-0123456789.eE".IndexOf(_s[_p]) >= 0) _p++;
            return double.Parse(_s.Substring(start, _p - start), CultureInfo.InvariantCulture);
        }

        private static Dictionary<string, object> obj(string _s, ref int _p)
        {
            var d = new Dictionary<string, object>();
            _p++;
            skip(_s, ref _p);
            if (_s[_p] == '}') { _p++; return d; }
            while (true)
            {
                skip(_s, ref _p);
                var k = str(_s, ref _p);
                skip(_s, ref _p);
                _p++;
                d[k] = value(_s, ref _p);
                skip(_s, ref _p);
                if (_s[_p++] == '}') return d;
            }
        }

        private static List<object> arr(string _s, ref int _p)
        {
            var l = new List<object>();
            _p++;
            skip(_s, ref _p);
            if (_s[_p] == ']') { _p++; return l; }
            while (true)
            {
                l.Add(value(_s, ref _p));
                skip(_s, ref _p);
                if (_s[_p++] == ']') return l;
            }
        }

        private static string str(string _s, ref int _p)
        {
            var sb = new StringBuilder();
            _p++;
            while (_s[_p] != '"')
            {
                if (_s[_p] == '\\')
                {
                    _p++;
                    if (_s[_p] == 'u') { sb.Append((char)Convert.ToInt32(_s.Substring(_p + 1, 4), 16)); _p += 4; }
                    else sb.Append(_s[_p] == 'n' ? '\n' : _s[_p] == 't' ? '\t' : _s[_p]);
                }
                else sb.Append(_s[_p]);
                _p++;
            }
            _p++;
            return sb.ToString();
        }

        private static void skip(string _s, ref int _p)
        {
            while (_p < _s.Length && char.IsWhiteSpace(_s[_p])) _p++;
        }
    }
}
