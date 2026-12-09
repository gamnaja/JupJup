using System;
using System.Globalization;
using System.Linq;

namespace JupJup {
    internal enum UiState { Empty, LookingUp, Video, Audio, Items, Saving, Done, Error, NeedsTools, Install }

    /// <summary>User-facing copy that depends on state.</summary>
    internal static class UiText {
        public static string SaveButton(UiState s, int selectedCount, bool mixed) {
            if (s != UiState.Items || selectedCount <= 0) return "줍기";
            return selectedCount + (mixed ? "개 줍기" : "장 줍기");
        }

        public static string Size(long bytes) {
            if (bytes >= 1073741824L) return (bytes / 1073741824.0).ToString("0.0", CultureInfo.InvariantCulture) + "GB";
            if (bytes >= 1048576L) return (bytes / 1048576L).ToString(CultureInfo.InvariantCulture) + "MB";
            return (bytes / 1024L).ToString(CultureInfo.InvariantCulture) + "KB";
        }

        public static string Done(SaveResult r, string mode) {
            string text;
            if (mode == "items") text = "주웠어! · " + Downloader.ItemsSummary(r);
            else {
                var f = r.Files[0];
                long total = r.Files.Sum(x => x.Bytes);
                text = mode == "audio"
                    ? "주웠어! · " + f.Codec + " · " + Size(total)
                    : "주웠어! · " + Math.Min(f.Width, f.Height) + "p " + f.Codec + " · " + Size(total);
                if (r.QualityFellBack && mode == "video") text += "\n기억한 화질이 없어서 " + Math.Min(f.Width, f.Height) + "p로 받았어.";
            }
            if (r.IndexFailed) text += "\n기록 파일(.jupjup-index.json)은 남기지 못했어.";
            return text;
        }
    }
}
