using System.Globalization;

namespace JupJup.Tests {
    public static class StringsTests {
        public static void Strings_IsKorean_Cultures() {
            Check.True(Strings.IsKorean(new CultureInfo("ko-KR")), "ko-KR");
            Check.True(Strings.IsKorean(new CultureInfo("ko")), "ko");
            Check.True(!Strings.IsKorean(new CultureInfo("en-US")), "en-US");
            Check.True(!Strings.IsKorean(new CultureInfo("ja-JP")), "ja-JP");
            Check.True(!Strings.IsKorean(CultureInfo.InvariantCulture), "invariant");
        }

        public static void Strings_T_PicksLanguage() {
            Lang.With(true, () => Check.Equal("가", Strings.T("가", "A"), "korean"));
            Lang.With(false, () => Check.Equal("A", Strings.T("가", "A"), "english"));
        }

        public static void Strings_Apply_Modes() {
            bool old = Strings.Korean;
            try {
                Strings.Apply("ko"); Check.True(Strings.Korean, "ko");
                Strings.Apply("en"); Check.True(!Strings.Korean, "en");
                Strings.Apply("auto"); Check.Equal(Strings.IsKorean(CultureInfo.CurrentUICulture), Strings.Korean, "auto follows Windows");
                Strings.Apply(null); Check.Equal(Strings.IsKorean(CultureInfo.CurrentUICulture), Strings.Korean, "null = auto");
            } finally { Strings.Korean = old; }
        }

        public static void Strings_AppName_AlwaysJupJup() {
            Lang.With(true, () => Check.Equal("JupJup", Strings.AppName, "korean"));
            Lang.With(false, () => Check.Equal("JupJup", Strings.AppName, "english"));
        }

        public static void Strings_Subtitle_Title_Download() {
            Lang.With(true, () => {
                Check.Equal("유튜브 다운로더", Strings.Subtitle, "subtitle");
                Check.Equal("JupJup - 유튜브 다운로더", Strings.WindowTitle, "title");
                Check.Equal("다운로드", Strings.Download, "button");
            });
            Lang.With(false, () => {
                Check.Equal("YouTube downloader", Strings.Subtitle, "subtitle");
                Check.Equal("JupJup - YouTube downloader", Strings.WindowTitle, "title");
                Check.Equal("Download", Strings.Download, "button");
            });
        }
    }
}
