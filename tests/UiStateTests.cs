namespace JupJup.Tests {
    public static class UiStateTests {
        private static SaveResult Video(int w, int h, string codec, long bytes, bool fellBack = false) {
            var r = new SaveResult { QualityFellBack = fellBack };
            r.Files.Add(new SavedFile { Kind = "video", Width = w, Height = h, Codec = codec, Bytes = bytes });
            return r;
        }

        public static void Done_Video() {
            Lang.With(true, () => Check.Equal("저장했어요! · 2160p AV1 · 412MB", UiText.Done(Video(3840, 2160, "AV1", 432013312), "video"), "video done"));
            Lang.With(false, () => Check.Equal("Saved! · 2160p AV1 · 412MB", UiText.Done(Video(3840, 2160, "AV1", 432013312), "video"), "video done en"));
        }

        public static void Done_Audio() {
            var a = new SaveResult(); a.Files.Add(new SavedFile { Kind = "audio", Codec = "MP3", Bytes = 5 * 1048576 });
            Lang.With(true, () => Check.Equal("저장했어요! · MP3 · 5MB", UiText.Done(a, "audio"), "audio done"));
            Lang.With(false, () => Check.Equal("Saved! · MP3 · 5MB", UiText.Done(a, "audio"), "audio done en"));
        }

        public static void Done_FellBack_AddsNote() {
            Lang.With(true, () => Check.Equal("저장했어요! · 720p VP9 · 10MB\n지난번 화질이 없어서 720p로 받았어요.",
                UiText.Done(Video(1280, 720, "VP9", 10 * 1048576, true), "video"), "fallback note"));
            Lang.With(false, () => Check.Equal("Saved! · 720p VP9 · 10MB\nThe quality you picked last time wasn't available, so 720p was saved.",
                UiText.Done(Video(1280, 720, "VP9", 10 * 1048576, true), "video"), "fallback note en"));
        }

        public static void Size_Units() {
            Check.Equal("850KB", UiText.Size(850 * 1024), "KB");
            Check.Equal("412MB", UiText.Size(432013312), "MB");
            Check.Equal("1.2GB", UiText.Size(1288490189), "GB");
            Check.Equal("0KB", UiText.Size(0), "zero");
        }
    }
}
