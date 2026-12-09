using System.Globalization;

namespace JupJup {
    /// <summary>
    /// Every piece of text the user sees, in Korean and English. Korean Windows gets Korean, every other
    /// Windows language gets English. The choice is made once at start-up.
    /// </summary>
    internal static class Strings {
        public static bool Korean = IsKorean(CultureInfo.CurrentUICulture);

        public static bool IsKorean(CultureInfo c) { return c != null && c.TwoLetterISOLanguageName == "ko"; }

        public static string T(string ko, string en) { return Korean ? ko : en; }

        private static string Count(int n, string one, string many) { return n + " " + (n == 1 ? one : many); }

        public static string AppName { get { return T("줍줍", "JupJup"); } }

        // ---- state copy (UiText, Downloader.ItemsSummary) ----
        public static string Save { get { return T("줍기", "Save"); } }
        public static string SaveItems(int n, bool mixed) {
            return Korean ? n + (mixed ? "개 줍기" : "장 줍기") : "Save " + (mixed ? Count(n, "item", "items") : Count(n, "image", "images"));
        }
        public static string Saved { get { return T("주웠어!", "Saved!"); } }
        public static string FellBack(int edge) {
            return T("기억한 화질이 없어서 " + edge + "p로 받았어.", "The quality you picked last time wasn't available, so I saved " + edge + "p.");
        }
        public static string IndexFailed { get { return T("기록 파일(.jupjup-index.json)은 남기지 못했어.", "Couldn't write the log file (.jupjup-index.json)."); } }
        public static string Images(int n) { return Korean ? "이미지 " + n + "장" : Count(n, "image", "images"); }
        public static string Videos(int n) { return Korean ? "영상 " + n + "개" : Count(n, "video", "videos"); }
        public static string Mixed(int total, int videos, int images) {
            return Korean ? total + "개 · 영상 " + videos + " · 이미지 " + images
                          : Count(total, "item", "items") + " · " + Count(videos, "video", "videos") + " · " + Count(images, "image", "images");
        }
    }
}
