using System;
using System.Globalization;
using System.Linq;

namespace JupJup {
    internal enum UiState { Empty, LookingUp, Video, Audio, Items, Saving, Done, Error, NeedsTools, Install }

    /// <summary>User-facing copy that depends on state.</summary>
    internal static class UiText {
        public static string SaveButton(UiState s, int selectedCount, bool mixed) {
            if (s != UiState.Items || selectedCount <= 0) return Strings.Save;
            return Strings.SaveItems(selectedCount, mixed);
        }

        public static string Size(long bytes) {
            if (bytes >= 1073741824L) return (bytes / 1073741824.0).ToString("0.0", CultureInfo.InvariantCulture) + "GB";
            if (bytes >= 1048576L) return (bytes / 1048576L).ToString(CultureInfo.InvariantCulture) + "MB";
            return (bytes / 1024L).ToString(CultureInfo.InvariantCulture) + "KB";
        }

        public static string Done(SaveResult r, string mode) {
            string text;
            if (mode == "items") text = Strings.Saved + " · " + Downloader.ItemsSummary(r);
            else {
                var f = r.Files[0];
                long total = r.Files.Sum(x => x.Bytes);
                text = mode == "audio"
                    ? Strings.Saved + " · " + f.Codec + " · " + Size(total)
                    : Strings.Saved + " · " + Math.Min(f.Width, f.Height) + "p " + f.Codec + " · " + Size(total);
                if (r.QualityFellBack && mode == "video") text += "\n" + Strings.FellBack(Math.Min(f.Width, f.Height));
            }
            if (r.IndexFailed) text += "\n" + Strings.IndexFailed;
            return text;
        }
    }
}
