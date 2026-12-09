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

        public static void Strings_AppName() {
            Lang.With(true, () => Check.Equal("줍줍", Strings.AppName, "korean"));
            Lang.With(false, () => Check.Equal("JupJup", Strings.AppName, "english"));
        }
    }
}
