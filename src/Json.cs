using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Web.Script.Serialization;

namespace JupJup {
    /// <summary>Thin helpers over JavaScriptSerializer. yt-dlp -J output is several MB, so the length limit is lifted.</summary>
    internal static class Json {
        private static JavaScriptSerializer Serializer() {
            return new JavaScriptSerializer { MaxJsonLength = int.MaxValue, RecursionLimit = 256 };
        }
        public static Dictionary<string, object> Parse(string json) {
            return Serializer().DeserializeObject(json) as Dictionary<string, object>;
        }
        public static object ParseAny(string json) { return Serializer().DeserializeObject(json); }
        public static string Serialize(object value) { return Serializer().Serialize(value); }

        public static string Str(IDictionary<string, object> d, string key) {
            object v;
            if (d == null || !d.TryGetValue(key, out v) || v == null) return null;
            return Convert.ToString(v, CultureInfo.InvariantCulture);
        }
        public static double Num(IDictionary<string, object> d, string key, double fallback) {
            object v;
            if (d == null || !d.TryGetValue(key, out v) || v == null) return fallback;
            if (v is string) {
                double parsed;
                return double.TryParse((string)v, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed) ? parsed : fallback;
            }
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch (InvalidCastException) { return fallback; }
        }
        public static bool Bool(IDictionary<string, object> d, string key) {
            object v;
            return d != null && d.TryGetValue(key, out v) && v is bool && (bool)v;
        }
        public static ArrayList Arr(IDictionary<string, object> d, string key) {
            object v;
            if (d == null || !d.TryGetValue(key, out v)) return new ArrayList();
            var list = v as ArrayList;
            if (list != null) return list;
            var arr = v as object[];
            return arr != null ? new ArrayList(arr) : new ArrayList();
        }
        public static IDictionary<string, object> Obj(IDictionary<string, object> d, string key) {
            object v;
            return d != null && d.TryGetValue(key, out v) ? v as IDictionary<string, object> : null;
        }
    }
}
