namespace JupJup.Tests {
    public static class TrimTextTests {
        public static void Done_Section_ShowsRange() {
            var r = new SaveResult { Section = new SectionRange { Start = 65, End = 150 } };
            r.Files.Add(new SavedFile { Kind = "audio", Codec = "MP3", Bytes = 5 * 1048576 });
            Lang.With(true, () => Check.Equal("저장했어요! · 1:05~2:30 · MP3 · 5MB", UiText.Done(r, "audio"), "ko"));
            Lang.With(false, () => Check.Equal("Saved! · 1:05~2:30 · MP3 · 5MB", UiText.Done(r, "audio"), "en"));
        }

        public static void TrimStrings_BothLanguages() {
            Lang.With(true, () => {
                Check.Equal("구간 편집", Strings.Trim, "trim");
                Check.Equal("길이 1:25", Strings.PartLength("1:25"), "length");
                Check.True(Strings.PreviewFailed("x").EndsWith("\nx"), "detail kept");
            });
            Lang.With(false, () => {
                Check.Equal("Trim", Strings.Trim, "trim en");
                Check.Equal("Length 1:25", Strings.PartLength("1:25"), "length en");
            });
        }
    }
}
