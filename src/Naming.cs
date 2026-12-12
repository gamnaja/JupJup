using System.Globalization;
using System.Text;

namespace JupJup {
    /// <summary>Saved file names.</summary>
    internal static class Naming {
        private const string Illegal = "<>:\"/\\|?*";

        public static string SafeTitle(string title) {
            var sb = new StringBuilder();
            foreach (char ch in title ?? "") sb.Append(Illegal.IndexOf(ch) >= 0 || char.IsControl(ch) ? '_' : ch);
            string s = sb.ToString().TrimEnd('.', ' ').Trim();
            // Cut to 95 UTF-8 bytes on a text-element boundary (never half a character or surrogate pair).
            var cut = new StringBuilder();
            int bytes = 0;
            var e = StringInfo.GetTextElementEnumerator(s);
            while (e.MoveNext()) {
                string el = e.GetTextElement();
                int n = Encoding.UTF8.GetByteCount(el);
                if (bytes + n > 95) break;
                cut.Append(el); bytes += n;
            }
            s = cut.ToString().TrimEnd('.', ' ');
            return s.Length == 0 ? "_" : s;
        }

        public static string VideoName(string title, string id, int w, int h, string codecLabel, string ext) {
            return VideoName(title, id, w, h, codecLabel, ext, null);
        }

        public static string AudioName(string title, string id, string codecLabel, string ext) {
            return AudioName(title, id, codecLabel, ext, null);
        }

        /// <param name="tag">A section tag such as 1m05s-2m30s, or null for the whole video.</param>
        public static string VideoName(string title, string id, int w, int h, string codecLabel, string ext, string tag) {
            return Head(title, id, tag) + " [" + w + "x" + h + " " + codecLabel + "]." + ext;
        }

        public static string AudioName(string title, string id, string codecLabel, string ext, string tag) {
            return Head(title, id, tag) + " [" + codecLabel + "]." + ext;
        }

        private static string Head(string title, string id, string tag) {
            return SafeTitle(title) + " [" + SafeTitle(id) + "]" + (tag != null ? " [" + tag + "]" : "");
        }
    }
}
