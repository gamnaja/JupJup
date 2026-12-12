using System;
using System.Globalization;
using System.Linq;

namespace JupJup {
    internal enum UiState { Empty, LookingUp, Video, Audio, Saving, Done, Error, NeedsTools, NeedsFolder }

    /// <summary>User-facing copy that depends on state.</summary>
    internal static class UiText {
        public static string Size(long bytes) {
            if (bytes >= 1073741824L) return (bytes / 1073741824.0).ToString("0.0", CultureInfo.InvariantCulture) + "GB";
            if (bytes >= 1048576L) return (bytes / 1048576L).ToString(CultureInfo.InvariantCulture) + "MB";
            return (bytes / 1024L).ToString(CultureInfo.InvariantCulture) + "KB";
        }

        /// <summary>Quality names are drawn from Strings each time, so a language change shows at once.</summary>
        public static string QualityLabel(QualityOption q) {
            if (q.IsCompat) return Strings.Compat(q.ShortEdge);
            if (q.Key == "best") return Strings.BestQuality;
            return q.Label;
        }

        public static string QualityDetail(QualityOption q) {
            return q.Key == "best" && q.VideoFormatId == null ? Strings.Auto : q.Detail;
        }

        public static string Done(SaveResult r, string mode) {
            var f = r.Files[0];
            long total = r.Files.Sum(x => x.Bytes);
            string part = r.Section == null ? "" : " · " + TimeText.Format(r.Section.Start) + "~" + TimeText.Format(r.Section.End);
            string text = mode == "audio"
                ? Strings.Saved + part + " · " + f.Codec + " · " + Size(total)
                : Strings.Saved + part + " · " + Math.Min(f.Width, f.Height) + "p " + f.Codec + " · " + Size(total);
            if (r.QualityFellBack && mode == "video") text += "\n" + Strings.FellBack(Math.Min(f.Width, f.Height));
            return text;
        }
    }
}
