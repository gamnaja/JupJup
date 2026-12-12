using System;
using System.Globalization;

namespace JupJup {
    /// <summary>Times typed by the user and shown on the trim panel, in file names and in yt-dlp arguments.</summary>
    internal static class TimeText {
        /// <summary>Accepts "ss", "m:ss" and "h:mm:ss"; the last part may have decimals. Minutes and seconds after a colon are 0-59.</summary>
        public static bool TryParse(string text, out double seconds) {
            seconds = 0;
            if (text == null) return false;
            var parts = text.Trim().Split(':');
            if (parts.Length > 3) return false;
            double total = 0;
            for (int i = 0; i < parts.Length; i++) {
                string p = parts[i];
                bool last = i == parts.Length - 1;
                if (p.Length == 0 || p[0] == '-' || p[0] == '+') return false;
                double v;
                var style = last ? NumberStyles.AllowDecimalPoint : NumberStyles.None;
                if (!double.TryParse(p, style, CultureInfo.InvariantCulture, out v)) return false;
                if (i > 0 && v >= 60) return false;
                total = total * 60 + v;
            }
            seconds = total;
            return true;
        }

        private static void Split(double seconds, out long h, out long m, out long s) {
            long whole = seconds > 0 ? (long)Math.Floor(seconds) : 0;
            h = whole / 3600; m = whole / 60 % 60; s = whole % 60;
        }

        public static string Format(double seconds) {
            long h, m, s; Split(seconds, out h, out m, out s);
            return h > 0 ? h + ":" + m.ToString("00") + ":" + s.ToString("00") : m + ":" + s.ToString("00");
        }

        private static string Tag(double seconds) {
            long h, m, s; Split(seconds, out h, out m, out s);
            return (h > 0 ? h + "h" + m.ToString("00") : m.ToString()) + "m" + s.ToString("00") + "s";
        }

        /// <summary>For file names: no colons, which Windows forbids.</summary>
        public static string FileTag(double start, double end) { return Tag(start) + "-" + Tag(end); }

        /// <summary>The value for yt-dlp's --download-sections.</summary>
        public static string SectionArg(double start, double end) {
            return "*" + start.ToString("0.###", CultureInfo.InvariantCulture) + "-" + end.ToString("0.###", CultureInfo.InvariantCulture);
        }
    }
}
